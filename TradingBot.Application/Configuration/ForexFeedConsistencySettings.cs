namespace TradingBot.Application.Configuration;

/// <summary>Gross FX feed consistency, separate from execution spread/age limits. Always required for IBKR FX ticks.</summary>
public sealed class ForexFeedConsistencySettings
{
    public double MaximumDeviationBps { get; set; } = 5;
    public int ReferenceMaximumAgeSeconds { get; set; } = 5;
    public int RequiredConsecutiveMatches { get; set; } = 5;
    public int MinimumObservationSeconds { get; set; } = 2;
    public int StartupTimeoutSeconds { get; set; } = 15;

    public IReadOnlyList<string> GetValidationErrors()
    {
        var errors = new List<string>();
        if (!double.IsFinite(MaximumDeviationBps) || MaximumDeviationBps is < 0.1 or > 50)
            errors.Add("ForexFeedConsistency:MaximumDeviationBps must be between 0.1 and 50.");
        if (ReferenceMaximumAgeSeconds is < 1 or > 15)
            errors.Add("ForexFeedConsistency:ReferenceMaximumAgeSeconds must be between 1 and 15.");
        if (RequiredConsecutiveMatches is < 2 or > 100)
            errors.Add("ForexFeedConsistency:RequiredConsecutiveMatches must be between 2 and 100.");
        if (MinimumObservationSeconds is < 1 or > 10)
            errors.Add("ForexFeedConsistency:MinimumObservationSeconds must be between 1 and 10.");
        if (StartupTimeoutSeconds is < 5 or > 60 || StartupTimeoutSeconds <= MinimumObservationSeconds)
            errors.Add("ForexFeedConsistency:StartupTimeoutSeconds must exceed observation duration and be between 5 and 60.");
        return errors;
    }
}
