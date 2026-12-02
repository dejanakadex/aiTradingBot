namespace TradingBot.Application.DTOs;

public sealed record ForexFeedConsistencySnapshot(
    string InstrumentId, string State, bool CanUsePrices, string Reason,
    DateTime UpdatedUtc, string? TickBid, string? TickAsk, string? ReferenceBid, string? ReferenceAsk,
    int MarketDataType, int ConsecutiveMatches, long AcceptedPairs, long WithheldPairs,
    DateTime? LastIncidentUtc, string? LastIncidentReason, double MaximumDeviationBps,
    double? ReferenceBidAgeSeconds = null, double? ReferenceAskAgeSeconds = null, long ReferenceRefreshes = 0);
