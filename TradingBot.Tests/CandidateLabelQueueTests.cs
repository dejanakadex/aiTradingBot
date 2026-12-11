using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TradingBot.Application.Configuration;
using TradingBot.Application.DTOs;
using TradingBot.Application.Interfaces;
using TradingBot.Domain.Enums;
using TradingBot.Infrastructure.Services;
using TradingBot.Persistence;

namespace TradingBot.Tests;

public sealed class CandidateLabelQueueTests
{
    private static readonly DateTime Start = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task EmptyEligibleQueueDoesNotReadCandidateHistoryAndLaterWorkIsPickedUp()
    {
        await using var fixture = await Fixture.Create();
        await using (var db = fixture.Factory.CreateDbContext())
        {
            // FX candidates without generic labels accumulate independently of this worker.
            db.ResearchCandidateRecords.AddRange(Enumerable.Range(0, 200).Select(i =>
                Candidate($"fx-{i}", Start.AddSeconds(i), null)));
            await db.SaveChangesAsync();
        }
        fixture.Interceptor.ForbidCandidateRead = true;
        Assert.Equal(0, await fixture.Service.LabelMatureCandidatesAsync(Start.AddSeconds(100)));
        Assert.Equal(0, fixture.Dataset.Reads);
        Assert.Single(fixture.Interceptor.Selects);

        await using (var db = fixture.Factory.CreateDbContext())
        {
            db.ResearchCandidateRecords.AddRange(
                Candidate("future", Start, null, Label(5, Start.AddSeconds(71), fixture.Version)),
                Candidate("old-version", Start, null, Label(5, Start.AddSeconds(60), "old-version")),
                Candidate("complete", Start, null, Label(5, Start.AddSeconds(60), fixture.Version, CandidateLabelStatus.Complete)));
            await db.SaveChangesAsync();
        }
        Assert.Equal(0, await fixture.Service.LabelMatureCandidatesAsync(Start.AddSeconds(100)));
        Assert.Equal(0, fixture.Dataset.Reads);
        // The probe must use the existing bounded pending/time index, not candidate history.
        var command = fixture.Interceptor.Selects[^1];
        await using (var explain = fixture.Connection.CreateCommand())
        {
            explain.CommandText = "EXPLAIN QUERY PLAN " + command.Sql;
            foreach (var parameter in command.Parameters) explain.Parameters.AddWithValue(parameter.Key, parameter.Value ?? DBNull.Value);
            var plan = new List<string>();
            await using var reader = await explain.ExecuteReaderAsync();
            while (await reader.ReadAsync()) plan.Add(reader.GetString(3));
            Assert.Contains(plan, item => item.Contains("IX_CandidateLabelRecords_Status_WindowEndUtc", StringComparison.Ordinal));
            Assert.DoesNotContain(plan, item => item.Contains("ResearchCandidate", StringComparison.Ordinal));
        }

        // Maturity changes without restarting or invalidating a cache: exact live grace boundary.
        fixture.Interceptor.ForbidCandidateRead = false;
        Assert.Equal(1, await fixture.Service.LabelMatureCandidatesAsync(Start.AddSeconds(101)));
        Assert.Equal(1, fixture.Dataset.Reads);
        Assert.Equal(0, await fixture.Service.LabelMatureCandidatesAsync(Start.AddSeconds(101)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ProbePreservesScopeVersionMaturityCandidateLimitAndStableOrdering(bool replay)
    {
        await using var fixture = await Fixture.Create();
        Guid? run = replay ? Guid.NewGuid() : null;
        Guid? other = replay ? null : Guid.NewGuid();
        var asOf = Start.AddSeconds(100);
        var cutoff = asOf.AddSeconds(replay ? 0 : -30);
        await using (var db = fixture.Factory.CreateDbContext())
        {
            db.ResearchCandidateRecords.Add(Candidate("other-scope", Start, other,
                Label(5, cutoff, fixture.Version)));
            await db.SaveChangesAsync();
        }
        // A nonempty global probe is not permission to label another replay/live scope.
        Assert.Equal(0, await fixture.Service.LabelMatureCandidatesAsync(asOf, run));
        Assert.Equal(0, fixture.Dataset.Reads);

        var first = Candidate("first", Start.AddSeconds(10), run,
            Label(5, cutoff, fixture.Version), Label(15, cutoff, fixture.Version));
        var tied = Candidate("tied", Start.AddSeconds(10), run, Label(5, cutoff, fixture.Version));
        var later = Candidate("later", Start.AddSeconds(20), run, Label(5, cutoff, fixture.Version));
        await using (var db = fixture.Factory.CreateDbContext())
        {
            db.ResearchCandidateRecords.Add(first);
            await db.SaveChangesAsync();
            db.ResearchCandidateRecords.AddRange(tied, later,
                Candidate("too-early", Start.AddSeconds(1), run, Label(5, cutoff.AddTicks(1), fixture.Version)),
                Candidate("wrong-version", Start.AddSeconds(2), run, Label(5, cutoff, "other-version")),
                Candidate("already-done", Start.AddSeconds(3), run, Label(5, cutoff, fixture.Version, CandidateLabelStatus.Complete)));
            await db.SaveChangesAsync();
        }
        Assert.Equal(2, await fixture.Service.LabelMatureCandidatesAsync(asOf, run, maximumCandidates: 1));
        Assert.Equal(1, fixture.Dataset.Reads); // Two horizons consume one candidate slot.
        await using (var db = fixture.Factory.CreateDbContext())
        {
            Assert.Equal(2, await db.CandidateLabelRecords.CountAsync(x => x.ResearchCandidateId == first.Id && x.Status != CandidateLabelStatus.Pending));
            Assert.Equal(CandidateLabelStatus.Pending, (await db.CandidateLabelRecords.SingleAsync(x => x.ResearchCandidateId == tied.Id)).Status);
        }
        Assert.Equal(1, await fixture.Service.LabelMatureCandidatesAsync(asOf, run, maximumCandidates: 1));
        await using (var db = fixture.Factory.CreateDbContext())
        {
            Assert.NotEqual(CandidateLabelStatus.Pending, (await db.CandidateLabelRecords.SingleAsync(x => x.ResearchCandidateId == tied.Id)).Status);
            Assert.Equal(CandidateLabelStatus.Pending, (await db.CandidateLabelRecords.SingleAsync(x => x.ResearchCandidateId == later.Id)).Status);
            var unselected = await db.CandidateLabelRecords.Include(x => x.ResearchCandidate)
                .Where(x => x.ResearchCandidate.RecordKey == "other-scope" || x.ResearchCandidate.RecordKey == "too-early" || x.ResearchCandidate.RecordKey == "wrong-version").ToArrayAsync();
            Assert.Equal(3, unselected.Length);
            Assert.All(unselected, x => Assert.Equal(CandidateLabelStatus.Pending, x.Status));
        }
    }

    [Fact]
    public async Task EmptyQueueStillHonorsCancellationAndInvalidLimit()
    {
        await using var fixture = await Fixture.Create();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => fixture.Service.LabelMatureCandidatesAsync(Start, maximumCandidates: 0));
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => fixture.Service.LabelMatureCandidatesAsync(Start, cancellationToken: cancelled.Token));
        Assert.Equal(0, fixture.Dataset.Reads);
    }

    private static ResearchCandidateRecord Candidate(string key, DateTime time, Guid? run, params CandidateLabelRecord[] labels) => new()
    {
        RecordKey = key, CandidateKey = key, ReplayRunId = run, InstrumentId = "US-STK-SPY-SMART", Symbol = "SPY",
        EvaluatedAtUtc = time, ReferencePrice = 100m, Direction = TradeDirection.Long, Labels = labels.ToList()
    };
    private static CandidateLabelRecord Label(int horizon, DateTime end, string version, CandidateLabelStatus status = CandidateLabelStatus.Pending) => new()
    { HorizonSeconds = horizon, WindowStartUtc = end.AddSeconds(-horizon), WindowEndUtc = end, EntryPrice = 100m, LabelVersion = version, Status = status };

    private sealed class Fixture : IAsyncDisposable
    {
        public required SqliteConnection Connection { get; init; }
        public required Factory Factory { get; init; }
        public required CandidateResearchService Service { get; init; }
        public required Guard Interceptor { get; init; }
        public required Dataset Dataset { get; init; }
        public string Version => Service.LabelVersion;
        public static async Task<Fixture> Create()
        {
            var connection = new SqliteConnection("Data Source=:memory:");
            await connection.OpenAsync();
            var guard = new Guard();
            var factory = new Factory(new DbContextOptionsBuilder<TradingBotDbContext>().UseSqlite(connection).AddInterceptors(guard).Options);
            await using (var db = factory.CreateDbContext()) await db.Database.EnsureCreatedAsync();
            guard.Selects.Clear();
            var dataset = new Dataset();
            var service = new CandidateResearchService(dataset, factory, new Clock(), Options.Create(new CandidateLabelingSettings()), NullLogger<CandidateResearchService>.Instance);
            return new Fixture { Connection = connection, Factory = factory, Service = service, Interceptor = guard, Dataset = dataset };
        }
        public ValueTask DisposeAsync() => Connection.DisposeAsync();
    }
    private sealed class Factory(DbContextOptions<TradingBotDbContext> options) : IDbContextFactory<TradingBotDbContext>
    { public TradingBotDbContext CreateDbContext() => new(options); }
    private sealed class Clock : IClock { public DateTime UtcNow => Start.AddMinutes(10); }
    private sealed class Guard : DbCommandInterceptor
    {
        public bool ForbidCandidateRead;
        public List<(string Sql, Dictionary<string, object?> Parameters)> Selects { get; } = [];
        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.TrimStart().StartsWith("SELECT", StringComparison.Ordinal))
            {
                if (ForbidCandidateRead && command.CommandText.Contains("ResearchCandidateRecords", StringComparison.Ordinal))
                    throw new InvalidOperationException("Empty eligible queue must not traverse candidate history.");
                Selects.Add((command.CommandText, command.Parameters.Cast<DbParameter>().ToDictionary(p => p.ParameterName, p => p.Value)));
            }
            return ValueTask.FromResult(result);
        }
    }
    private sealed class Dataset : IMarketDatasetStore
    {
        public int Reads;
        public Task<IReadOnlyList<MarketDatasetRecord>> ReadAsync(DatasetQuery query, CancellationToken cancellationToken = default)
        { Reads++; return Task.FromResult<IReadOnlyList<MarketDatasetRecord>>([]); }
        public Task<DatasetWriteResult> WriteBatchAsync(IReadOnlyCollection<MarketDatasetRecord> records, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DatasetManifest> GetManifestAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<DatasetVerificationResult> VerifyAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
