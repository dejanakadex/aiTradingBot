using System.Globalization;
using TradingBot.Application.Configuration;
using TradingBot.Application.DTOs;

namespace TradingBot.Infrastructure.Services;

/// <summary>One subscription generation. A fault is terminal; a new generation must requalify from empty L1 state.</summary>
internal sealed class ForexFeedConsistencyGuard
{
    private readonly object _sync = new();
    private readonly ForexFeedConsistencySettings _settings;
    private readonly TimeProvider _clock;
    private readonly string _instrument;
    private readonly Action<ForexFeedConsistencySnapshot>? _changed;
    private readonly long _started;
    private long _bidAt, _askAt, _matchingSince, _tickAt;
    private double? _bid, _ask;
    private string? _tickBid, _tickAsk;
    private int _marketType, _matches;
    private long _accepted, _withheld;
    private string _state = "WaitingForReference", _reason = "Waiting for fresh real-time L1 bid and ask.";
    private bool _faulted, _healthy;
    private bool _referenceBidReceived, _referenceAskReceived;
    private long _referenceRefreshes;
    private DateTime _updated;
    private DateTime? _lastIncident;
    private string? _lastIncidentReason;

    public ForexFeedConsistencyGuard(string instrument, ForexFeedConsistencySettings settings,
        TimeProvider? clock = null, Action<ForexFeedConsistencySnapshot>? changed = null,
        ForexFeedConsistencySnapshot? previous = null)
    {
        var errors = settings.GetValidationErrors();
        if (errors.Count != 0) throw new ArgumentException(string.Join(" ", errors));
        _instrument = instrument; _settings = settings; _clock = clock ?? TimeProvider.System; _changed = changed;
        _started = _clock.GetTimestamp(); _updated = Utc;
        _lastIncident = previous?.LastIncidentUtc; _lastIncidentReason = previous?.LastIncidentReason;
    }
    private DateTime Utc => _clock.GetUtcNow().UtcDateTime;
    private double Age(long timestamp) => _clock.GetElapsedTime(timestamp).TotalSeconds;
    private static bool Valid(double price) => double.IsFinite(price) && price > 0 && price < (double)decimal.MaxValue;
    private static string Text(double price) => price.ToString("R", CultureInfo.InvariantCulture);

    public void ReferenceType(int type)
    {
        lock (_sync)
        {
            _marketType = type;
            if (type != 1) Fault("NonRealtimeReference", $"FX reference market-data type {type}; real-time type 1 required.");
        }
    }
    public void ReferencePrice(int field, double price)
    {
        lock (_sync)
        {
            if (_faulted || field is not (1 or 2)) return;
            if (!Valid(price)) { Fault("InvalidReference", $"FX L1 field {field} invalid price {Text(price)}."); return; }
            if (field == 1) { _bid = price; _bidAt = _clock.GetTimestamp(); _referenceBidReceived = true; }
            else { _ask = price; _askAt = _clock.GetTimestamp(); _referenceAskReceived = true; }
        }
    }
    public bool BeginReferenceRefresh()
    {
        lock (_sync)
        {
            // Streaming L1 sends changes, not a periodic heartbeat. Renew ONLY the reference
            // before its lease expires; keep the tick stream and its callback session intact.
            // Never overlap refreshes or reuse old request callbacks as fresh confirmation.
            if (_faulted || !_referenceBidReceived || !_referenceAskReceived
                || Math.Max(Age(_bidAt), Age(_askAt)) < _settings.ReferenceMaximumAgeSeconds / 2d) return false;
            _referenceBidReceived = _referenceAskReceived = false;
            _referenceRefreshes++;
            return true;
        }
    }
    public void ReferenceSize(int field)
    {
        lock (_sync)
        {
            // An L1 size update confirms the retained price on that side; never creates a missing price.
            if (_faulted) return;
            if (field == 0 && _bid.HasValue) _bidAt = _clock.GetTimestamp();
            if (field == 3 && _ask.HasValue) _askAt = _clock.GetTimestamp();
        }
    }
    public void Fail(string reason) { lock (_sync) Fault("ReferenceUnavailable", reason); }
    public void Disconnect() { lock (_sync) Fault("Disconnected", "FX consistency requires new reference data after disconnect."); }
    public void Stop()
    {
        lock (_sync)
        {
            if (_faulted) return;
            _healthy = false; _faulted = true;
            Change("Stopped", "FX reference subscription stopped; prices are not verified.");
        }
    }

    public bool Accept(double bid, double ask, out string? terminalReason)
    {
        lock (_sync)
        {
            _tickBid = Text(bid); _tickAsk = Text(ask); _tickAt = _clock.GetTimestamp();
            if (!_faulted)
            {
                if (!Valid(bid) || !Valid(ask) || bid > ask)
                    Fault("InvalidQuote", $"FX tick pair invalid: bid={Text(bid)}, ask={Text(ask)}.");
                else if (_marketType != 1 || !_bid.HasValue || !_ask.HasValue || _bid > _ask
                    || Age(_bidAt) > _settings.ReferenceMaximumAgeSeconds || Age(_askAt) > _settings.ReferenceMaximumAgeSeconds)
                {
                    _matches = 0;
                    if (_healthy || Age(_started) >= _settings.StartupTimeoutSeconds)
                        Fault("ReferenceUnavailable", FormattableString.Invariant($"FX L1 reference missing, crossed, stale or not confirmed real-time; tick prices withheld. Bid age={(_bid.HasValue ? Age(_bidAt) : -1):F3}s, ask age={(_ask.HasValue ? Age(_askAt) : -1):F3}s, type={_marketType}."));
                    else Change("WaitingForReference", "Waiting for fresh real-time L1 bid and ask; tick prices withheld.");
                }
                else if (Math.Abs(bid - _bid.Value) > _bid.Value * _settings.MaximumDeviationBps / 10000d
                    || Math.Abs(ask - _ask.Value) > _ask.Value * _settings.MaximumDeviationBps / 10000d)
                    Fault("Mismatch", FormattableString.Invariant($"FX feed mismatch: tick={bid:R}/{ask:R}, L1={_bid:R}/{_ask:R}, limit={_settings.MaximumDeviationBps} bps. Pair withheld; no price correction."));
                else
                {
                    if (_matches == 0) _matchingSince = _clock.GetTimestamp();
                    _matches = Math.Min(_matches + 1, _settings.RequiredConsecutiveMatches);
                    if (_matches >= _settings.RequiredConsecutiveMatches && Age(_matchingSince) >= _settings.MinimumObservationSeconds)
                    {
                        _healthy = true; _accepted++;
                        Change("Healthy", "Real-time L1 and tick bid/ask agree within the configured tolerance.");
                        terminalReason = null; return true;
                    }
                    Change("WarmingUp", "Confirming consecutive agreeing L1/tick observations; prices withheld.");
                }
            }
            _withheld++; terminalReason = _faulted ? _reason : null; return false;
        }
    }
    private void Fault(string state, string reason)
    {
        if (_faulted) return;
        _faulted = true; _healthy = false; _lastIncident = Utc; _lastIncidentReason = reason;
        Change(state, reason);
    }
    private void Change(string state, string reason)
    {
        var changed = _state != state; _state = state; _reason = reason; _updated = Utc;
        if (changed) _changed?.Invoke(SnapshotCore());
    }
    public ForexFeedConsistencySnapshot Snapshot() { lock (_sync) return SnapshotCore(); }
    private ForexFeedConsistencySnapshot SnapshotCore()
    {
        var fresh = _healthy && !_faulted && Age(_bidAt) <= _settings.ReferenceMaximumAgeSeconds
            && Age(_askAt) <= _settings.ReferenceMaximumAgeSeconds && Age(_tickAt) <= _settings.ReferenceMaximumAgeSeconds;
        return new(_instrument, _healthy && !fresh ? "Stale" : _state, fresh,
            _healthy && !fresh ? "Latest cross-feed observation is stale; prices are not verified." : _reason,
            _updated, _tickBid, _tickAsk, _bid.HasValue ? Text(_bid.Value) : null, _ask.HasValue ? Text(_ask.Value) : null,
            _marketType, _matches, _accepted, _withheld, _lastIncident, _lastIncidentReason, _settings.MaximumDeviationBps,
            _bid.HasValue ? Age(_bidAt) : null, _ask.HasValue ? Age(_askAt) : null, _referenceRefreshes);
    }
}
