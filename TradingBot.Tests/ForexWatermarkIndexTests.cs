using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using TradingBot.Domain.Enums;
using TradingBot.Infrastructure.Services;
using TradingBot.Persistence;

namespace TradingBot.Tests;

public sealed class ForexWatermarkIndexTests
{
    [Fact]
    public async Task MigrationPreservesScopedWatermarksAndRemovesStartupSort()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        await using var db = new TradingBotDbContext(new DbContextOptionsBuilder<TradingBotDbContext>().UseSqlite(connection).Options);
        var migrator = db.GetService<IMigrator>();
        const string previous = "20261123150000_AddAutomaticPostTradeAnalysis";
        await migrator.MigrateAsync(previous);
        var replay = Guid.NewGuid();
        ResearchCandidateRecord Row(string source, Guid? run = null, string instrument = "eurusd", string strategy = "s",
            Timeframe timeframe = Timeframe.FiveSeconds, string pattern = "p", string feature = "f") => new()
        {
            RecordKey = Guid.NewGuid().ToString(), SourceEventId = source, InstrumentId = instrument,
            StrategyId = strategy, Timeframe = timeframe, PatternVersion = pattern, FeatureVersion = feature, ReplayRunId = run
        };
        db.AddRange(Row("02"), Row("01"), Row("02"), Row("03", replay), Row("90", instrument: "other"),
            Row("91", strategy: "other"), Row("92", timeframe: Timeframe.FifteenSeconds),
            Row("93", pattern: "old"), Row("94", feature: "old"));
        await db.SaveChangesAsync();
        IQueryable<string> Latest(Guid? run, string? feature = "f") => ForexSignalTriggerService.LatestSource(
            db, run, "EURUSD", "s", Timeframe.FiveSeconds, "p", feature).Take(1);
        async Task<string> Plan(Guid? run)
        {
            using var command = Latest(run).CreateDbCommand();
            command.CommandText = "EXPLAIN QUERY PLAN " + command.CommandText;
            using var reader = await command.ExecuteReaderAsync();
            var steps = new List<string>();
            while (await reader.ReadAsync()) steps.Add(reader.GetString(3));
            return string.Join(Environment.NewLine, steps);
        }
        Assert.Equal("02", await Latest(null).FirstAsync());
        Assert.Contains("TEMP B-TREE", await Plan(null));
        await migrator.MigrateAsync();
        foreach (var run in new Guid?[] { null, replay })
        {
            var plan = await Plan(run);
            Assert.Contains("USING COVERING INDEX IX_ResearchCandidate_FxWatermark", plan);
            Assert.DoesNotContain("TEMP B-TREE", plan);
            Assert.Equal(run.HasValue ? "03" : "02", await Latest(run).FirstAsync());
        }
        Assert.Null(await Latest(Guid.NewGuid()).FirstOrDefaultAsync());
        Assert.Null(await Latest(null, null).FirstOrDefaultAsync());
        await migrator.MigrateAsync(previous);
        Assert.Equal("03", await Latest(replay).FirstAsync());
        Assert.DoesNotContain("IX_ResearchCandidate_FxWatermark", await Plan(null));
    }
}
