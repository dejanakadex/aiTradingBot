using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TradingBot.Application.Configuration;
using TradingBot.Application.DTOs;
using TradingBot.Application.Interfaces;
using TradingBot.Domain.Enums;
using TradingBot.Infrastructure.Options;
using TradingBot.Infrastructure.Services;
using TradingBot.Persistence;

internal static partial class ModelOpsProgram
{
    private sealed record Scenario(string DirectoryPath, byte[] Config, string OriginalHash, ForexDatasetPlan Plan,
        string PlanHash, DateTime From, DateTime To, ForexReplayCoverageEvidence Coverage)
    {
        public string Database => Path.Combine(DirectoryPath, "research.db");
    }

    private static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    private static async Task<Scenario> TrainingScenarioAsync(Dictionary<string, string> options)
    {
        if (options.Keys.Any(key => key is not ("config" or "plan" or "from" or "to" or "dataset" or "coverage"
            or "output-dir" or "equity-usd"))) throw new ArgumentException("Unexpected fx-feasibility option.");
        var folder = Required(options, "output-dir");
        var dataset = Required(options, "dataset");
        if (!Path.IsPathFullyQualified(folder) || !Path.IsPathFullyQualified(dataset) || !Directory.Exists(dataset)
            || Path.Exists(folder) || Path.GetFullPath(folder).StartsWith(
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataset)) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Use a new absolute output directory outside the frozen dataset.");
        var raw = await File.ReadAllBytesAsync(Required(options, "plan"));
        var plan = JsonSerializer.Deserialize<ForexDatasetPlan>(raw, new JsonSerializerOptions(JsonOptions)
            { UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow })
            ?? throw new ArgumentException("Missing reservation.");
        var from = ParseUtc(Required(options, "from"));
        var to = ParseUtc(Required(options, "to"));
        if (from < plan.TrainingFromUtc || to > plan.ValidationFromUtc || from >= to)
            throw new ArgumentException("Feasibility accepts training data only.");
        var coverage = ForexReplayCoveragePolicy.FreezeEvidence(await ReadForexCoverageAsync(options),
            plan.InstrumentId, from, to) ?? throw new ArgumentException("Explicit frozen --coverage required.");
        if (coverage.FromUtc != from || coverage.ToUtc != to)
            throw new ArgumentException("Coverage must describe exactly this training window.");
        var original = await File.ReadAllBytesAsync(Required(options, "config"));
        var config = ForexResearchPreparation.WithEquity(original,
            decimal.Parse(Required(options, "equity-usd"), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture));
        return new(folder, config, Digest(original), plan, Digest(raw), from, to, coverage);
    }

    private static async Task<int> RunTrainingScenarioAsync(Scenario s, IServiceProvider services,
        IDbContextFactory<TradingBotDbContext> factory, ResearchEvaluationSettings evaluation)
    {
        var trading = services.GetRequiredService<IOptions<TradingSettings>>().Value;
        if (trading.Enabled || trading.LiveTradingExplicitlyEnabled || trading.ForexPaperExecutionEnabled
            || trading.OperatingMode != TradingOperatingMode.AnalysisOnly || trading.GetConfiguredInstruments().Any(i => i.TradingEnabled)
            || services.GetRequiredService<IOptions<ForexResearchSettings>>().Value.AutomaticPaperSignalsEnabled)
            throw new ArgumentException("Expected disabled AnalysisOnly research configuration.");
        var contract = services.GetRequiredService<ForexResearchContract>().Get(s.Plan.InstrumentId, s.Plan.StrategyId);
        s.Plan.Validate(evaluation, contract.Profile);
        var store = services.GetRequiredService<IMarketDatasetStore>();
        var manifest = await store.GetManifestAsync();
        if (manifest.Files.Any(f => f.MaximumEventTimeUtc >= s.Plan.ValidationFromUtc))
            throw new InvalidDataException("Training snapshot contains validation or holdout events.");

        Directory.CreateDirectory(s.DirectoryPath);
        using (File.Open(s.Database, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { }
        await using var db = await factory.CreateDbContextAsync();
        await db.Database.MigrateAsync();
        // The index accepts receipts at the cutoff and replay drains deadlines through it.
        // Keep both strictly before the next partition, conservatively omitting the last event tick.
        var cutoff = s.To.AddTicks(-1);
        var replay = await services.GetRequiredService<IDeterministicReplayService>().RunForexResearchAsync(
            new(s.Plan.InstrumentId, s.From, cutoff, StrategyId: s.Plan.StrategyId)
            { ForexCoverage = s.Coverage });

        var labels = db.CandidateLabelRecords.AsNoTracking().Where(l => l.ResearchCandidate.ReplayRunId == replay.ReplayRunId)
            .Select(l => new { l.Status, l.WindowStartUtc, l.WindowEndUtc, l.ReasonsJson, l.ResearchCandidate.Outcome });
        int total = 0, complete = 0, eligible = 0, accepted = 0;
        await foreach (var label in labels.AsAsyncEnumerable())
        {
            total++;
            if (label.Status != CandidateLabelStatus.Complete) continue;
            complete++;
            // SQLite does not round-trip DateTime.Kind. Both columns are persisted in UTC.
            var decision = DateTime.SpecifyKind(label.WindowStartUtc, DateTimeKind.Utc);
            var end = DateTime.SpecifyKind(label.WindowEndUtc, DateTimeKind.Utc);
            // v3 persists the upper observation horizon separately from the executable exit.
            var reasons = JsonSerializer.Deserialize<string[]>(label.ReasonsJson);
            var trade = reasons is { Length: 3 } && !string.IsNullOrEmpty(reasons[2])
                ? JsonSerializer.Deserialize<ForexSimulationResult>(reasons[2], JsonOptions)?.Trade : null;
            if (trade?.Status != "Closed" || trade.SignalTimeUtc != decision || trade.ExitTimeUtc is not DateTime exit
                || exit.Kind != DateTimeKind.Utc || exit < decision || exit > end)
                throw new InvalidDataException("A completed FX label lacks a consistent exit.");
            if (end <= cutoff && s.Plan.ContainsLabel("training", decision, exit)
                && s.Plan.ContainsLabel("training", decision, end))
            {
                eligible++;
                if (label.Outcome == ResearchCandidateOutcome.Accepted) accepted++;
            }
        }
        var risk = services.GetRequiredService<IOptions<RiskSettings>>().Value;
        var report = new
        {
            version = "fx-training-feasibility-v1", canSendOrders = false, n5Complete = false, modelApproved = false,
            scope = "Technical simulation on training data. Trade counts include warmup boundary signals. Eligible labels are counted separately.",
            s.Plan.InstrumentId, s.Plan.StrategyId, fromUtc = s.From, toExclusiveUtc = s.To, replayCutoffUtc = cutoff,
            planSha256 = s.PlanHash, sourceConfigSha256 = s.OriginalHash, scenarioConfigSha256 = Digest(s.Config),
            contract.Profile.StartingEquityUsd, risk.MaximumPositionValue, risk.MaximumRiskPerTrade, risk.MaximumDailyLoss,
            risk.MaximumLeverage, contract.Profile.IntervalSeconds, contract.Profile.HoldingSeconds,
            contract.Profile.LatencyMilliseconds, contract.Profile.FillAssumptionSource, contract.Costs,
            contract.Feature, contract.Pattern, contract.Label, observations = contract.Profile.HistoricalRules.Length,
            replay.ReplayRunId, replay.InputSha256, replay.RequestSha256, replay.OutputSha256, replay.ForexDataset,
            tradesSha256 = Digest(JsonSerializer.SerializeToUtf8Bytes(replay.Trades, JsonOptions)),
            replay.SignalCount, replay.FilledTradeCount, replay.ClosedTradeCount,
            unresolvedFills = replay.FilledTradeCount - replay.ClosedTradeCount,
            closedNetUsd = replay.ClosedTradeCount == 0 ? (decimal?)null : replay.RealizedNetPnl,
            outcomes = replay.Trades.GroupBy(t => new { t.Status, t.ExitReason })
                .Select(g => new { g.Key.Status, g.Key.ExitReason, count = g.Count() }).ToArray(),
            totalLabels = total, completeLabels = complete, eligibleTrainingLabels = eligible, eligibleAcceptedLabels = accepted,
            evaluation.MinimumTrainingSamples, minimumCountMet = eligible >= evaluation.MinimumTrainingSamples
        };
        await using var output = File.Open(Path.Combine(s.DirectoryPath, "report.json"), FileMode.CreateNew, FileAccess.Write);
        await JsonSerializer.SerializeAsync(output, report, JsonOptions);
        Print(report);
        return 0;
    }
}
