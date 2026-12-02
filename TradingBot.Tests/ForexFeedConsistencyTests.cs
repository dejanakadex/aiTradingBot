using System.Collections.Concurrent;
using System.Reflection;
using IBApi;
using Microsoft.Extensions.Logging.Abstractions;
using TradingBot.Application.Configuration;
using TradingBot.Application.DTOs;
using TradingBot.Infrastructure.Options;
using TradingBot.Infrastructure.Services;

namespace TradingBot.Tests;

public sealed class ForexFeedConsistencyTests
{
    private const double Bid = 1.08346, Ask = 1.08353;

    [Fact]
    public void RequiresBothRealtimeSidesAndWarmupCountAndDuration()
    {
        var clock = new TestClock(); var guard = New(clock);
        Assert.False(guard.Accept(Bid, Ask, out var error)); Assert.Null(error);
        guard.ReferenceSize(0); guard.ReferenceSize(3);
        guard.ReferencePrice(1, Bid); guard.ReferenceType(1);
        Assert.False(guard.Accept(Bid, Ask, out error)); Assert.Null(error);
        guard.ReferencePrice(2, Ask);
        for (var i = 0; i < 10; i++) Assert.False(guard.Accept(Bid, Ask, out _));
        clock.Advance(2);
        Assert.True(guard.Accept(Bid, Ask, out _));
        Assert.Equal("Healthy", guard.Snapshot().State);
        Assert.Equal(1, guard.Snapshot().AcceptedPairs);
        Assert.Equal(12, guard.Snapshot().WithheldPairs);
    }

    [Fact]
    public void ElapsedTimeAloneDoesNotSatisfyConsecutiveCount()
    {
        var clock = new TestClock(); var guard = New(clock); Reference(guard);
        Assert.False(guard.Accept(Bid, Ask, out _)); clock.Advance(2);
        for (var i = 0; i < 3; i++) Assert.False(guard.Accept(Bid, Ask, out _));
        Assert.True(guard.Accept(Bid, Ask, out _));
    }

    [Theory]
    [InlineData(0.00001, 0.00002)]
    [InlineData(0.0007, 0.00073)]
    [InlineData(1.08346, 1.09)]
    [InlineData(1.07, 1.08353)]
    public void IncidentPricesAreRejectedAtomicallyAndFaultIsTerminal(double bid, double ask)
    {
        var clock = new TestClock(); var guard = New(clock); Qualify(guard, clock);
        Assert.False(guard.Accept(bid, ask, out var error));
        Assert.Contains("mismatch", error); Assert.Equal("Mismatch", guard.Snapshot().State);
        Assert.False(guard.Snapshot().CanUsePrices);
        Assert.False(guard.Accept(Bid, Ask, out _));
        Assert.NotNull(guard.Snapshot().LastIncidentUtc);
        Assert.Equal(1, guard.Snapshot().AcceptedPairs);
    }

    [Theory]
    [InlineData(double.NaN, 1.1)]
    [InlineData(1.1, double.PositiveInfinity)]
    [InlineData(0, 1.1)]
    [InlineData(-1, 1.1)]
    [InlineData(1.2, 1.1)]
    public void InvalidTickPairCannotBeUsed(double bid, double ask)
    {
        var guard = New(new TestClock()); Reference(guard);
        Assert.False(guard.Accept(bid, ask, out var error)); Assert.NotNull(error);
        Assert.Equal("InvalidQuote", guard.Snapshot().State);
        // Diagnostic values are strings, including non-finite SDK doubles.
        Assert.NotEmpty(System.Text.Json.JsonSerializer.Serialize(guard.Snapshot()));
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void FrozenOrDelayedReferenceIsTerminal(int type)
    {
        var guard = New(new TestClock()); Reference(guard);
        guard.ReferenceType(type); guard.ReferenceType(1);
        Assert.False(guard.Accept(Bid, Ask, out _));
        Assert.Equal("NonRealtimeReference", guard.Snapshot().State);
    }

    [Fact]
    public void MissingReferenceExpiresAndOneFreshSideCannotMaskOtherStaleSide()
    {
        var clock = new TestClock(); var missing = New(clock);
        clock.Advance(15);
        Assert.False(missing.Accept(Bid, Ask, out var reason)); Assert.NotNull(reason);
        var guard = New(clock); Qualify(guard, clock); clock.Advance(6);
        guard.ReferencePrice(1, Bid);
        Assert.False(guard.Snapshot().CanUsePrices);
        Assert.False(guard.Accept(Bid, Ask, out reason)); Assert.NotNull(reason);
        Assert.Equal("ReferenceUnavailable", guard.Snapshot().State);
    }

    [Fact]
    public void SizeUpdatesRefreshKnownPricesButDoNotCreateMissingPrices()
    {
        var clock = new TestClock(); var guard = New(clock); Qualify(guard, clock);
        clock.Advance(4); guard.ReferenceSize(0); guard.ReferenceSize(3); clock.Advance(2);
        Assert.True(guard.Accept(Bid, Ask, out _));
        var empty = New(clock); empty.ReferenceType(1); empty.ReferenceSize(0); empty.ReferenceSize(3);
        Assert.False(empty.Accept(Bid, Ask, out _)); Assert.Null(empty.Snapshot().ReferenceBid);
    }

    [Fact]
    public void WallClockCorrectionDoesNotExtendReferenceFreshness()
    {
        var clock = new TestClock(); var guard = New(clock); Qualify(guard, clock);
        clock.WallOffset = TimeSpan.FromDays(-1); clock.Advance(6);
        Assert.False(guard.Snapshot().CanUsePrices);
        Assert.False(guard.Accept(Bid, Ask, out var reason)); Assert.NotNull(reason);
    }

    [Fact]
    public void TickSilenceAlsoBlocksEntryEvenWhenReferenceUpdates()
    {
        var clock = new TestClock(); var guard = New(clock); Qualify(guard, clock);
        clock.Advance(6); Reference(guard);
        Assert.Equal("Stale", guard.Snapshot().State); Assert.False(guard.Snapshot().CanUsePrices);
        Assert.Throws<InvalidOperationException>(() => IbkrBrokerService.ValidateForexEntryFeed("CASH", "BUY", guard.Snapshot()));
    }

    [Fact]
    public void RecoveryRequiresNewEmptyGenerationAndPreservesIncident()
    {
        var clock = new TestClock(); var old = New(clock); Qualify(old, clock);
        old.Accept(0.00001, 0.00002, out _);
        var guard = new ForexFeedConsistencyGuard("EURUSD", new(), clock, previous: old.Snapshot());
        Assert.False(guard.Accept(Bid, Ask, out _)); Assert.Null(guard.Snapshot().ReferenceBid);
        Qualify(guard, clock); Assert.True(guard.Snapshot().CanUsePrices);
        Assert.Equal(old.Snapshot().LastIncidentReason, guard.Snapshot().LastIncidentReason);
        Assert.Equal(old.Snapshot().LastIncidentUtc, guard.Snapshot().LastIncidentUtc);
    }

    [Fact]
    public void NormalAsynchronousPriceDifferencesAreToleratedWithoutRewriting()
    {
        var clock = new TestClock(); var guard = New(clock); Reference(guard);
        for (var i = 0; i < 4; i++) guard.Accept(Bid + 0.0001, Ask + 0.0001, out _);
        clock.Advance(2); Assert.True(guard.Accept(Bid + 0.0001, Ask + 0.0001, out _));
        Assert.Equal((Bid + 0.0001).ToString("R", System.Globalization.CultureInfo.InvariantCulture), guard.Snapshot().TickBid);
    }

    [Fact]
    public void IndependentInstrumentsDoNotShareConfirmation()
    {
        var clock = new TestClock(); var first = New(clock); Qualify(first, clock);
        var second = new ForexFeedConsistencyGuard("GBPUSD", new(), clock);
        Assert.False(second.Accept(Bid, Ask, out _)); Assert.True(first.Snapshot().CanUsePrices);
    }

    [Theory]
    [InlineData("STK", "BUY")]
    [InlineData("CASH", "SELL")]
    public void MissingReferenceDoesNotBlockStocksOrProtectiveExit(string type, string side) =>
        IbkrBrokerService.ValidateForexEntryFeed(type, side, null);

    [Fact]
    public void FxEntryRequiresCurrentConfirmation()
    {
        Assert.Throws<InvalidOperationException>(() => IbkrBrokerService.ValidateForexEntryFeed("CASH", "BUY", null));
        var clock = new TestClock(); var guard = New(clock); Qualify(guard, clock);
        IbkrBrokerService.ValidateForexEntryFeed("CASH", "BUY", guard.Snapshot());
        guard.Disconnect();
        Assert.Throws<InvalidOperationException>(() => IbkrBrokerService.ValidateForexEntryFeed("CASH", "BUY", guard.Snapshot()));
        guard.ReferenceType(1); Reference(guard); Assert.False(guard.Accept(Bid, Ask, out _));
    }

    [Fact]
    public async Task ActualSubscriptionNeverQueuesEitherSideOfMismatchedPair()
    {
        var clock = new TestClock(); var guard = New(clock);
        await using var sub = new IbkrBrokerService.TickSubscription("EURUSD", "EURUSD", 128, () => { }, "FX", false)
        { ConsistencyGuard = guard };
        Reference(guard);
        for (var i = 0; i < 4; i++) sub.PublishQuote(1_790_000_000, Bid, Ask, 1, 2);
        Assert.False(sub.Reader.TryRead(out _)); clock.Advance(2);
        sub.PublishQuote(1_790_000_000, Bid, Ask, 1, 2);
        sub.PublishQuote(1_790_000_001, 0.00001, 0.00002, 3, 4);
        Assert.True(sub.Reader.TryRead(out var bid)); Assert.True(sub.Reader.TryRead(out var ask));
        Assert.Equal((decimal)Bid, bid!.Price); Assert.Equal((decimal)Ask, ask!.Price);
        Assert.False(sub.Reader.TryRead(out _));
        Assert.Contains("mismatch", (await Assert.ThrowsAsync<IOException>(async () => await sub.Reader.Completion)).Message);
    }

    [Fact]
    public void FaultNotificationOccursOnceAndHealthyTransitionIsReported()
    {
        var events = new List<ForexFeedConsistencySnapshot>(); var clock = new TestClock();
        var guard = new ForexFeedConsistencyGuard("EURUSD", new(), clock, events.Add);
        Qualify(guard, clock); guard.Accept(0.00001, 0.00002, out _);
        for (var i = 0; i < 100; i++) guard.Accept(0.00001, 0.00002, out _);
        Assert.Single(events, x => x.State == "Mismatch"); Assert.Single(events, x => x.State == "Healthy");
        Assert.Equal(105, guard.Snapshot().WithheldPairs);
    }

    [Fact]
    public void ConfigurationRejectsUnsafeBounds()
    {
        Assert.Empty(new ForexFeedConsistencySettings().GetValidationErrors());
        Assert.NotEmpty(new ForexFeedConsistencySettings { MaximumDeviationBps = double.NaN }.GetValidationErrors());
        Assert.NotEmpty(new ForexFeedConsistencySettings { MaximumDeviationBps = 51 }.GetValidationErrors());
        Assert.NotEmpty(new ForexFeedConsistencySettings { ReferenceMaximumAgeSeconds = 16 }.GetValidationErrors());
        Assert.NotEmpty(new ForexFeedConsistencySettings { RequiredConsecutiveMatches = 1 }.GetValidationErrors());
        Assert.NotEmpty(new ForexFeedConsistencySettings { MinimumObservationSeconds = 0 }.GetValidationErrors());
        Assert.NotEmpty(new ForexFeedConsistencySettings { MinimumObservationSeconds = 10, StartupTimeoutSeconds = 10 }.GetValidationErrors());
    }

    [Fact]
    public async Task BrokerReferenceCallbacksAreRoutedByRequestIdAndErrorsCloseTheTickStream()
    {
        using var broker = new IbkrBrokerService(new IbkrOptions(), NullLogger<IbkrBrokerService>.Instance);
        var clock = new TestClock(); var guard = New(clock);
        await using var sub = new IbkrBrokerService.TickSubscription("EURUSD", "EURUSD", 128, () => { }, "FX", false)
        { ConsistencyGuard = guard };
        var references = (ConcurrentDictionary<int, IbkrBrokerService.TickSubscription>)typeof(IbkrBrokerService)
            .GetField("_fxReferenceSubscriptions", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(broker)!;
        references[42] = sub;
        broker.tickPrice(41, 1, Bid, new()); broker.tickPrice(41, 2, Ask, new()); broker.marketDataType(41, 1);
        Assert.Null(guard.Snapshot().ReferenceBid);
        broker.marketDataType(42, 1); broker.tickPrice(42, 1, Bid, new()); broker.tickPrice(42, 2, Ask, new());
        for (var i = 0; i < 4; i++) Assert.False(guard.Accept(Bid, Ask, out _));
        clock.Advance(2); Assert.True(guard.Accept(Bid, Ask, out _));
        clock.Advance(4); broker.tickSize(42, 0, 100); broker.tickSize(42, 3, 100);
        Assert.True(guard.Accept(Bid, Ask, out _));
        broker.error(42, 0, 10089, "test subscription unavailable", "");
        Assert.False(guard.Snapshot().CanUsePrices);
        Assert.Contains("10089", (await Assert.ThrowsAsync<IOException>(async () => await sub.Reader.Completion)).Message);
    }

    [Fact]
    public void InvalidAndCrossedReferenceCannotQualify()
    {
        var clock = new TestClock(); var invalid = New(clock);
        invalid.ReferencePrice(1, double.NaN); Reference(invalid);
        Assert.False(invalid.Accept(Bid, Ask, out _)); Assert.Equal("InvalidReference", invalid.Snapshot().State);
        var crossed = New(clock); crossed.ReferenceType(1);
        crossed.ReferencePrice(1, Ask); crossed.ReferencePrice(2, Bid);
        clock.Advance(15); Assert.False(crossed.Accept(Bid, Ask, out var reason)); Assert.NotNull(reason);
    }

    [Fact]
    public void StoppingSubscriptionInvalidatesConfirmationWithoutInventingAnIncident()
    {
        var clock = new TestClock(); var guard = New(clock); Qualify(guard, clock); guard.Stop();
        Assert.False(guard.Snapshot().CanUsePrices); Assert.Null(guard.Snapshot().LastIncidentUtc);
        Assert.Equal("Stopped", guard.Snapshot().State);
    }

    [Fact]
    public void QuietReferenceIsRenewedWithoutTickResetAndWithoutOverlappingRequests()
    {
        var clock = new TestClock(); var guard = New(clock);
        Assert.False(guard.BeginReferenceRefresh()); Qualify(guard, clock);
        Assert.False(guard.BeginReferenceRefresh()); clock.Advance(1);
        Assert.True(guard.BeginReferenceRefresh()); Assert.False(guard.BeginReferenceRefresh());
        Assert.True(guard.Snapshot().CanUsePrices); // Old prices keep only their existing, bounded lease.
        guard.ReferencePrice(1, Bid); Assert.False(guard.BeginReferenceRefresh());
        guard.ReferencePrice(2, Ask); Assert.False(guard.BeginReferenceRefresh());
        clock.Advance(2); Assert.True(guard.Accept(Bid, Ask, out _));
        Assert.Equal(2, guard.Snapshot().AcceptedPairs); Assert.Equal(1, guard.Snapshot().ReferenceRefreshes);
        clock.Advance(1); Assert.True(guard.BeginReferenceRefresh());
        clock.Advance(3); Assert.False(guard.Accept(Bid, Ask, out _)); // No reply does NOT extend freshness.
        Assert.False(guard.BeginReferenceRefresh());
    }

    [Fact]
    public async Task ReferenceTimerStopsWithSubscriptionAndFailureClosesChannel()
    {
        var calls = 0;
        var sub = new IbkrBrokerService.TickSubscription("EURUSD", "EURUSD", 128, () => { }, "FX", false);
        sub.StartReferenceRefresh(() => { Interlocked.Increment(ref calls); throw new IOException("test"); }, TimeSpan.FromMilliseconds(10));
        var error = await Assert.ThrowsAsync<IOException>(async () => await sub.Reader.Completion.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Contains("reference refresh failed", error.Message);
        await sub.DisposeAsync(); var stopped = Volatile.Read(ref calls);
        await Task.Delay(50); Assert.Equal(stopped, Volatile.Read(ref calls));
    }

    private static ForexFeedConsistencyGuard New(TestClock clock) => new("EURUSD", new(), clock);
    private static void Reference(ForexFeedConsistencyGuard guard)
    { guard.ReferenceType(1); guard.ReferencePrice(1, Bid); guard.ReferencePrice(2, Ask); }
    private static void Qualify(ForexFeedConsistencyGuard guard, TestClock clock)
    {
        Reference(guard);
        for (var i = 0; i < 4; i++) Assert.False(guard.Accept(Bid, Ask, out _));
        clock.Advance(2); Assert.True(guard.Accept(Bid, Ask, out _));
    }
    private sealed class TestClock : TimeProvider
    {
        private long _ticks;
        public TimeSpan WallOffset { get; set; }
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(_ticks).Add(WallOffset);
        public void Advance(double seconds) => _ticks += TimeSpan.FromSeconds(seconds).Ticks;
    }
}
