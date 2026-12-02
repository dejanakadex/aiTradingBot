using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Channels;
using IBApi;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingBot.Application.Configuration;
using TradingBot.Application.DTOs;
using TradingBot.Application.Exceptions;
using TradingBot.Application.Interfaces;
using TradingBot.Domain.Enums;
using TradingBot.Infrastructure.Interfaces;
using TradingBot.Infrastructure.Options;

namespace TradingBot.Infrastructure.Services
{
    public sealed partial class IbkrBrokerService : DefaultEWrapper, IIbkrAdapter, IIbkrRuntimeDiagnostics, IForexFeedConsistencyDiagnostics, IForexBrokerRules, IOrderExecutionService, IOrderModificationService, IAccountService, IPositionService, IMarketDataService, ITickMarketDataService, IDisposable
    {
        private static readonly TimeSpan BrokerResponseTimeout = TimeSpan.FromSeconds(10);
        private static readonly string[] AccountSummaryTags = ["NetLiquidation", "AvailableFunds", "BuyingPower", "MaintMarginReq"];

        private readonly IbkrOptions _options;
        private readonly ILogger<IbkrBrokerService> _logger;
        private readonly object _clientLock = new();
        private readonly ConcurrentDictionary<int, TaskCompletionSource<OrderStatusDto>> _pendingOrderConfirmations = new();
        private readonly ConcurrentDictionary<int, OrderStatusDto> _openOrders = new();
        private readonly ConcurrentDictionary<string, PositionDto> _positions = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<int, AccountSummaryRequest> _accountRequests = new();
        private readonly ConcurrentDictionary<int, PositionsRequest> _positionRequests = new();
        private readonly ConcurrentDictionary<int, OpenOrdersRequest> _openOrdersRequests = new();
        private readonly ConcurrentDictionary<int, HistoricalBarsRequest> _historicalRequests = new();
        private readonly ConcurrentDictionary<int, StreamingSubscription> _subscriptions = new();
        private readonly ConcurrentDictionary<int, TickSubscription> _tickSubscriptions = new();
        private readonly ConcurrentDictionary<int, TickSubscription> _fxReferenceSubscriptions = new();
        private readonly ConcurrentDictionary<string, ForexFeedConsistencyGuard> _fxFeedGuards = new(StringComparer.OrdinalIgnoreCase);
        private readonly ForexFeedConsistencySettings _fxFeedSettings;
        private readonly ConcurrentDictionary<int, ContractDetailsRequest> _contractRequests = new();
        private readonly ConcurrentDictionary<string, int> _marketDataErrors = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, decimal> _commissionsByExecutionId = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, string> _commissionCurrenciesByExecutionId = new(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, OrderStatusDto> _executionsById = new(StringComparer.OrdinalIgnoreCase);

        private EReaderSignal? _signal;
        private EClientSocket? _client;
        private CancellationTokenSource? _readerLoopCts;
        private Task? _readerLoop;
        private int _nextOrderId;
        private int _upstreamUnavailable;
        private TaskCompletionSource<bool> _apiHandshake = NewTcs<bool>();
        private int _nextRequestId = 10_000;
        private bool _managedAccountsReceived;
        private bool? _configuredAccountRecognized;
        private readonly int _tickQueueCapacity;
        private readonly IReadOnlyList<ConfiguredInstrument> _instruments;

        public IbkrBrokerService(IbkrOptions options, ILogger<IbkrBrokerService> logger,
            IOptions<MarketDataCollectionSettings>? collectionSettings = null, IOptions<TradingSettings>? tradingSettings = null,
            IOptions<ForexExecutionSettings>? forexExecution = null)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _tickQueueCapacity = collectionSettings?.Value.TickQueueCapacity ?? 8192;
            _fxFeedSettings = collectionSettings?.Value.ForexFeedConsistency ?? new();
            if (_fxFeedSettings.GetValidationErrors().Count != 0)
                throw new ArgumentException(string.Join(" ", _fxFeedSettings.GetValidationErrors()));
            _instruments = (tradingSettings?.Value ?? new TradingSettings()).GetConfiguredInstruments();
            _fxTrading = tradingSettings?.Value ?? new TradingSettings();
            _fxExecution = forexExecution?.Value ?? new ForexExecutionSettings();
        }

        public bool IsConnected => _client?.IsConnected() == true;
        public string ApiVersion => typeof(EClientSocket).Assembly.GetName().Version?.ToString() ?? "Unknown";
        public int? ServerVersion => IsConnected ? _client?.ServerVersion : null;
        public bool ManagedAccountsReceived => _managedAccountsReceived;
        public bool? ConfiguredAccountRecognized => _configuredAccountRecognized;
        public int? GetMarketDataErrorCode(string symbol) => _marketDataErrors.TryGetValue(symbol, out var code) ? code : null;
        public IReadOnlyList<ForexFeedConsistencySnapshot> GetFeedConsistency() => _fxFeedGuards.Values
            .Select(x => x.Snapshot()).OrderBy(x => x.InstrumentId).ToArray();

        public event Func<ConnectionStatus, Task>? ConnectionStatusChanged;
        public event Func<bool, Task>? ReadinessChanged;
        public event Func<MarketBar, Task>? MarketBarReceived;
        // Retained for the existing adapter contract; tick callbacks are consumed through a bounded channel.
#pragma warning disable CS0067
        public event Func<CanonicalMarketDataEvent, Task>? MarketDataEventReceived;
#pragma warning restore CS0067
        public event Func<AccountInfo, Task>? AccountUpdated;
        public event Func<PositionDto, Task>? PositionUpdated;
        public event Func<OrderStatusDto, Task>? OrderStatusUpdated;
        public event Func<OrderStatusDto, Task>? OrderFilled;

        public async Task StartAsync(CancellationToken cancellationToken = default)
        {
            lock (_clientLock)
            {
                if (_client?.IsConnected() == true)
                {
                    return;
                }

                _signal = new EReaderMonitorSignal();
                _client = new EClientSocket(this, _signal);
                _readerLoopCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                _managedAccountsReceived = false;
                _configuredAccountRecognized = null;
                _nextOrderId = 0;
                Volatile.Write(ref _upstreamUnavailable, 0);
                _apiHandshake = NewTcs<bool>();
                _marketDataErrors.Clear();
                _fxSubmittedOrders.Clear();
            }

            await PublishConnectionStatusAsync(ConnectionStatus.Connecting).ConfigureAwait(false);
            _logger.LogInformation("Connecting to IBKR at {Host}:{Port} with clientId={ClientId}", _options.Host, _options.Port, _options.ClientId);

            await Task.Run(() => _client!.eConnect(_options.Host, _options.Port, _options.ClientId), cancellationToken).ConfigureAwait(false);

            if (!IsConnected)
            {
                await PublishConnectionStatusAsync(ConnectionStatus.Failed).ConfigureAwait(false);
                throw new InvalidOperationException("IBKR connection was not established. Check TWS/Gateway API settings, host, port, and client id.");
            }

            var reader = new EReader(_client!, _signal!);
            reader.Start();
            _readerLoop = Task.Run(() => ProcessMessagesAsync(reader, _signal!, _readerLoopCts!.Token), CancellationToken.None);

            // Socket negotiation alone does not authorize API requests: TWS can drop them until nextValidId.
            // This callback is automatic even in read-only mode; receiving it never grants order permission.
            try { await _apiHandshake.Task.WaitAsync(BrokerResponseTimeout, cancellationToken).ConfigureAwait(false); }
            catch
            {
                await StopAsync().ConfigureAwait(false);
                throw;
            }

            _client!.reqManagedAccts();
            if (!_options.ReadOnlyDiagnostics)
            {
                _client.reqIds(-1);
                _client.reqAllOpenOrders();
            }

            await PublishConnectionStatusAsync(ConnectionStatus.Connected).ConfigureAwait(false);
            await PublishReadinessAsync(!_options.ReadOnlyDiagnostics && _nextOrderId > 0).ConfigureAwait(false);
        }

        public async Task StopAsync(CancellationToken cancellationToken = default)
        {
            EClientSocket? client;
            Task? readerLoop;

            lock (_clientLock)
            {
                client = _client;
                readerLoop = _readerLoop;
                _readerLoopCts?.Cancel();
            }

            try
            {
                client?.eDisconnect();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error while disconnecting IBKR client.");
            }

            if (readerLoop != null)
            {
                try
                {
                    await readerLoop.WaitAsync(TimeSpan.FromSeconds(3), cancellationToken).ConfigureAwait(false);
                }
                catch (TimeoutException)
                {
                    _logger.LogDebug("IBKR reader loop did not stop before timeout.");
                }
                catch (OperationCanceledException)
                {
                    _logger.LogDebug("IBKR reader loop stop wait canceled.");
                }
            }

            lock (_clientLock)
            {
                _readerLoopCts?.Dispose();
                _readerLoopCts = null;
                _readerLoop = null;
                _client = null;
                _signal = null;
                _nextOrderId = 0;
                _managedAccountsReceived = false;
                _configuredAccountRecognized = null;
                _marketDataErrors.Clear();
                _fxSubmittedOrders.Clear();
            }

            await PublishReadinessAsync(false).ConfigureAwait(false);
            await PublishConnectionStatusAsync(ConnectionStatus.Disconnected).ConfigureAwait(false);
        }

        public async Task<OrderStatusDto> SubmitOrderAsync(OrderRequestDto request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            EnsureOrderMutationAllowed();
            var contract = await BuildOperationContractAsync(request, null, cancellationToken).ConfigureAwait(false);
            var client = GetConnectedClient();
            var orderId = GetNextOrderId();
            var order = BuildOrder(orderId, request);
            if (contract.SecType == "CASH") _fxSubmittedOrders[orderId] = request;
            var confirmation = NewTcs<OrderStatusDto>();

            if (!_pendingOrderConfirmations.TryAdd(orderId, confirmation))
            {
                throw new InvalidOperationException($"Duplicate pending IBKR order id {orderId}.");
            }

            try
            {
                _logger.LogInformation(
                    "Submitting IBKR order {OrderId}: {Side} {Quantity} {Symbol} {Type} limit={LimitPrice} stop={StopPrice} parent={ParentBrokerOrderId} transmit={Transmit}",
                    orderId,
                    request.Side,
                    request.Quantity,
                    request.Symbol,
                    request.Type,
                    request.LimitPrice,
                    request.StopPrice,
                    request.ParentBrokerOrderId,
                    request.Transmit);

                EnsureForexEntryFeed(request, contract);
                client.placeOrder(orderId, contract, order);

                try
                {
                    return await confirmation.Task.WaitAsync(BrokerResponseTimeout, cancellationToken).ConfigureAwait(false);
                }
                catch (TimeoutException ex)
                {
                    throw new BrokerOrderStateUnknownException($"IBKR did not confirm order {orderId} before timeout. Reconciliation is required before retrying.", ex);
                }
            }
            finally
            {
                _pendingOrderConfirmations.TryRemove(orderId, out _);
            }
        }

        public Task<bool> CancelOrderAsync(string orderId, CancellationToken cancellationToken = default)
        {
            EnsureOrderMutationAllowed();
            if (!int.TryParse(orderId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var brokerOrderId))
            {
                return Task.FromResult(false);
            }

            var client = GetConnectedClient();
            client.cancelOrder(brokerOrderId, new OrderCancel());
            return Task.FromResult(true);
        }

        public async Task<OrderStatusDto> ModifyOrderAsync(string brokerOrderId, OrderRequestDto request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            EnsureOrderMutationAllowed();
            var contract = await BuildOperationContractAsync(request, brokerOrderId, cancellationToken).ConfigureAwait(false);
            if (!int.TryParse(brokerOrderId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var orderId) || orderId <= 0)
            {
                throw new ArgumentException("A valid numeric IBKR broker order id is required for order modification.", nameof(brokerOrderId));
            }

            var client = GetConnectedClient();
            var order = BuildOrder(orderId, request);
            var confirmation = NewTcs<OrderStatusDto>();

            if (!_pendingOrderConfirmations.TryAdd(orderId, confirmation))
            {
                throw new InvalidOperationException($"Duplicate pending IBKR order modification id {orderId}.");
            }

            try
            {
                _logger.LogInformation(
                    "Modifying IBKR order {OrderId}: {Side} {Quantity} {Symbol} {Type} limit={LimitPrice} stop={StopPrice}",
                    orderId,
                    request.Side,
                    request.Quantity,
                    request.Symbol,
                    request.Type,
                    request.LimitPrice,
                    request.StopPrice);

                EnsureForexEntryFeed(request, contract);
                client.placeOrder(orderId, contract, order);

                try
                {
                    return await confirmation.Task.WaitAsync(BrokerResponseTimeout, cancellationToken).ConfigureAwait(false);
                }
                catch (TimeoutException ex)
                {
                    throw new BrokerOrderStateUnknownException($"IBKR did not confirm order modification {orderId} before timeout. Reconciliation is required.", ex);
                }
            }
            finally
            {
                _pendingOrderConfirmations.TryRemove(orderId, out _);
            }
        }

        public async Task<IEnumerable<OrderStatusDto>> GetOpenOrdersAsync(CancellationToken cancellationToken = default)
        {
            var client = GetConnectedClient();
            var requestId = GetNextRequestId();
            var request = new OpenOrdersRequest();
            _openOrdersRequests[requestId] = request;

            client.reqAllOpenOrders();

            try
            {
                return await request.Completion.Task.WaitAsync(BrokerResponseTimeout, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _openOrdersRequests.TryRemove(requestId, out _);
            }
        }

        public async Task<AccountInfo> GetAccountInfoAsync(string accountId, CancellationToken cancellationToken = default)
        {
            var client = GetConnectedClient();
            var requestId = GetNextRequestId();
            var request = new AccountSummaryRequest(accountId);
            _accountRequests[requestId] = request;

            client.reqAccountSummary(requestId, "All", string.Join(",", AccountSummaryTags));

            try
            {
                return await request.Completion.Task.WaitAsync(BrokerResponseTimeout, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                TryBrokerCall(() => client.cancelAccountSummary(requestId), "cancel account summary");
                _accountRequests.TryRemove(requestId, out _);
            }
        }

        public async Task<IEnumerable<PositionDto>> GetPositionsAsync(string accountId, CancellationToken cancellationToken = default)
        {
            var client = GetConnectedClient();
            var requestId = GetNextRequestId();
            var request = new PositionsRequest(accountId);
            _positionRequests[requestId] = request;

            client.reqPositions();

            try
            {
                return await request.Completion.Task.WaitAsync(BrokerResponseTimeout, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                TryBrokerCall(client.cancelPositions, "cancel positions");
                _positionRequests.TryRemove(requestId, out _);
            }
        }

        public async Task<IEnumerable<MarketBar>> GetHistoricalBarsAsync(HistoricalBarRequest historicalRequest, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(historicalRequest);
            var startUtc = ToUtc(historicalRequest.StartUtc);
            var endUtc = ToUtc(historicalRequest.EndUtc);
            if (endUtc <= startUtc) throw new ArgumentOutOfRangeException(nameof(historicalRequest), "Historical request end must be after start.");
            var instrument = ResolveInstrument(historicalRequest.Symbol, historicalRequest.InstrumentId);
            var contract = IbkrContractFactory.Create(instrument);
            var profile = IbkrDataProfile.For(instrument);
            var client = GetConnectedClient();
            var requestId = GetNextRequestId();
            var request = new HistoricalBarsRequest(historicalRequest.Symbol, NormalizeTimeframe(historicalRequest.Timeframe)) { Profile = profile };
            _historicalRequests[requestId] = request;

            client.reqHistoricalData(
                requestId,
                contract,
                endUtc.ToString("yyyyMMdd HH:mm:ss 'UTC'", CultureInfo.InvariantCulture),
                BuildDuration(startUtc, endUtc),
                ToIbkrBarSize(historicalRequest.Timeframe),
                profile.WhatToShow,
                profile.UseRegularHours,
                2,
                false,
                []);

            try
            {
                return await request.Completion.Task.WaitAsync(BrokerResponseTimeout, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                TryBrokerCall(() => client.cancelHistoricalData(requestId), "cancel historical data");
                _historicalRequests.TryRemove(requestId, out _);
            }
        }

        public Task<IMarketDataSubscription> SubscribeAsync(string symbol, string timeframe, CancellationToken cancellationToken = default)
        {
            var instrument = ResolveInstrument(symbol);
            var contract = IbkrContractFactory.Create(instrument);
            var profile = IbkrDataProfile.For(instrument);
            var client = GetConnectedClient();
            var requestId = GetNextRequestId();
            var normalizedTimeframe = NormalizeTimeframe(timeframe);
            var channel = Channel.CreateBounded<MarketBar>(new BoundedChannelOptions(128)
            {
                FullMode = BoundedChannelFullMode.DropOldest,
                SingleReader = false,
                SingleWriter = true
            });
            var subscription = new StreamingSubscription(requestId, channel, () =>
            {
                _subscriptions.TryRemove(requestId, out _);
                TryBrokerCall(() => client.cancelHistoricalData(requestId), "cancel streaming historical data");
            });
            subscription.SetContext(symbol, normalizedTimeframe);
            subscription.Profile = profile;

            _subscriptions[requestId] = subscription;

            client.reqHistoricalData(
                requestId,
                contract,
                string.Empty,
                BuildDuration(timeframe, 50),
                ToIbkrBarSize(timeframe),
                profile.WhatToShow,
                profile.UseRegularHours,
                2,
                true,
                []);

            return Task.FromResult<IMarketDataSubscription>(subscription);
        }

        public Task<ITickMarketDataSubscription> SubscribeTicksAsync(string instrumentId, string symbol, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var instrument = ResolveInstrument(symbol, instrumentId);
            var contract = IbkrContractFactory.Create(instrument);
            var profile = IbkrDataProfile.For(instrument);
            var client = GetConnectedClient();
            var tradeId = GetNextRequestId();
            var quoteId = GetNextRequestId();
            var referenceId = profile.RequestTrades ? 0 : GetNextRequestId();
            var subscription = new TickSubscription(instrumentId, symbol, _tickQueueCapacity, () =>
            {
                _tickSubscriptions.TryRemove(tradeId, out _);
                _tickSubscriptions.TryRemove(quoteId, out _);
                if (referenceId != 0)
                {
                    _fxReferenceSubscriptions.TryRemove(referenceId, out _);
                    TryBrokerCall(() => client.cancelMktData(referenceId), "cancel FX L1 reference");
                }
                if (profile.RequestTrades) TryBrokerCall(() => client.cancelTickByTickData(tradeId), "cancel trade tick data");
                TryBrokerCall(() => client.cancelTickByTickData(quoteId), "cancel bid/ask tick data");
            }, profile.TickSource, profile.RequestTrades);
            if (referenceId != 0)
            {
                var previous = _fxFeedGuards.GetValueOrDefault(instrumentId)?.Snapshot();
                var guard = new ForexFeedConsistencyGuard(instrumentId, _fxFeedSettings, changed: snapshot =>
                {
                    var level = snapshot.State is "Healthy" or "WarmingUp" or "WaitingForReference" or "Stopped"
                        ? LogLevel.Information : LogLevel.Error;
                    _logger.Log(level, "FX feed consistency Instrument={Instrument} State={State} CanUsePrices={CanUsePrices} Reason={Reason}",
                        snapshot.InstrumentId, snapshot.State, snapshot.CanUsePrices, snapshot.Reason);
                    if (level == LogLevel.Error) subscription.Complete(snapshot.Reason);
                }, previous: previous);
                subscription.ConsistencyGuard = guard;
                _fxFeedGuards[instrumentId] = guard;
                _fxReferenceSubscriptions[referenceId] = subscription;
            }
            if (profile.RequestTrades) _tickSubscriptions[tradeId] = subscription;
            _tickSubscriptions[quoteId] = subscription;
            try
            {
                if (profile.RequestTrades) client.reqTickByTickData(tradeId, contract, "AllLast", 0, false);
                if (referenceId != 0) client.reqMktData(referenceId, contract, "", false, false, []);
                client.reqTickByTickData(quoteId, contract, "BidAsk", 0, false);
                if (referenceId != 0)
                    subscription.StartReferenceRefresh(() =>
                    {
                        if (!subscription.ConsistencyGuard!.BeginReferenceRefresh()) return;
                        _fxReferenceSubscriptions.TryRemove(referenceId, out _);
                        client.cancelMktData(referenceId);
                        referenceId = GetNextRequestId();
                        _fxReferenceSubscriptions[referenceId] = subscription;
                        client.reqMktData(referenceId, contract, "", false, false, []);
                    }, TimeSpan.FromSeconds(Math.Min(1, _fxFeedSettings.ReferenceMaximumAgeSeconds / 4d)));
                return Task.FromResult<ITickMarketDataSubscription>(subscription);
            }
            catch
            {
                subscription.DisposeAsync().AsTask().GetAwaiter().GetResult();
                throw;
            }
        }

        public async Task<IbkrContractProbe> ProbeContractAsync(ConfiguredInstrument instrument, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(instrument);
            cancellationToken.ThrowIfCancellationRequested();
            var configured = ResolveInstrument(instrument.Symbol, instrument.InstrumentId);
            if (!configured.ContractKey.Equals(instrument.ContractKey, StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Probe contract does not match the configured instrument.", nameof(instrument));
            var contract = IbkrContractFactory.Create(configured);
            var client = GetConnectedClient();
            var requestId = GetNextRequestId();
            var request = new ContractDetailsRequest(instrument);
            _contractRequests[requestId] = request;
            try
            {
                client.reqContractDetails(requestId, contract);
                return await request.Completion.Task.WaitAsync(BrokerResponseTimeout, cancellationToken).ConfigureAwait(false);
            }
            catch (TimeoutException)
            {
                return new IbkrContractProbe("TimedOut");
            }
            finally
            {
                _contractRequests.TryRemove(requestId, out _);
            }
        }

        public override void nextValidId(int orderId)
        {
            if (orderId <= 0) return;
            Interlocked.Exchange(ref _nextOrderId, orderId);
            _apiHandshake.TrySetResult(true);
            _ = PublishReadinessAsync(!_options.ReadOnlyDiagnostics);
        }

        public override void managedAccounts(string accountsList)
        {
            var accounts = accountsList.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            _configuredAccountRecognized = string.IsNullOrWhiteSpace(_options.AccountId)
                ? null
                : accounts.Contains(_options.AccountId, StringComparer.OrdinalIgnoreCase);
            _managedAccountsReceived = true;
            _logger.LogInformation("IBKR managed accounts received; count={AccountCount}; configured account match={AccountMatch}", accounts.Length, _configuredAccountRecognized);
        }

        public override void connectionClosed()
        {
            Volatile.Write(ref _upstreamUnavailable, 1);
            foreach (var subscription in _tickSubscriptions.Values.Distinct()) subscription.Complete("IBKR connection closed.");
            _logger.LogWarning("IBKR connection closed.");
            _managedAccountsReceived = false;
            _configuredAccountRecognized = null;
            _ = PublishReadinessAsync(false);
            _ = PublishConnectionStatusAsync(ConnectionStatus.Disconnected);
        }

        public override void error(Exception e)
        {
            Volatile.Write(ref _upstreamUnavailable, 1);
            foreach (var subscription in _tickSubscriptions.Values.Distinct()) subscription.Complete("IBKR exception callback.");
            _logger.LogError(e, "IBKR exception callback.");
            _ = PublishReadinessAsync(false);
            _ = PublishConnectionStatusAsync(ConnectionStatus.Failed);
        }

        public override void error(string str)
        {
            _logger.LogError("IBKR error callback: {Message}", str);
        }

        public override void error(int id, long errorTime, int errorCode, string errorMsg, string advancedOrderRejectJson)
        {
            _logger.LogWarning("IBKR error id={Id} code={ErrorCode}: {Message}", id, errorCode, errorMsg);

            if (_pendingOrderConfirmations.TryGetValue(id, out var orderTcs))
            {
                orderTcs.TrySetResult(new OrderStatusDto
                {
                    OrderId = id.ToString(CultureInfo.InvariantCulture),
                    BrokerOrderId = id.ToString(CultureInfo.InvariantCulture),
                    Status = "Rejected",
                    TimestampUtc = DateTime.UtcNow,
                    Message = string.IsNullOrWhiteSpace(advancedOrderRejectJson)
                        ? errorMsg
                        : $"{errorMsg}; advancedOrderRejectJson present"
                });
            }

            if (_historicalRequests.TryGetValue(id, out var historicalRequest))
            {
                historicalRequest.Completion.TrySetException(
                    new InvalidOperationException($"IBKR historical data error {errorCode}: {errorMsg}"));
            }

            if (_contractRequests.TryGetValue(id, out var contractRequest))
            {
                contractRequest.Completion.TrySetResult(new IbkrContractProbe("BrokerError", ErrorCode: errorCode));
            }

            if (_subscriptions.TryGetValue(id, out var stream))
            {
                _marketDataErrors[stream.Symbol] = errorCode;
            }
            if (_tickSubscriptions.TryGetValue(id, out var tickSubscription))
            {
                _marketDataErrors[tickSubscription.Symbol] = errorCode;
                tickSubscription.Complete($"IBKR tick request error {errorCode}: {errorMsg}");
            }
            OnForexReference(id, subscription => subscription.Complete($"FX L1 reference request failed with broker code {errorCode}; tick prices blocked."));

            if (errorCode is 1100 or 1300)
            {
                foreach (var guard in _fxFeedGuards.Values) guard.Disconnect();
                Volatile.Write(ref _upstreamUnavailable, 1);
                _ = PublishReadinessAsync(false);
                _ = PublishConnectionStatusAsync(ConnectionStatus.Disconnected);
            }
            else if (errorCode is 1101 or 1102)
            {
                Volatile.Write(ref _upstreamUnavailable, 0);
                _ = PublishConnectionStatusAsync(ConnectionStatus.Connected);
                _ = PublishReadinessAsync(!_options.ReadOnlyDiagnostics && _nextOrderId > 0);
            }
        }

        public override void contractDetails(int reqId, ContractDetails contractDetails)
        {
            if (_contractRequests.TryGetValue(reqId, out var request)) request.Add(contractDetails);
        }

        public override void contractDetailsEnd(int reqId)
        {
            if (_contractRequests.TryGetValue(reqId, out var request)) request.Complete();
        }

        public override void accountSummary(int reqId, string account, string tag, string value, string currency)
        {
            if (!_accountRequests.TryGetValue(reqId, out var request)) return;
            request.Record(account, tag, value, currency);
        }

        public override void accountSummaryEnd(int reqId)
        {
            CompleteAccountSummaryRequest(reqId);
        }

        public override void accountSummaryProtoBuf(IBApi.protobuf.AccountSummary accountSummaryProto)
        {
            if (!_accountRequests.TryGetValue(accountSummaryProto.ReqId, out var request)) return;
            request.Record(accountSummaryProto.Account, accountSummaryProto.Tag, accountSummaryProto.Value, accountSummaryProto.Currency);
        }

        public override void accountSummaryEndProtoBuf(IBApi.protobuf.AccountSummaryEnd accountSummaryEndProto)
        {
            CompleteAccountSummaryRequest(accountSummaryEndProto.ReqId);
        }

        public override void position(string account, Contract contract, decimal pos, double avgCost)
        {
            RecordPosition(new PositionDto
            {
                AccountId = account,
                Symbol = CanonicalBrokerSymbol(contract.Symbol, contract.SecType, contract.Currency),
                SecurityType = contract.SecType, Currency = contract.Currency, ContractId = contract.ConId,
                Quantity = pos,
                AveragePrice = ToDecimal(avgCost)
            });
        }

        public override void positionProtoBuf(IBApi.protobuf.Position positionProto)
        {
            RecordPosition(new PositionDto
            {
                AccountId = positionProto.Account ?? string.Empty,
                Symbol = CanonicalBrokerSymbol(positionProto.Contract?.Symbol, positionProto.Contract?.SecType, positionProto.Contract?.Currency),
                SecurityType = positionProto.Contract?.SecType, Currency = positionProto.Contract?.Currency, ContractId = positionProto.Contract?.ConId,
                Quantity = ToDecimal(positionProto.Position_),
                AveragePrice = ToDecimal(positionProto.AvgCost)
            });
        }

        public override void positionEnd()
        {
            CompletePositionRequests();
        }

        public override void positionEndProtoBuf(IBApi.protobuf.PositionEnd positionEndProto)
        {
            CompletePositionRequests();
        }

        public override void openOrder(int orderId, Contract contract, Order order, OrderState orderState)
        {
            RecordOpenOrder(new OrderStatusDto
            {
                OrderId = orderId.ToString(CultureInfo.InvariantCulture),
                BrokerOrderId = orderId.ToString(CultureInfo.InvariantCulture),
                Status = "Submitted",
                TimestampUtc = DateTime.UtcNow,
                Symbol = CanonicalBrokerSymbol(contract.Symbol, contract.SecType, contract.Currency),
                AccountId = order.Account, LimitPrice = ToNullableDecimal(order.LmtPrice),
                RemainingQuantity = order.TotalQuantity,
                Side = order.Action,
                OrderType = order.OrderType,
                RequestedQuantity = order.TotalQuantity,
                StopPrice = ToNullableDecimal(order.AuxPrice),
                Message = orderState?.Status
            }, orderId);
        }

        public override void openOrderProtoBuf(IBApi.protobuf.OpenOrder openOrderProto)
        {
            RecordOpenOrder(new OrderStatusDto
            {
                OrderId = openOrderProto.OrderId.ToString(CultureInfo.InvariantCulture),
                BrokerOrderId = openOrderProto.OrderId.ToString(CultureInfo.InvariantCulture),
                Status = "Submitted",
                TimestampUtc = DateTime.UtcNow,
                Symbol = CanonicalBrokerSymbol(openOrderProto.Contract?.Symbol, openOrderProto.Contract?.SecType, openOrderProto.Contract?.Currency),
                AccountId = openOrderProto.Order?.Account, LimitPrice = ToNullableDecimal(openOrderProto.Order?.LmtPrice ?? 0d),
                RemainingQuantity = ToDecimal(openOrderProto.Order?.TotalQuantity),
                Side = openOrderProto.Order?.Action,
                OrderType = openOrderProto.Order?.OrderType,
                RequestedQuantity = ToDecimal(openOrderProto.Order?.TotalQuantity),
                StopPrice = ToNullableDecimal(openOrderProto.Order?.AuxPrice ?? 0d),
                Message = openOrderProto.OrderState?.Status
            }, openOrderProto.OrderId);
        }

        public override void openOrderEnd()
        {
            CompleteOpenOrderRequests();
        }

        public override void openOrdersEndProtoBuf(IBApi.protobuf.OpenOrdersEnd openOrdersEndProto)
        {
            CompleteOpenOrderRequests();
        }

        public override void orderStatus(int orderId, string status, decimal filled, decimal remaining, double avgFillPrice, long permId, int parentId, double lastFillPrice, int clientId, string whyHeld, double mktCapPrice)
        {
            HandleOrderStatus(orderId, status, filled, remaining, avgFillPrice, lastFillPrice, whyHeld);
        }

        public override void orderStatusProtoBuf(IBApi.protobuf.OrderStatus orderStatusProto)
        {
            HandleOrderStatus(
                orderStatusProto.OrderId,
                orderStatusProto.Status,
                ToDecimal(orderStatusProto.Filled),
                ToDecimal(orderStatusProto.Remaining),
                orderStatusProto.AvgFillPrice,
                orderStatusProto.LastFillPrice,
                orderStatusProto.WhyHeld);
        }

        private void CompleteAccountSummaryRequest(int reqId)
        {
            if (!_accountRequests.TryGetValue(reqId, out var request)) return;

            var account = request.Build();
            request.Completion.TrySetResult(account);
            _ = InvokeAccountUpdatedAsync(account);
        }

        private void RecordPosition(PositionDto dto)
        {
            _positions[$"{dto.AccountId}:{dto.Symbol}"] = dto;
            foreach (var request in _positionRequests.Values)
            {
                request.Record(dto);
            }

            _ = InvokePositionUpdatedAsync(dto);
        }

        private void CompletePositionRequests()
        {
            foreach (var request in _positionRequests.Values)
            {
                request.Completion.TrySetResult(request.Build());
            }
        }

        private void RecordOpenOrder(OrderStatusDto dto, int orderId)
        {
            _openOrders[orderId] = dto;
            foreach (var request in _openOrdersRequests.Values)
            {
                request.Record(dto);
            }

            CompletePendingOrder(orderId, dto);
            _ = InvokeOrderStatusUpdatedAsync(dto);
        }

        private void CompleteOpenOrderRequests()
        {
            foreach (var request in _openOrdersRequests.Values)
            {
                request.Completion.TrySetResult(_openOrders.Values.ToArray());
            }
        }

        private void HandleOrderStatus(int orderId, string status, decimal filled, decimal remaining, double avgFillPrice, double lastFillPrice, string whyHeld)
        {
            var dto = new OrderStatusDto
            {
                OrderId = orderId.ToString(CultureInfo.InvariantCulture),
                BrokerOrderId = orderId.ToString(CultureInfo.InvariantCulture),
                Status = NormalizeOrderStatus(status, filled, remaining),
                TimestampUtc = DateTime.UtcNow,
                Symbol = _openOrders.TryGetValue(orderId, out var openOrder) ? openOrder.Symbol
                    : _fxSubmittedOrders.TryGetValue(orderId, out var submitted) ? submitted.Symbol : null,
                AccountId = openOrder?.AccountId, Side = openOrder?.Side, OrderType = openOrder?.OrderType,
                RequestedQuantity = openOrder?.RequestedQuantity, LimitPrice = openOrder?.LimitPrice, StopPrice = openOrder?.StopPrice,
                FilledQuantity = filled,
                RemainingQuantity = remaining,
                AverageFillPrice = ToNullableDecimal(avgFillPrice),
                LastFillPrice = ToNullableDecimal(lastFillPrice),
                Message = whyHeld
            };

            if (IsOpenStatus(dto.Status))
            {
                _openOrders[orderId] = dto;
            }
            else
            {
                _openOrders.TryRemove(orderId, out _);
            }

            CompletePendingOrder(orderId, dto);
            _ = InvokeOrderStatusUpdatedAsync(dto);
            if (filled > 0 && remaining == 0)
            {
                _ = InvokeOrderFilledAsync(dto);
            }
        }

        public override void execDetails(int reqId, Contract contract, Execution execution)
        {
            var orderId = execution.OrderId;
            var remaining = _openOrders.TryGetValue(orderId, out var current) ? current.RemainingQuantity : 0m;
            var dto = new OrderStatusDto
            {
                OrderId = orderId.ToString(CultureInfo.InvariantCulture),
                BrokerOrderId = orderId.ToString(CultureInfo.InvariantCulture),
                Status = remaining > 0m ? "PartiallyFilled" : "Unknown",
                TimestampUtc = ParseIbkrExecutionTime(execution.Time),
                Symbol = CanonicalBrokerSymbol(contract.Symbol, contract.SecType, contract.Currency),
                AccountId = execution.AcctNumber,
                FilledQuantity = execution.CumQty,
                IndividualFillQuantity = execution.Shares,
                RemainingQuantity = remaining,
                AverageFillPrice = ToNullableDecimal(execution.AvgPrice),
                LastFillPrice = ToNullableDecimal(execution.Price),
                Commission = _commissionsByExecutionId.TryGetValue(execution.ExecId ?? string.Empty, out var commission) ? commission : null,
                CommissionCurrency = _commissionCurrenciesByExecutionId.GetValueOrDefault(execution.ExecId ?? string.Empty),
                BrokerExecutionId = execution.ExecId,
                Message = execution.Side
            };

            if (!string.IsNullOrWhiteSpace(execution.ExecId)) _executionsById[execution.ExecId] = dto;
            _ = InvokeOrderFilledAsync(dto);
        }

        public override void commissionAndFeesReport(CommissionAndFeesReport commissionAndFeesReport)
        {
            if (string.IsNullOrWhiteSpace(commissionAndFeesReport.ExecId)) return;
            var executionId = commissionAndFeesReport.ExecId;
            var commission = ToDecimal(commissionAndFeesReport.CommissionAndFees);
            _commissionsByExecutionId[executionId] = commission;
            _commissionCurrenciesByExecutionId[executionId] = commissionAndFeesReport.Currency;
            if (_executionsById.TryGetValue(executionId, out var execution))
            {
                _ = InvokeOrderFilledAsync(new OrderStatusDto
                {
                    OrderId = execution.OrderId,
                    BrokerOrderId = execution.BrokerOrderId,
                    Status = execution.Status,
                    TimestampUtc = DateTime.UtcNow,
                    Symbol = execution.Symbol,
                    FilledQuantity = execution.FilledQuantity,
                    IndividualFillQuantity = execution.IndividualFillQuantity,
                    RemainingQuantity = execution.RemainingQuantity,
                    AverageFillPrice = execution.AverageFillPrice,
                    LastFillPrice = execution.LastFillPrice,
                    Commission = commission,
                    CommissionCurrency = commissionAndFeesReport.Currency,
                    AccountId = execution.AccountId,
                    BrokerExecutionId = executionId,
                    IsCommissionUpdate = true,
                    Message = "Late IBKR commission update."
                });
            }
        }

        public override void historicalData(int reqId, Bar bar)
        {
            if (_historicalRequests.TryGetValue(reqId, out var historicalRequest))
            {
                historicalRequest.Record(ToMarketBar(historicalRequest.Symbol, historicalRequest.Timeframe, bar, historicalRequest.Profile));
            }

            if (_subscriptions.TryGetValue(reqId, out var subscription))
            {
                subscription.RecordBackfillBar();
            }
        }

        public override void tickByTickAllLast(int reqId, int tickType, long time, double price, decimal size, TickAttribLast tickAttribLast, string exchange, string specialConditions)
        {
            if (_tickSubscriptions.TryGetValue(reqId, out var subscription))
            {
                subscription.Publish(MarketDataEventKind.Trade, time, price, size);
                _marketDataErrors.TryRemove(subscription.Symbol, out _);
            }
        }

        public override void tickByTickBidAsk(int reqId, long time, double bidPrice, double askPrice, decimal bidSize, decimal askSize, TickAttribBidAsk tickAttribBidAsk)
        {
            if (_tickSubscriptions.TryGetValue(reqId, out var subscription))
            {
                subscription.PublishQuote(time, bidPrice, askPrice, bidSize, askSize);
                _marketDataErrors.TryRemove(subscription.Symbol, out _);
            }
        }

        public override void tickPrice(int tickerId, int field, double price, TickAttrib attribs)
        {
            OnForexReference(tickerId, subscription => subscription.ConsistencyGuard?.ReferencePrice(field, price));
        }

        public override void tickSize(int tickerId, int field, decimal size)
        {
            if (size >= 0 && size != decimal.MaxValue)
                OnForexReference(tickerId, subscription => subscription.ConsistencyGuard?.ReferenceSize(field));
        }

        public override void marketDataType(int reqId, int marketDataType)
        {
            OnForexReference(reqId, subscription => subscription.ConsistencyGuard?.ReferenceType(marketDataType));
        }

        private void OnForexReference(int requestId, Action<TickSubscription> apply)
        {
            if (!_fxReferenceSubscriptions.TryGetValue(requestId, out var subscription)) return;
            subscription.WithReferenceLock(() =>
            {
                // Refresh/disposal may have retired this ID since the initial lookup.
                if (_fxReferenceSubscriptions.TryGetValue(requestId, out var current) && ReferenceEquals(current, subscription))
                    apply(subscription);
            });
        }

        public override void historicalDataUpdate(int reqId, Bar bar)
        {
            if (_subscriptions.TryGetValue(reqId, out var subscription))
            {
                if (!subscription.BackfillCompleted)
                {
                    _logger.LogDebug(
                        "Ignoring IBKR historical update before backfill completion for {Symbol} {Timeframe}.",
                        subscription.Symbol,
                        subscription.Timeframe);
                    return;
                }

                _marketDataErrors.TryRemove(subscription.Symbol, out _);
                var marketBar = ToMarketBar(subscription.Symbol, subscription.Timeframe, bar, subscription.Profile);
                var completedBar = subscription.AcceptLiveUpdate(marketBar);
                if (completedBar == null)
                {
                    _logger.LogDebug(
                        "Buffered IBKR streaming update for current {Symbol} {Timeframe} bar at {TimestampUtc}; waiting for next bar before publishing.",
                        marketBar.Symbol,
                        marketBar.Timeframe,
                        marketBar.TimestampUtc);
                    return;
                }

                PublishMarketBar(subscription, completedBar);
            }
        }

        public override void historicalDataEnd(int reqId, string start, string end)
        {
            if (_historicalRequests.TryGetValue(reqId, out var request))
            {
                request.Completion.TrySetResult(request.Bars.ToArray());
            }

            if (_subscriptions.TryGetValue(reqId, out var subscription))
            {
                subscription.MarkBackfillCompleted();
                _logger.LogInformation(
                    "IBKR streaming historical backfill completed for {Symbol} {Timeframe}; completed live bars may now enter the trading pipeline.",
                    subscription.Symbol,
                    subscription.Timeframe);
            }
        }

        private async Task ProcessMessagesAsync(EReader reader, EReaderSignal signal, CancellationToken cancellationToken)
        {
            var report = Stopwatch.StartNew();
            long batches = 0, slowBatches = 0;
            double maximumMs = 0, totalMs = 0;
            while (!cancellationToken.IsCancellationRequested && IsConnected)
            {
                try
                {
                    signal.waitForSignal();
                    var started = Stopwatch.GetTimestamp();
                    try { ProcessProtocolMessages(reader.processMsgs); }
                    finally
                    {
                        var ms = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                        batches++; totalMs += ms; maximumMs = Math.Max(maximumMs, ms);
                        if (ms > 250) slowBatches++;
                        if (report.Elapsed >= TimeSpan.FromMinutes(1))
                        {
                            // Whole SDK queue drain, excluding signal wait; not per-message or wire latency.
                            _logger.Log(slowBatches > 0 ? LogLevel.Warning : LogLevel.Information,
                                "IBKR dispatch AsOfUtc={AsOfUtc:O} ElapsedSeconds={ElapsedSeconds} Batches={Batches} BatchesOver250Ms={SlowBatches} MeanBatchMs={MeanBatchMs} MaxBatchMs={MaxBatchMs}",
                                DateTime.UtcNow, report.Elapsed.TotalSeconds, batches, slowBatches, totalMs / batches, maximumMs);
                            report.Restart(); batches = slowBatches = 0; maximumMs = totalMs = 0;
                        }
                    }
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    _logger.LogError(ex, "IBKR reader loop failed.");
                    await PublishReadinessAsync(false).ConfigureAwait(false);
                    await PublishConnectionStatusAsync(ConnectionStatus.Failed).ConfigureAwait(false);
                    return;
                }
            }
        }

        internal static void ProcessProtocolMessages(Action processMessages)
        {
            // IBKR 10.49 protobuf double decoding uses CurrentCulture (Util.StringToDoubleMax).
            // The wire format always uses '.', even on a Croatian/German Windows installation.
            // Scope the workaround to decoding; never change the application's default/UI culture.
            var previous = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                processMessages();
            }
            finally { CultureInfo.CurrentCulture = previous; }
        }

        private EClientSocket GetConnectedClient()
        {
            var client = _client;
            if (client?.IsConnected() != true)
            {
                throw new InvalidOperationException("IBKR is not connected.");
            }

            return client;
        }

        private int GetNextOrderId()
        {
            var id = Interlocked.Increment(ref _nextOrderId) - 1;
            if (id <= 0)
            {
                throw new InvalidOperationException("IBKR has not provided a valid order id yet.");
            }

            return id;
        }

        private int GetNextRequestId() => Interlocked.Increment(ref _nextRequestId);

        private ConfiguredInstrument ResolveInstrument(string symbol, string? instrumentId = null)
        {
            if (string.IsNullOrWhiteSpace(symbol)) throw new ArgumentException("symbol is required", nameof(symbol));
            var matches = _instruments.Where(item => item.Symbol.Equals(symbol.Trim(), StringComparison.OrdinalIgnoreCase)
                && (instrumentId is null || item.InstrumentId.Equals(instrumentId, StringComparison.OrdinalIgnoreCase))).ToArray();
            if (matches.Length != 1)
                throw new ArgumentException("A unique configured instrument with matching symbol and identity is required.", nameof(symbol));
            return matches[0];
        }

        private void EnsureOrderMutationAllowed()
        {
            if (_options.ReadOnlyDiagnostics)
                throw new InvalidOperationException("Order mutations are disabled in read-only diagnostics.");
        }

        private Order BuildOrder(int orderId, OrderRequestDto request)
        {
            var order = new Order
            {
                OrderId = orderId,
                Action = request.Side.Trim().ToUpperInvariant(),
                TotalQuantity = request.Quantity,
                OrderType = ToIbkrOrderType(request.Type),
                Tif = "DAY",
                Account = _options.AccountId ?? string.Empty,
                Transmit = request.Transmit ?? true,
                OrderRef = BuildOrderRef(request)
            };

            if (int.TryParse(request.ParentBrokerOrderId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parentOrderId))
            {
                order.ParentId = parentOrderId;
                if (request.Side.Equals("SELL", StringComparison.OrdinalIgnoreCase))
                {
                    order.OcaGroup = $"TradingBot:{parentOrderId}";
                    // Reduce the other exit after a partial fill while blocking simultaneous routing.
                    order.OcaType = 2;
                }
            }

            if (order.OrderType is "LMT" or "STP LMT")
            {
                order.LmtPrice = (double)(request.LimitPrice ?? 0m);
            }

            if (order.OrderType is "STP" or "STP LMT")
            {
                order.AuxPrice = (double)(request.StopPrice ?? request.LimitPrice ?? 0m);
            }

            return order;
        }

        private static string BuildOrderRef(OrderRequestDto request)
        {
            var created = request.CreatedAtUtc == default ? DateTime.UtcNow : request.CreatedAtUtc;
            var role = string.IsNullOrWhiteSpace(request.Role) ? "Order" : request.Role;
            return $"TradingBot:{role}:{created:yyyyMMddHHmmssfff}";
        }

        private static string ToIbkrOrderType(string type)
        {
            return type.Trim().ToUpperInvariant() switch
            {
                "LIMIT" or "LMT" => "LMT",
                "STOP" or "STP" => "STP",
                "STOP_LIMIT" or "STP_LMT" or "STP LMT" => "STP LMT",
                "MARKET" or "MKT" => "MKT",
                _ => throw new ArgumentException($"Unsupported IBKR order type '{type}'.")
            };
        }

        private static string NormalizeOrderStatus(string status, decimal filled, decimal remaining)
        {
            if (filled > 0 && remaining > 0) return "PartiallyFilled";
            return status;
        }

        private static bool IsOpenStatus(string status)
        {
            return status.Equals("Submitted", StringComparison.OrdinalIgnoreCase)
                || status.Equals("PreSubmitted", StringComparison.OrdinalIgnoreCase)
                || status.Equals("PendingSubmit", StringComparison.OrdinalIgnoreCase)
                || status.Equals("PartiallyFilled", StringComparison.OrdinalIgnoreCase);
        }

        private void CompletePendingOrder(int orderId, OrderStatusDto status)
        {
            if (_pendingOrderConfirmations.TryGetValue(orderId, out var tcs))
            {
                tcs.TrySetResult(status);
            }
        }

        private static string NormalizeTimeframe(string timeframe)
        {
            return timeframe.Trim().ToLowerInvariant() switch
            {
                "1m" or "1 min" or "1 minute" => "1m",
                "5m" or "5 mins" or "5 minutes" => "5m",
                "15m" or "15 mins" or "15 minutes" => "15m",
                _ => throw new ArgumentException($"Unsupported timeframe '{timeframe}'.")
            };
        }

        private static string ToIbkrBarSize(string timeframe)
        {
            return NormalizeTimeframe(timeframe) switch
            {
                "1m" => "1 min",
                "5m" => "5 mins",
                "15m" => "15 mins",
                _ => "1 min"
            };
        }

        private static string BuildDuration(string timeframe, int count)
        {
            var secondsPerBar = NormalizeTimeframe(timeframe) switch
            {
                "1m" => 60,
                "5m" => 300,
                "15m" => 900,
                _ => 60
            };

            return $"{Math.Max(secondsPerBar * (count + 2), secondsPerBar)} S";
        }

        private static string BuildDuration(DateTime startUtc, DateTime endUtc)
        {
            var duration = endUtc - startUtc;
            return duration.TotalDays >= 1d
                ? $"{Math.Max(1, (int)Math.Ceiling(duration.TotalDays))} D"
                : $"{Math.Max(1, (int)Math.Ceiling(duration.TotalSeconds))} S";
        }

        private static DateTime ToUtc(DateTime value) => value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
            _ => value.ToUniversalTime()
        };

        private void PublishMarketBar(StreamingSubscription subscription, MarketBar marketBar)
        {
            if (!subscription.Channel.Writer.TryWrite(marketBar))
            {
                _logger.LogWarning("Dropped IBKR market bar for {Symbol} {Timeframe}; subscription channel is full.", subscription.Symbol, subscription.Timeframe);
            }
        }

        internal static MarketBar ToMarketBar(string symbol, string timeframe, Bar bar, IbkrDataProfile? profile = null)
        {
            return new MarketBar
            {
                Symbol = symbol,
                Timeframe = timeframe,
                TimestampUtc = ParseIbkrBarTime(bar.Time),
                ReceivedTimeUtc = DateTime.UtcNow,
                Source = profile?.BarSource ?? "IBKR",
                IsFinal = true,
                Open = ToDecimal(bar.Open),
                High = ToDecimal(bar.High),
                Low = ToDecimal(bar.Low),
                Close = ToDecimal(bar.Close),
                Volume = profile?.RequestTrades == false ? null : bar.Volume
            };
        }

        private static DateTime ParseIbkrBarTime(string value)
        {
            if (long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var unixSeconds))
            {
                return DateTimeOffset.FromUnixTimeSeconds(unixSeconds).UtcDateTime;
            }

            if (DateTime.TryParseExact(value, "yyyyMMdd  HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var exactWithDoubleSpace))
            {
                return exactWithDoubleSpace.ToUniversalTime();
            }

            if (DateTime.TryParseExact(value, "yyyyMMdd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var exact))
            {
                return exact.ToUniversalTime();
            }

            if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var parsed))
            {
                return parsed.ToUniversalTime();
            }

            return DateTime.UtcNow;
        }

        private static DateTime ParseIbkrExecutionTime(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? DateTime.UtcNow : ParseIbkrBarTime(value);
        }

        private static decimal ToDecimal(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value == double.MaxValue) return 0m;
            return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }

        private static decimal ToDecimal(string? value)
        {
            return decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : 0m;
        }

        private static decimal? ToNullableDecimal(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value == double.MaxValue || value == 0d) return null;
            return Convert.ToDecimal(value, CultureInfo.InvariantCulture);
        }

        private static TaskCompletionSource<T> NewTcs<T>()
        {
            return new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        private void TryBrokerCall(Action action, string operation)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "IBKR cleanup operation failed: {Operation}", operation);
            }
        }

        private Task PublishConnectionStatusAsync(ConnectionStatus status)
        {
            if (status == ConnectionStatus.Connected && Volatile.Read(ref _upstreamUnavailable) != 0)
                status = ConnectionStatus.Disconnected;
            return ConnectionStatusChanged?.Invoke(status) ?? Task.CompletedTask;
        }

        private Task PublishReadinessAsync(bool ready)
        {
            return ReadinessChanged?.Invoke(ready && Volatile.Read(ref _upstreamUnavailable) == 0) ?? Task.CompletedTask;
        }

        private Task InvokeMarketBarReceivedAsync(MarketBar bar)
        {
            return MarketBarReceived?.Invoke(bar) ?? Task.CompletedTask;
        }

        private Task InvokeAccountUpdatedAsync(AccountInfo account)
        {
            return AccountUpdated?.Invoke(account) ?? Task.CompletedTask;
        }

        private Task InvokePositionUpdatedAsync(PositionDto position)
        {
            return PositionUpdated?.Invoke(position) ?? Task.CompletedTask;
        }

        private Task InvokeOrderStatusUpdatedAsync(OrderStatusDto status)
        {
            return OrderStatusUpdated?.Invoke(status) ?? Task.CompletedTask;
        }

        private Task InvokeOrderFilledAsync(OrderStatusDto status)
        {
            return OrderFilled?.Invoke(status) ?? Task.CompletedTask;
        }

        public void Dispose()
        {
            StopAsync().GetAwaiter().GetResult();
        }

        private sealed class AccountSummaryRequest
        {
            private readonly string _requestedAccountId;
            private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, decimal>> _values = new(StringComparer.OrdinalIgnoreCase);
            private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, string>> _currencies = new(StringComparer.OrdinalIgnoreCase);

            public AccountSummaryRequest(string requestedAccountId)
            {
                _requestedAccountId = requestedAccountId;
            }

            public TaskCompletionSource<AccountInfo> Completion { get; } = NewTcs<AccountInfo>();

            public void Record(string account, string tag, string value, string currency)
            {
                if (!decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var decimalValue)) return;
                var accountValues = _values.GetOrAdd(account, _ => new ConcurrentDictionary<string, decimal>(StringComparer.OrdinalIgnoreCase));
                accountValues[tag] = decimalValue;
                _currencies.GetOrAdd(account, _ => new(StringComparer.OrdinalIgnoreCase))[tag] = currency;
            }

            public AccountInfo Build()
            {
                var selected = _values.FirstOrDefault(pair => string.IsNullOrWhiteSpace(_requestedAccountId)
                    || pair.Key.Equals(_requestedAccountId, StringComparison.OrdinalIgnoreCase));

                if (selected.Key == null)
                {
                    selected = _values.FirstOrDefault();
                }

                var accountId = selected.Key ?? _requestedAccountId;
                var values = selected.Value ?? new ConcurrentDictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

                return new AccountInfo
                {
                    AccountId = accountId ?? string.Empty,
                    Currency = _currencies.TryGetValue(accountId ?? "", out var currencies)
                        && AccountSummaryTags.All(tag => currencies.TryGetValue(tag, out var currency) && currency == "USD") ? "USD" : null,
                    NetLiquidation = values.TryGetValue("NetLiquidation", out var netLiquidation) ? netLiquidation : 0m,
                    AvailableFunds = values.TryGetValue("AvailableFunds", out var availableFunds) ? availableFunds : 0m,
                    BuyingPower = values.TryGetValue("BuyingPower", out var buyingPower) ? buyingPower : 0m,
                    MarginRequirement = values.TryGetValue("MaintMarginReq", out var marginRequirement) ? marginRequirement : 0m
                };
            }
        }

        private sealed class PositionsRequest
        {
            private readonly string _requestedAccountId;
            private readonly ConcurrentBag<PositionDto> _positions = new();

            public PositionsRequest(string requestedAccountId)
            {
                _requestedAccountId = requestedAccountId;
            }

            public TaskCompletionSource<IEnumerable<PositionDto>> Completion { get; } = NewTcs<IEnumerable<PositionDto>>();

            public void Record(PositionDto position)
            {
                if (!string.IsNullOrWhiteSpace(_requestedAccountId)
                    && !position.AccountId.Equals(_requestedAccountId, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                _positions.Add(position);
            }

            public IEnumerable<PositionDto> Build() => _positions.ToArray();
        }

        private sealed class OpenOrdersRequest
        {
            private readonly ConcurrentBag<OrderStatusDto> _orders = new();

            public TaskCompletionSource<IEnumerable<OrderStatusDto>> Completion { get; } = NewTcs<IEnumerable<OrderStatusDto>>();

            public void Record(OrderStatusDto order)
            {
                _orders.Add(order);
            }

            public IEnumerable<OrderStatusDto> Build() => _orders.ToArray();
        }

        private sealed class HistoricalBarsRequest
        {
            public HistoricalBarsRequest(string symbol, string timeframe)
            {
                Symbol = symbol;
                Timeframe = timeframe;
            }

            public string Symbol { get; }
            public string Timeframe { get; }
            public ConcurrentBag<MarketBar> Bars { get; } = new();
            public IbkrDataProfile? Profile { get; init; }
            public TaskCompletionSource<IEnumerable<MarketBar>> Completion { get; } = NewTcs<IEnumerable<MarketBar>>();

            public void Record(MarketBar bar)
            {
                Bars.Add(bar);
            }
        }

        private sealed class ContractDetailsRequest
        {
            private readonly ConfiguredInstrument _instrument;
            private readonly ConcurrentBag<ContractDetails> _details = new();
            public ContractDetailsRequest(ConfiguredInstrument instrument) => _instrument = instrument;
            public TaskCompletionSource<IbkrContractProbe> Completion { get; } = NewTcs<IbkrContractProbe>();

            public void Add(ContractDetails details) => _details.Add(details);

            public void Complete()
            {
                var results = _details.ToArray();
                var probe = IbkrContractFactory.Evaluate(_instrument, results);
                Completion.TrySetResult(probe);
            }
        }

        private sealed class StreamingSubscription : IMarketDataSubscription
        {
            private readonly Action _dispose;
            private readonly StreamingBarCompletionBuffer _completionBuffer = new();

            public StreamingSubscription(int requestId, Channel<MarketBar> channel, Action dispose)
            {
                RequestId = requestId;
                Channel = channel;
                _dispose = dispose;
            }

            public int RequestId { get; }
            public IbkrDataProfile? Profile { get; set; }
            public string Symbol { get; private set; } = string.Empty;
            public string Timeframe { get; private set; } = string.Empty;
            public bool BackfillCompleted { get; private set; }
            public int BackfillBarsIgnored { get; private set; }
            public Channel<MarketBar> Channel { get; }
            public ChannelReader<MarketBar> Reader => Channel.Reader;

            public void SetContext(string symbol, string timeframe)
            {
                Symbol = symbol;
                Timeframe = timeframe;
            }

            public void RecordBackfillBar()
            {
                BackfillBarsIgnored++;
            }

            public void MarkBackfillCompleted()
            {
                BackfillCompleted = true;
            }

            public MarketBar? AcceptLiveUpdate(MarketBar update)
            {
                return _completionBuffer.AcceptUpdate(update);
            }

            public ValueTask DisposeAsync()
            {
                _dispose();
                Channel.Writer.TryComplete();
                return ValueTask.CompletedTask;
            }
        }

        internal sealed class TickSubscription : ITickMarketDataSubscription
        {
            internal ForexFeedConsistencyGuard? ConsistencyGuard { get; set; }
            private readonly object _referenceRefreshLock = new();
            private Timer? _referenceRefreshTimer;
            private readonly Channel<CanonicalMarketDataEvent> _channel;
            private readonly Action _dispose;
            private readonly string _sessionId = Guid.NewGuid().ToString("N");
            private long _nextId;
            private long _droppedEvents;
            private int _disposed;
            private (double Price, decimal Size)? _lastBid;
            private (double Price, decimal Size)? _lastAsk;

            private readonly string _source;
            private readonly bool _allowTrades;

            public TickSubscription(string instrumentId, string symbol, int capacity, Action dispose,
                string source = "IBKR.TickByTick", bool allowTrades = true)
            {
                InstrumentId = instrumentId;
                Symbol = symbol;
                _dispose = dispose;
                _source = source;
                _allowTrades = allowTrades;
                _channel = Channel.CreateBounded<CanonicalMarketDataEvent>(new BoundedChannelOptions(capacity)
                {
                    FullMode = BoundedChannelFullMode.Wait,
                    SingleReader = true,
                    SingleWriter = true
                });
            }

            public string InstrumentId { get; }
            public string Symbol { get; }
            public ChannelReader<CanonicalMarketDataEvent> Reader => _channel.Reader;
            public long DroppedEvents => Interlocked.Read(ref _droppedEvents);

            internal void WithReferenceLock(Action callback)
            {
                lock (_referenceRefreshLock) { if (_disposed == 0) callback(); }
            }

            internal void StartReferenceRefresh(Action refresh, TimeSpan interval)
            {
                lock (_referenceRefreshLock)
                {
                    if (_disposed != 0) return;
                    _referenceRefreshTimer = new Timer(_ =>
                    {
                        lock (_referenceRefreshLock)
                        {
                            if (_disposed != 0) return;
                            try { refresh(); }
                            catch (Exception ex) { Complete($"FX L1 reference refresh failed ({ex.GetType().Name}); prices blocked."); }
                        }
                    }, null, interval, interval);
                }
            }

            public void PublishQuote(long epochSeconds, double bidPrice, double askPrice, decimal bidSize, decimal askSize)
            {
                if (_disposed != 0) return;
                if (ConsistencyGuard != null && !ConsistencyGuard.Accept(bidPrice, askPrice, out var failure))
                {
                    if (failure != null) Complete(failure);
                    return;
                }
                if (!_allowTrades)
                {
                    // Validate the callback as a pair before writing either side. Otherwise a zero/NaN
                    // bid can be silently discarded while its ask enters the dataset as a healthy orphan.
                    if (!ValidPrice(bidPrice) || !ValidPrice(askPrice) || bidPrice > askPrice)
                    {
                        Complete(FormattableString.Invariant($"Invalid FX BidAsk callback: epoch={epochSeconds}, bid={bidPrice:R}, ask={askPrice:R}, bidSize={bidSize}, askSize={askSize}. Neither side accepted; quote coverage is unknown."));
                        return;
                    }
                    var received = DateTime.UtcNow;
                    var pair = $"IBKR:FXQ:{_sessionId}:{Interlocked.Increment(ref _nextId)}";
                    PublishEvent(MarketDataEventKind.Bid, epochSeconds, bidPrice, bidSize, pair + ":bid", received);
                    PublishEvent(MarketDataEventKind.Ask, epochSeconds, askPrice, askSize, pair + ":ask", received);
                    return;
                }
                if (!_allowTrades || _lastBid != (bidPrice, bidSize))
                {
                    Publish(MarketDataEventKind.Bid, epochSeconds, bidPrice, bidSize);
                    _lastBid = (bidPrice, bidSize);
                }
                if (!_allowTrades || _lastAsk != (askPrice, askSize))
                {
                    Publish(MarketDataEventKind.Ask, epochSeconds, askPrice, askSize);
                    _lastAsk = (askPrice, askSize);
                }
            }

            public void Publish(MarketDataEventKind kind, long epochSeconds, double price, decimal size)
                => PublishEvent(kind, epochSeconds, price, size, null, DateTime.UtcNow);

            private static bool ValidPrice(double price) => double.IsFinite(price) && price > 0 && price < (double)decimal.MaxValue;

            private void PublishEvent(MarketDataEventKind kind, long epochSeconds, double price, decimal size, string? eventId, DateTime received)
            {
                if (!_allowTrades && kind == MarketDataEventKind.Trade) return;
                if (_disposed != 0 || !ValidPrice(price) || (_allowTrades && size < 0)) return;
                DateTime eventTime;
                try { eventTime = DateTimeOffset.FromUnixTimeSeconds(epochSeconds).UtcDateTime; }
                catch (ArgumentOutOfRangeException) { return; }
                var id = Interlocked.Increment(ref _nextId);
                var marketEvent = new CanonicalMarketDataEvent
                {
                    EventId = eventId ?? $"IBKR:TBT:{_sessionId}:{id}",
                    InstrumentId = InstrumentId,
                    Symbol = Symbol,
                    Kind = kind,
                    EventTimeUtc = eventTime,
                    ReceivedTimeUtc = received,
                    EnqueuedMonotonicTimestamp = System.Diagnostics.Stopwatch.GetTimestamp(),
                    Source = _source,
                    Price = Convert.ToDecimal(price, CultureInfo.InvariantCulture),
                    Size = size < 0 || size == decimal.MaxValue ? null : size,
                    IsFinal = true
                };
                if (!_channel.Writer.TryWrite(marketEvent)) Interlocked.Increment(ref _droppedEvents);
            }

            public void Complete(string reason)
            {
                ConsistencyGuard?.Fail(reason);
                _channel.Writer.TryComplete(new IOException(reason));
            }

            public ValueTask DisposeAsync()
            {
                if (Interlocked.Exchange(ref _disposed, 1) == 0)
                {
                    lock (_referenceRefreshLock)
                    {
                        _referenceRefreshTimer?.Dispose();
                        _dispose();
                    }
                    ConsistencyGuard?.Stop();
                    _channel.Writer.TryComplete();
                }
                return ValueTask.CompletedTask;
            }
        }
    }
}
