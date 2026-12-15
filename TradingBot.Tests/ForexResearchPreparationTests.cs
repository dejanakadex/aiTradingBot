using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using TradingBot.Application.Configuration;
using TradingBot.Infrastructure.Options;
using TradingBot.ShadowProbe;

namespace TradingBot.Tests;

public sealed class ForexResearchPreparationTests
{
    private static string Source(ForexResearchFixture f) => JsonSerializer.Serialize(new
    {
        TradingSettings = f.Trading, ForexPatterns = f.Patterns, ForexSignals = f.Signals, ShortAggregates = f.Aggregates
    });
    private static string Rules(ForexResearchFixture f) => JsonSerializer.Serialize(new
    { Passed = true, CanSendOrders = false, InstrumentId = "EURUSD", Snapshot = f.Profile.HistoricalRules[0] });

    [Fact]
    public void DraftPreservesStockAndThresholdsWithoutRulesOrApprovals()
    {
        using var f = new ForexResearchFixture();
        f.Trading.Instruments = [.. f.Trading.Instruments, new() { InstrumentId = "SPY", Symbol = "SPY", Enabled = false, TradingEnabled = false }];
        var source = Source(f);
        var result = ForexResearchPreparation.Prepare(source, null, 100);
        var json = JsonNode.Parse(result.Config)!;
        Assert.Equal(2, json["TradingSettings"]!["Instruments"]!.AsArray().Count);
        Assert.Empty(json["ForexResearch"]!["Profiles"]![0]!["HistoricalRules"]!.AsArray());
        Assert.Null(json["ForexSignals"]!["Profiles"]![0]!["ApprovedSignalVersion"]);
        Assert.Equal(100, json["ForexResearch"]!["Profiles"]![0]!["StartingEquityUsd"]!.GetValue<decimal>());
        Assert.False(json["TradingSettings"]!["Enabled"]!.GetValue<bool>());
        Assert.False(json["MarketDataCollection"]!["Enabled"]!.GetValue<bool>());
        Assert.Empty(json["ForexExecution"]!["Profiles"]!.AsArray());
        Assert.Equal(100, json["ResearchEvaluation"]!["MinimumTrainingSamples"]!.GetValue<int>());
        Assert.Equal(source, Source(f));
    }

    [Theory]
    [InlineData("live")]
    [InlineData("failedEvidence")]
    [InlineData("wrongContract")]
    [InlineData("futureObservation")]
    public void UnsafeSourceOrEvidenceIsRejected(string fault)
    {
        using var f = new ForexResearchFixture();
        var source = JsonNode.Parse(Source(f))!; var evidence = JsonNode.Parse(Rules(f))!;
        if (fault == "live") source["TradingSettings"]!["LiveTradingExplicitlyEnabled"] = true;
        if (fault == "failedEvidence") evidence["Passed"] = false;
        if (fault == "wrongContract") evidence["Snapshot"]!["Contract"]!["Metadata"]!["Contract"]!["Currency"] = "GBP";
        if (fault == "futureObservation") evidence["Snapshot"]!["ObservedUtc"] = DateTime.UtcNow.AddDays(1);
        Assert.Throws<ArgumentException>(() => ForexResearchPreparation.Prepare(source.ToJsonString(), evidence.ToJsonString(), 100));
    }

    [Theory]
    [InlineData(100)]
    [InlineData(500)]
    [InlineData(50000)]
    public async Task PreparedConfigurationRunsExistingOfflineContractAndReplayWithoutOrders(int capital)
    {
        using var f = new ForexResearchFixture();
        await using (var db = f.CreateDbContext()) { await db.Database.EnsureDeletedAsync(); await db.Database.MigrateAsync(); }
        var original = Rules(f);
        var prepared = ForexResearchPreparation.Prepare(Source(f), original, capital);
        await File.WriteAllTextAsync(f.ConfigPath, prepared.Config);
        var cfg = new ConfigurationBuilder().AddJsonFile(f.ConfigPath).Build();
        var p = cfg.GetSection("ForexResearch").Get<ForexResearchSettings>()!.Profiles.Single();
        Assert.Equal(f.Profile.HistoricalRules[0].ObservedUtc, p.HistoricalRules[0].ObservedUtc.ToUniversalTime());
        Assert.Equal(original, Rules(f));
        await f.Dataset.WriteBatchAsync(ForexResearchFixture.Records());
        string[] common = ["--db", f.DatabasePath, "--config", f.ConfigPath, "--instrument-id", "EURUSD", "--strategy-id", "patterns"];
        Assert.Equal(0, await ModelOpsProgram.RunAsync(["fx-contract", .. common]));
        Assert.Equal(0, await ModelOpsProgram.RunAsync(["fx-replay", .. common, "--dataset", f.DatasetPath,
            "--from", ForexResearchFixture.Start.ToString("O"), "--to", ForexResearchFixture.Start.AddSeconds(192).ToString("O")]));
        await using var verify = f.CreateDbContext();
        Assert.NotEmpty(await verify.CandidateLabelRecords.ToArrayAsync());
        Assert.Equal(0, await verify.OrderRecords.CountAsync());
        Assert.Equal(0, await verify.NumericalModelRecords.CountAsync());
        if (capital <= 500)
            Assert.Contains(await verify.CandidateLabelRecords.Select(x => x.ReasonsJson).ToArrayAsync(), x => x.Contains("RiskRejected"));
    }

    [Fact]
    public void ScenarioScalesOnlyStandardCapitalAndPreservesHistoricalObservations()
    {
        using var f = new ForexResearchFixture();
        var source = JsonNode.Parse(ForexResearchPreparation.Prepare(Source(f), Rules(f), 100).Config)!;
        var rules = source["ForexResearch"]!["Profiles"]![0]!["HistoricalRules"]!.AsArray();
        var second = rules[0]!.DeepClone();
        second["ObservedUtc"] = ForexResearchFixture.Start.AddHours(1);
        rules.Add(second);
        var scaled = JsonNode.Parse(ForexResearchPreparation.WithEquity(JsonSerializer.SerializeToUtf8Bytes(source), 500))!;
        Assert.True(JsonNode.DeepEquals(rules, scaled["ForexResearch"]!["Profiles"]![0]!["HistoricalRules"]));
        Assert.Equal(500, scaled["ForexResearch"]!["Profiles"]![0]!["StartingEquityUsd"]!.GetValue<decimal>());
        Assert.Equal(500, scaled["ForexRisk"]!["Profiles"]![0]!["MaximumCurrencyExposureUsd"]!.GetValue<decimal>());
        Assert.Equal(5, scaled["RiskSettings"]!["MaximumRiskPerTrade"]!.GetValue<decimal>());
        Assert.Equal(15, scaled["RiskSettings"]!["MaximumDailyLoss"]!.GetValue<decimal>());
        source["RiskSettings"]!["MaximumLeverage"] = 2;
        Assert.Throws<ArgumentException>(() => ForexResearchPreparation.WithEquity(JsonSerializer.SerializeToUtf8Bytes(source), 500));
    }

    [Fact]
    public async Task TrainingFeasibilityIsIsolatedAndRejectsFuturePartitionsAndMixedManifests()
    {
        using var f = new ForexResearchFixture();
        var start = ForexResearchFixture.Start;
        var end = start.AddSeconds(192);
        var plan = new TradingBot.Infrastructure.Services.ForexDatasetPlan("EURUSD", "patterns",
            start.AddDays(-1), start, start.AddDays(2), start.AddDays(3), start.AddDays(4), 120);
        var output = f.ConfigPath + ".scenario";
        await File.WriteAllTextAsync(f.ConfigPath, ForexResearchPreparation.Prepare(Source(f), Rules(f), 100).Config);
        await File.WriteAllTextAsync(f.ConfigPath + ".plan", JsonSerializer.Serialize(plan));
        await File.WriteAllTextAsync(f.ConfigPath + ".coverage", JsonSerializer.Serialize(
            new TradingBot.Application.DTOs.ForexReplayCoverageEvidence("EURUSD", start, end, "fixture", [])));
        await f.Dataset.WriteBatchAsync(ForexResearchFixture.Records());
        string[] Args(DateTime to) => ["fx-feasibility", "--config", f.ConfigPath, "--plan", f.ConfigPath + ".plan",
            "--from", start.ToString("O"), "--to", to.ToString("O"), "--coverage", f.ConfigPath + ".coverage",
            "--dataset", f.DatasetPath, "--output-dir", output, "--equity-usd", "500"];
        Assert.Equal(1, await ModelOpsProgram.RunAsync(Args(plan.HoldoutFromUtc)));
        Assert.Equal(1, await ModelOpsProgram.RunAsync([.. Args(end), "--db", f.DatabasePath]));
        Assert.False(Directory.Exists(output));
        Assert.Equal(0, await ModelOpsProgram.RunAsync(Args(end)));
        var report = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(output, "report.json")))!;
        Assert.True(report["totalLabels"]!.GetValue<int>() > 0);
        Assert.Equal(0, report["eligibleTrainingLabels"]!.GetValue<int>());
        Assert.Equal(0, report["filledTradeCount"]!.GetValue<int>());
        Assert.False(report["canSendOrders"]!.GetValue<bool>());
        Assert.Equal(1, await ModelOpsProgram.RunAsync(Args(end)));
        await using var verify = f.CreateDbContext();
        Assert.False(await verify.ReplayRunRecords.AnyAsync());
        Assert.False(await verify.OrderRecords.AnyAsync());
        var continuation = ForexResearchFixture.Records();
        foreach (var row in continuation)
        {
            row.EventTimeUtc = row.EventTimeUtc.AddSeconds(190);
            row.ReceivedTimeUtc = row.ReceivedTimeUtc.AddSeconds(190);
            row.EventId = row.EventId.Replace("fx10:", "fx10:continuation-");
        }
        await f.Dataset.WriteBatchAsync(continuation);
        end = start.AddSeconds(380);
        await File.WriteAllTextAsync(f.ConfigPath + ".coverage", JsonSerializer.Serialize(
            new TradingBot.Application.DTOs.ForexReplayCoverageEvidence("EURUSD", start, end, "fixture", [])));
        output += ".control";
        var control = Args(end);
        control[^1] = "50000";
        Assert.Equal(0, await ModelOpsProgram.RunAsync(control));
        var controlReport = JsonNode.Parse(await File.ReadAllTextAsync(Path.Combine(output, "report.json")))!;
        Assert.True(controlReport["closedTradeCount"]!.GetValue<int>() > 0);
        Assert.True(controlReport["eligibleAcceptedLabels"]!.GetValue<int>() > 0);
        var future = ForexResearchFixture.Records();
        foreach (var row in future)
        {
            row.EventTimeUtc = row.EventTimeUtc.AddDays(2);
            row.ReceivedTimeUtc = row.ReceivedTimeUtc.AddDays(2);
        }
        await f.Dataset.WriteBatchAsync(future);
        output += ".mixed";
        Assert.Equal(1, await ModelOpsProgram.RunAsync(Args(end)));
        Assert.False(Directory.Exists(output));
    }

    [Fact]
    public async Task PrepareCliRefusesOverwriteAndCreatesNoDatabase()
    {
        using var f = new ForexResearchFixture();
        var sourcePath = f.ConfigPath + ".source.json";
        await File.WriteAllTextAsync(sourcePath, Source(f));
        string[] args = ["fx-prepare", "--config", sourcePath, "--equity-usd", "100", "--output", f.ConfigPath];
        Assert.Equal(0, await ModelOpsProgram.RunAsync(args));
        var first = await File.ReadAllBytesAsync(f.ConfigPath);
        Assert.Equal(1, await ModelOpsProgram.RunAsync(args));
        Assert.Equal(first, await File.ReadAllBytesAsync(f.ConfigPath));
        Assert.False(File.Exists(Path.Combine(Path.GetDirectoryName(f.ConfigPath)!, "research.db")));
    }

    [Theory]
    [InlineData("stale")]
    [InlineData("future")]
    [InlineData("execution")]
    public void RulesProbeRejectsInvalidReviewBeforeConnecting(string fault)
    {
        using var f = new ForexResearchFixture();
        var now = DateTime.UtcNow;
        if (fault == "execution") f.Trading.ForexPaperExecutionEnabled = true;
        var at = fault == "stale" ? now.AddHours(-25) : fault == "future" ? now.AddMinutes(1) : now;
        var json = JsonSerializer.Serialize(new { TradingSettings = f.Trading, ForexExecution = new ForexExecutionSettings
        { Profiles = [new() { InstrumentId = "EURUSD", MinimumBaseUnits = 20000, MaximumBaseUnits = 6000000, ReviewedAtUtc = at, EvidenceSource = "synthetic test" }] } });
        Assert.Throws<ArgumentException>(() => ForexRulesProbeRunner.ReadConfiguration(json, now));
    }
}
