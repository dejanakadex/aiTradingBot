using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TradingBot.Application.Configuration;
using TradingBot.Application.DTOs;
using TradingBot.Application.Interfaces;
using TradingBot.Infrastructure.Background;
using TradingBot.Infrastructure.Services;

namespace TradingBot.Tests;

public sealed class ParquetManifestJournalTests : IDisposable, IClock
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "manifest-journal-" + Guid.NewGuid().ToString("N"));
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    public DateTime UtcNow => new(2026, 1, 5, 12, 0, 0, DateTimeKind.Utc);
    private string Head => Path.Combine(root, "_manifest.json");
    private ParquetMarketDatasetStore Store(bool journal = true, int interval = 3, string? path = null) => new(
        Options.Create(new DatasetStorageSettings { RootPath = path ?? root, UseManifestJournal = journal,
            ManifestJournalCheckpointBatches = interval }), this, NullLogger<ParquetMarketDatasetStore>.Instance);
    private MarketDatasetRecord[] Records(int n) => [new() { EventId = $"fx-{n}", InstrumentId = "EURUSD", Symbol = "EURUSD",
        DataType = "bid", EventTimeUtc = UtcNow.AddSeconds(n), ReceivedTimeUtc = UtcNow.AddSeconds(n).AddMilliseconds(25),
        Source = "Synthetic", Price = 1.1m, Size = 0, CanPersist = true, IsFinal = true, QualityStatus = "Healthy" },
        new() { EventId = $"stock-{n}", InstrumentId = "SPY", Symbol = "SPY", DataType = "trade",
            EventTimeUtc = UtcNow.AddSeconds(n), ReceivedTimeUtc = UtcNow.AddSeconds(n).AddMilliseconds(30),
            Source = "Synthetic", Price = 600m, Size = 10, CanPersist = true, IsFinal = true, QualityStatus = "Healthy" }];

    [Fact]
    public async Task LegacyConversionCheckpointsAndDefaultReadersPreserveStockFxRecordsAndHashes()
    {
        var legacy = Store(false);
        await legacy.WriteBatchAsync(Records(0));
        var original = (await legacy.GetManifestAsync()).Files;
        var originalBytes = original.ToDictionary(x => x.RelativePath, x => File.ReadAllBytes(Path.Combine(root, x.RelativePath)));
        Assert.False(ParquetMarketDatasetStore.IsJournalRoot(await File.ReadAllBytesAsync(Head)));
        var writer = Store();
        for (var n = 1; n <= 8; n++) await writer.WriteBatchAsync(Records(n));
        Assert.True(ParquetMarketDatasetStore.IsJournalRoot(await File.ReadAllBytesAsync(Head)));
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DatasetManifest>(File.ReadAllBytes(Head), Json));
        Assert.True(new FileInfo(Head).Length < 1500);
        var read = Store(false); // Existing journal always auto-detected, even if opt-in was removed.
        Assert.Equal(18, (await read.GetManifestAsync()).Files.Count);
        Assert.True((await read.VerifyAsync()).IsValid);
        Assert.Null(await read.GetBoundForexCoverageAsync());
        var records = await read.ReadAsync(new());
        var stream = new List<MarketDatasetRecord>();
        await foreach (var batch in read.ReadBatchesAsync(new(), 3)) stream.AddRange(batch);
        Assert.Equal(JsonSerializer.Serialize(records.OrderBy(x => x.EventId)), JsonSerializer.Serialize(stream.OrderBy(x => x.EventId)));
        Assert.All(original, entry => Assert.Equal(originalBytes[entry.RelativePath], File.ReadAllBytes(Path.Combine(root, entry.RelativePath))));
        var before = File.ReadAllBytes(Head);
        Assert.Equal(2, (await read.WriteBatchAsync(Records(0))).FilesSkipped);
        Assert.Equal(before, File.ReadAllBytes(Head));
        // Public objects cannot mutate the writer's private index/cache.
        (await writer.GetManifestAsync()).Files.Clear();
        await writer.WriteBatchAsync(Records(9));
        Assert.Equal(20, (await writer.VerifyAsync()).RowCount);
    }

    [Theory]
    [InlineData("ParquetPublished", false)]
    [InlineData("ParquetPublished", true)]
    [InlineData("JournalDeltaPublished", false)]
    [InlineData("JournalDeltaPublished", true)]
    [InlineData("JournalCheckpointPublished", false)]
    [InlineData("JournalCheckpointPublished", true)]
    [InlineData("ManifestPublished", false)]
    [InlineData("ManifestPublished", true)]
    public async Task PublicationFailureRetryExposesWholeBatchExactlyOnce(string boundary, bool restart)
    {
        var writer = Store(interval: boundary == "JournalCheckpointPublished" ? 1 : 3);
        await writer.WriteBatchAsync(Records(0));
        var before = await File.ReadAllBytesAsync(Head);
        writer.PublicationHook = phase => { if (phase == boundary) throw new IOException("Injected interruption"); };
        await Assert.ThrowsAsync<IOException>(() => writer.WriteBatchAsync(Records(1)));
        var expectedCount = boundary == "ManifestPublished" ? 4 : 2;
        Assert.Equal(expectedCount, (await Store(false).VerifyAsync()).RowCount);
        if (boundary != "ManifestPublished") Assert.Equal(before, File.ReadAllBytes(Head));
        writer.PublicationHook = null;
        if (restart) writer = Store(false);
        await writer.WriteBatchAsync(Records(1));
        await writer.WriteBatchAsync(Records(1));
        Assert.Equal(4, (await writer.VerifyAsync()).RowCount);
        Assert.Equal(4, (await writer.ReadAsync(new())).Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task FirstBatchOrphanRecoversWithoutOriginalWriter(bool journal)
    {
        var writer = Store(journal);
        writer.PublicationHook = phase => { if (phase == "ParquetPublished") throw new IOException("Interrupted"); };
        await Assert.ThrowsAsync<IOException>(() => writer.WriteBatchAsync(Records(0)));
        Assert.False(File.Exists(Head));
        writer = Store(journal);
        await writer.WriteBatchAsync(Records(0));
        Assert.Equal(2, (await writer.VerifyAsync()).RowCount);
    }

    [Fact]
    public async Task CancellationBeforeHeadLeavesPreviousGenerationAndRetryRecovers()
    {
        var writer = Store(); await writer.WriteBatchAsync(Records(0));
        var before = File.ReadAllBytes(Head);
        using var cts = new CancellationTokenSource();
        writer.PublicationHook = phase => { if (phase == "JournalDeltaPublished") cts.Cancel(); };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => writer.WriteBatchAsync(Records(1), cts.Token));
        Assert.Equal(before, File.ReadAllBytes(Head));
        writer.PublicationHook = null;
        await writer.WriteBatchAsync(Records(1));
        Assert.Equal(4, (await writer.VerifyAsync()).RowCount);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(7)]
    public async Task IndependentWritersDoNotLoseUpdatesAndCapturePinsOneWholeGeneration(int checkpointInterval)
    {
        await Store().WriteBatchAsync(Records(0));
        var appends = Enumerable.Range(1, 12).Select(n => Store(interval: checkpointInterval).WriteBatchAsync(Records(n))).ToArray();
        var captures = new List<byte[]>();
        while (appends.Any(x => !x.IsCompleted))
        {
            captures.Add(await ParquetMarketDatasetStore.CaptureManifestAsync(root));
            await Task.Delay(1);
        }
        await Task.WhenAll(appends);
        foreach (var capture in captures)
        {
            var manifest = JsonSerializer.Deserialize<DatasetManifest>(capture, Json)!;
            Assert.Equal(0, manifest.Files.Count % 2);
            Assert.Equal(manifest.Files.Count, manifest.Files.Select(x => x.RelativePath).Distinct().Count());
            Assert.All(manifest.Files, x => Assert.Equal(x.ContentSha256, Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(root, x.RelativePath))))));
        }
        Assert.Equal(26, (await Store().VerifyAsync()).RowCount);
    }

    [Theory]
    [InlineData("head")]
    [InlineData("checkpoint")]
    [InlineData("delta")]
    [InlineData("missing")]
    [InlineData("escape")]
    [InlineData("depth")]
    public async Task InvalidMetadataFailsVerificationAndCapture(string fault)
    {
        var writer = Store(interval: 20);
        await writer.WriteBatchAsync(Records(0)); await writer.WriteBatchAsync(Records(1));
        var node = JsonNode.Parse(File.ReadAllText(Head))!;
        var state = node["state"]!;
        if (fault == "head") node["sha256"] = new string('0', 64);
        if (fault is "checkpoint" or "delta" or "missing")
        {
            var path = Path.Combine(root, state[fault == "checkpoint" ? "checkpoint" : "tail"]!["path"]!.GetValue<string>());
            if (fault == "missing") File.Delete(path); else File.AppendAllText(path, " ");
        }
        if (fault is "escape" or "depth")
        {
            if (fault == "escape") state["tail"]!["path"] = "../outside.json";
            else state["depth"] = 2;
            node["sha256"] = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(state, Json)));
        }
        File.WriteAllText(Head, node.ToJsonString(Json));
        Assert.False((await writer.VerifyAsync()).IsValid); // Warm writer must not hide corrupt public reads.
        await Assert.ThrowsAnyAsync<Exception>(() => ParquetMarketDatasetStore.CaptureManifestAsync(root));
        await Assert.ThrowsAnyAsync<Exception>(() => Store().WriteBatchAsync(Records(2)));
    }

    [Fact]
    public async Task MissingJournalHeadCannotBeReportedAsValidEmptyDataset()
    {
        await Store().WriteBatchAsync(Records(0));
        File.Delete(Head);
        Assert.False((await Store().VerifyAsync()).IsValid);
        await Assert.ThrowsAsync<InvalidDataException>(() => Store().GetManifestAsync());
        await Assert.ThrowsAsync<InvalidDataException>(() => Store().WriteBatchAsync(Records(1)));
        Assert.False(File.Exists(Head));
    }

    [Theory]
    [InlineData(65535)]
    [InlineData(65536)]
    [InlineData(65537)]
    [InlineData(131071)]
    [InlineData(131072)]
    [InlineData(131073)]
    [InlineData(262145)]
    public async Task SmallAndLargeDeltasPreserveGenerationAndRejectTrailingCorruption(int metadataBytes)
    {
        var writer = Store(interval: 20);
        await writer.WriteBatchAsync(Records(0)); await writer.WriteBatchAsync(Records(1));
        var head = JsonNode.Parse(File.ReadAllText(Head))!;
        var state = head["state"]!;
        var delta = JsonNode.Parse(File.ReadAllText(Path.Combine(root, state["tail"]!["path"]!.GetValue<string>())))!;
        // Unknown JSON fields are supported by existing readers. Pad a legitimate delta
        // at several metadata sizes without inventing Parquet entries.
        delta["futureMetadata"] = "";
        var emptyLength = JsonSerializer.SerializeToUtf8Bytes(delta, Json).Length;
        delta["futureMetadata"] = new string('x', metadataBytes - emptyLength);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(delta, Json);
        Assert.Equal(metadataBytes, bytes.Length);
        var sha = Convert.ToHexString(SHA256.HashData(bytes));
        var relative = $"_manifest-journal/{sha}.json";
        File.WriteAllBytes(Path.Combine(root, relative), bytes);
        state["tail"]!["path"] = relative;
        state["tail"]!["sha256"] = sha;
        head["sha256"] = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(state, Json)));
        File.WriteAllText(Head, head.ToJsonString(Json));
        var committedHead = File.ReadAllBytes(Head);

        Assert.Equal(4, (await Store(false).GetManifestAsync()).Files.Count);
        Assert.True((await Store(false).VerifyAsync()).IsValid);
        Assert.Equal(4, JsonSerializer.Deserialize<DatasetManifest>(await ParquetMarketDatasetStore.CaptureManifestAsync(root), Json)!.Files.Count);
        Assert.Equal(committedHead, File.ReadAllBytes(Head));
        // Populate a writer-owned cache containing the padded delta, then force its checkpoint.
        var cachedWriter = Store(interval: 3);
        await cachedWriter.WriteBatchAsync(Records(2));
        committedHead = File.ReadAllBytes(Head);
        File.AppendAllText(Path.Combine(root, relative), " ");
        await Assert.ThrowsAsync<InvalidDataException>(() => Store(false).GetManifestAsync());
        await Assert.ThrowsAsync<InvalidDataException>(() => Store().WriteBatchAsync(Records(2)));
        await Assert.ThrowsAsync<InvalidDataException>(() => cachedWriter.WriteBatchAsync(Records(3)));
        Assert.Equal(committedHead, File.ReadAllBytes(Head));
        File.WriteAllBytes(Path.Combine(root, relative), bytes);
        await cachedWriter.WriteBatchAsync(Records(3));
        Assert.Equal(8, (await Store(false).VerifyAsync()).RowCount);
    }

    [Fact]
    public async Task CheckpointRevalidatesCachedMetadataAndRetryChecksCommittedParquet()
    {
        var writer = Store(interval: 1); await writer.WriteBatchAsync(Records(0));
        var node = JsonNode.Parse(File.ReadAllText(Head))!;
        var checkpointPath = Path.Combine(root, node["state"]!["checkpoint"]!["path"]!.GetValue<string>());
        var original = File.ReadAllBytes(checkpointPath);
        File.AppendAllText(checkpointPath, " ");
        await Assert.ThrowsAsync<InvalidDataException>(() => writer.WriteBatchAsync(Records(1)));
        File.WriteAllBytes(checkpointPath, original);
        var entry = (await writer.GetManifestAsync()).Files[0];
        File.AppendAllText(Path.Combine(root, entry.RelativePath), "corrupt");
        await Assert.ThrowsAsync<InvalidDataException>(() => writer.WriteBatchAsync(Records(0)));
    }

    [Theory]
    [InlineData("checkpoint", false)]
    [InlineData("middle", false)]
    [InlineData("tail", false)]
    [InlineData("middle", true)]
    public async Task WarmCheckpointRehashesAllMetadataAndPreservesHeadOnFailure(string target, bool missing)
    {
        const int interval = 7;
        var writer = Store(interval: interval);
        for (var n = 0; n < interval; n++) await writer.WriteBatchAsync(Records(n));
        var originalHead = File.ReadAllBytes(Head);
        var state = JsonNode.Parse(originalHead)!["state"]!;
        var reference = state[target == "checkpoint" ? "checkpoint" : "tail"]!;
        if (target == "middle")
            for (var n = 0; n < 3; n++)
                reference = JsonNode.Parse(File.ReadAllText(Path.Combine(root, reference["path"]!.GetValue<string>())))!["previous"]!;
        var path = Path.Combine(root, reference["path"]!.GetValue<string>());
        var original = File.ReadAllBytes(path);
        if (missing) File.Delete(path); else File.AppendAllText(path, " ");
        if (missing) await Assert.ThrowsAsync<FileNotFoundException>(() => writer.WriteBatchAsync(Records(interval)));
        else await Assert.ThrowsAsync<InvalidDataException>(() => writer.WriteBatchAsync(Records(interval)));
        Assert.Equal(originalHead, File.ReadAllBytes(Head));
        File.WriteAllBytes(path, original);
        await writer.WriteBatchAsync(Records(interval));
        Assert.Equal(0, JsonNode.Parse(File.ReadAllBytes(Head))!["state"]!["depth"]!.GetValue<int>());
        Assert.Equal(2 * (interval + 1), (await Store(false).VerifyAsync()).RowCount);
        Assert.Equal(2 * interval, JsonSerializer.Deserialize<DatasetManifest>(
            await CapturePinned(originalHead), Json)!.Files.Count);

        async Task<byte[]> CapturePinned(byte[] pinned)
        {
            var current = File.ReadAllBytes(Head);
            try { File.WriteAllBytes(Head, pinned); return await ParquetMarketDatasetStore.CaptureManifestAsync(root); }
            finally { File.WriteAllBytes(Head, current); }
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task PreparedCheckpointWaitsForEveryHashBeforePublishingOrReleasingWriter(bool failPreparation)
    {
        var writer = Store(interval: 2);
        await writer.WriteBatchAsync(Records(0));
        await writer.WriteBatchAsync(Records(1));
        var previousHead = File.ReadAllBytes(Head);
        var directory = Path.Combine(root, "_manifest-journal");
        var originalFiles = Directory.GetFiles(directory).Order().ToArray();
        var tail = JsonNode.Parse(previousHead)!["state"]!["tail"]!["path"]!.GetValue<string>();
        var path = Path.Combine(root, tail);
        var original = File.ReadAllBytes(path);
        var prepared = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        writer.JournalValidationReadHook = (_, token) => release.Task.WaitAsync(token);
        writer.PublicationHook = phase =>
        {
            if (phase != "JournalCheckpointPrepared") return;
            prepared.SetResult();
            if (failPreparation) throw new IOException("Injected preparation failure.");
        };
        var pending = writer.WriteBatchAsync(Records(2));
        try
        {
            await prepared.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.False(pending.IsCompleted);
            Assert.Equal(previousHead, File.ReadAllBytes(Head));
            Assert.Equal(originalFiles, Directory.GetFiles(directory).Order().ToArray());
            if (!failPreparation) File.AppendAllText(path, " ");
        }
        finally { release.TrySetResult(); }

        if (failPreparation) await Assert.ThrowsAsync<IOException>(() => pending);
        else await Assert.ThrowsAsync<InvalidDataException>(() => pending);
        Assert.Equal(previousHead, File.ReadAllBytes(Head));
        Assert.Equal(originalFiles, Directory.GetFiles(directory).Order().ToArray());
        File.WriteAllBytes(path, original);
        writer.JournalValidationReadHook = null;
        writer.PublicationHook = null;
        await writer.WriteBatchAsync(Records(2));
        Assert.Equal(6, (await Store(false).VerifyAsync()).RowCount);
    }

    [Fact]
    public async Task ParallelCheckpointCancellationJoinsBoundedReadersBeforeReleasingWriter()
    {
        var limit = ParquetMarketDatasetStore.JournalValidationConcurrency;
        var interval = limit * 2 + 1;
        var writer = Store(interval: interval);
        for (var n = 0; n < interval; n++) await writer.WriteBatchAsync(Records(n));
        var before = File.ReadAllBytes(Head);
        using var cts = new CancellationTokenSource();
        var allStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        int active = 0, started = 0;
        writer.JournalValidationReadHook = async (_, token) =>
        {
            Interlocked.Increment(ref active);
            if (Interlocked.Increment(ref started) == limit) allStarted.TrySetResult();
            try { await Task.Delay(Timeout.Infinite, token); }
            finally { Interlocked.Decrement(ref active); }
        };
        var pending = writer.WriteBatchAsync(Records(interval), cts.Token);
        try
        {
            await allStarted.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Equal(limit, Volatile.Read(ref active));
            Assert.Equal(limit, Volatile.Read(ref started));
        }
        finally { cts.Cancel(); }
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
        Assert.Equal(0, Volatile.Read(ref active));
        Assert.Equal(before, File.ReadAllBytes(Head));
        writer.JournalValidationReadHook = null;
        await writer.WriteBatchAsync(Records(interval));
        Assert.Equal(2 * (interval + 1), (await Store(false).VerifyAsync()).RowCount);
    }

    [Fact]
    public async Task ValidationReportsCheckpointAndDeltaCostsWithoutFileNames()
    {
        var log = new ValidationLog();
        var settings = Options.Create(new DatasetStorageSettings
        {
            RootPath = root, UseManifestJournal = true, ManifestJournalCheckpointBatches = 3
        });
        var writer = new ParquetMarketDatasetStore(settings, this, log);
        for (var n = 0; n < 3; n++) await writer.WriteBatchAsync(Records(n));
        var reloaded = new ParquetMarketDatasetStore(settings, this, log);
        await reloaded.PreloadJournalAsync(CancellationToken.None);
        await reloaded.WriteBatchAsync(Records(3));
        Assert.Equal(new[] { 7303, 7302 }, log.Events.Select(x => x.Id).ToArray());
        foreach (var (_, fields) in log.Events)
        {
            Assert.Equal(3, fields["MetadataFiles"]);
            Assert.Equal(2, fields["JournalDepth"]);
            Assert.InRange((int)fields["DeltasAtLeast100Ms"]!, 0, 2);
            double Ms(string name) => Assert.IsType<double>(fields[name]);
            Assert.InRange(Ms("CheckpointFileMs"), 0, Ms("TotalMs"));
            Assert.InRange(Ms("SlowestFileOpenMs") + Ms("SlowestFileReadMs") + Ms("SlowestFileHashMs"), 0, Ms("SlowestReadHashMs") + 0.001);
            Assert.InRange(Ms("DeltaOpenSumMs") + Ms("DeltaReadSumMs") + Ms("DeltaHashSumMs"), 0, Ms("DeltaSumMs") + 0.001);
            Assert.DoesNotContain("manifest-journal", JsonSerializer.Serialize(fields));
        }
        Assert.Equal(8, (await Store(false).VerifyAsync()).RowCount);
    }

    private sealed class ValidationLog : ILogger<ParquetMarketDatasetStore>
    {
        public readonly List<(int Id, Dictionary<string, object?> Fields)> Events = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (eventId.Id is 7302 or 7303 && state is IEnumerable<KeyValuePair<string, object?>> fields)
                Events.Add((eventId.Id, fields.ToDictionary(x => x.Key, x => x.Value)));
        }
    }

    [Fact]
    public async Task WarmCheckpointUsesEveryReferenceAndCannotAdoptMutatedPublicManifest()
    {
        var writer = Store(interval: 5);
        for (var n = 0; n < 5; n++) await writer.WriteBatchAsync(Records(n));
        // GetManifest exposes a separate verified inventory, not writer-owned cache.
        (await writer.GetManifestAsync()).Files.Clear();
        var reads = new System.Collections.Concurrent.ConcurrentBag<string>();
        writer.JournalValidationReadHook = (path, _) => { reads.Add(path); return Task.CompletedTask; };
        await writer.WriteBatchAsync(Records(5));
        Assert.Equal(5, reads.Count); // One checkpoint and four deltas, all distinct.
        Assert.Equal(reads.Count, reads.Distinct().Count());
        Assert.Equal(12, (await Store(false).VerifyAsync()).RowCount);
    }

    [Fact]
    public async Task HostedWriterPreloadsWithoutPublishingAndRechecksOnlyOnFirstAppend()
    {
        var seed = Store(interval: 10);
        for (var n = 0; n < 4; n++) await seed.WriteBatchAsync(Records(n));
        var before = File.ReadAllBytes(Head);
        var store = Store(interval: 10);
        var reads = new System.Collections.Concurrent.ConcurrentBag<string>();
        store.JournalValidationReadHook = (path, _) => { reads.Add(path); return Task.CompletedTask; };
        var settings = Options.Create(new DatasetStorageSettings
        {
            RootPath = root, UseManifestJournal = true, ManifestJournalCheckpointBatches = 10, BatchSize = 2
        });
        using var writer = new MarketDatasetWriterHostedService(store, settings, NullLogger<MarketDatasetWriterHostedService>.Instance);
        var committed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        store.PublicationHook = phase => { if (phase == "ManifestPublished") committed.TrySetResult(); };
        await writer.StartAsync(CancellationToken.None);
        try
        {
            Assert.Equal(before, File.ReadAllBytes(Head));
            foreach (var record in Records(4)) Assert.True(await writer.EnqueueAsync(record));
            await committed.Task.WaitAsync(TimeSpan.FromSeconds(10));
            foreach (var record in Records(5)) Assert.True(await writer.EnqueueAsync(record));
        }
        finally { await writer.StopAsync(CancellationToken.None); }
        Assert.Equal(4, reads.Count);
        Assert.Equal(4, reads.Distinct().Count());
        Assert.Equal(12, (await Store(false).VerifyAsync()).RowCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task PreloadCannotHideMetadataDamageBeforeFirstWrite(bool missing)
    {
        var seed = Store(interval: 10);
        for (var n = 0; n < 3; n++) await seed.WriteBatchAsync(Records(n));
        var before = File.ReadAllBytes(Head);
        var store = Store(interval: 10);
        await store.PreloadJournalAsync(CancellationToken.None);
        var tail = JsonNode.Parse(before)!["state"]!["tail"]!["path"]!.GetValue<string>();
        var path = Path.Combine(root, tail);
        var original = File.ReadAllBytes(path);
        if (missing) File.Delete(path); else File.AppendAllText(path, " ");
        if (missing) await Assert.ThrowsAsync<FileNotFoundException>(() => store.WriteBatchAsync(Records(3)));
        else await Assert.ThrowsAsync<InvalidDataException>(() => store.WriteBatchAsync(Records(3)));
        Assert.Equal(before, File.ReadAllBytes(Head));
        File.WriteAllBytes(path, original);
        await store.WriteBatchAsync(Records(3));
        Assert.Equal(8, (await Store(false).VerifyAsync()).RowCount);
    }

    [Fact]
    public async Task PreloadYieldsToNewerCommittedHeadFromAnotherWriter()
    {
        var other = Store(interval: 10);
        await other.WriteBatchAsync(Records(0));
        var store = Store(interval: 10);
        await store.PreloadJournalAsync(CancellationToken.None);
        await other.WriteBatchAsync(Records(1));
        await store.WriteBatchAsync(Records(2));
        Assert.Equal(6, (await Store(false).VerifyAsync()).RowCount);
        Assert.Equal(2, (await store.WriteBatchAsync(Records(1))).FilesSkipped);
    }

    [Fact]
    public async Task ConversionRejectsCorruptLegacyHashAndDerivedDataset()
    {
        await Store(false).WriteBatchAsync(Records(0));
        File.AppendAllText(Head, " ");
        await Assert.ThrowsAsync<InvalidDataException>(() => Store().WriteBatchAsync(Records(1)));
        var manifest = JsonSerializer.Deserialize<DatasetManifest>(File.ReadAllBytes(Head), Json)!;
        manifest.ForexDerivationVersion = "synthetic-bound-derivation";
        var raw = JsonSerializer.SerializeToUtf8Bytes(manifest, Json);
        File.WriteAllBytes(Head, raw);
        File.WriteAllText(Path.Combine(root, "_manifest.sha256"), Convert.ToHexString(SHA256.HashData(raw)));
        await Assert.ThrowsAsync<InvalidOperationException>(() => Store().WriteBatchAsync(Records(1)));
        Assert.Equal(raw, File.ReadAllBytes(Head));
    }

    [Fact]
    public async Task EmptyLegacyManifestUsesConfiguredSchemaOnFirstJournalAppend()
    {
        Directory.CreateDirectory(root);
        var empty = JsonSerializer.SerializeToUtf8Bytes(new DatasetManifest { SchemaVersion = "old-empty-schema" }, Json);
        File.WriteAllBytes(Head, empty);
        File.WriteAllText(Path.Combine(root, "_manifest.sha256"), Convert.ToHexString(SHA256.HashData(empty)));
        await Store().WriteBatchAsync(Records(0));
        Assert.True((await Store().VerifyAsync()).IsValid);
    }

    [Fact]
    public async Task JournalSnapshotExportsLegacyFormatAndStaysStableAfterCheckpoints()
    {
        var writer = Store(); await writer.WriteBatchAsync(Records(0)); await writer.WriteBatchAsync(Records(1));
        var output = root + "-snapshot";
        try
        {
            await ForexDatasetSnapshot.ExportAsync(root, output, "EURUSD", UtcNow, UtcNow.AddMinutes(1));
            var snapshot = Store(false, path: output);
            var before = await snapshot.VerifyAsync();
            Assert.True(before.IsValid); Assert.Equal(2, before.RowCount);
            Assert.False(ParquetMarketDatasetStore.IsJournalRoot(File.ReadAllBytes(Path.Combine(output, "_manifest.json"))));
            for (var n = 2; n < 8; n++) await writer.WriteBatchAsync(Records(n));
            Assert.Equal(before.ManifestSha256, (await snapshot.VerifyAsync()).ManifestSha256);
            Assert.Equal(2, (await snapshot.ReadAsync(new())).Count);
        }
        finally { if (Directory.Exists(output)) Directory.Delete(output, true); }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task JournalAndLegacyHaveIdenticalForexReplaySignalsFillsAndExits(bool samePartitions)
    {
        using var legacy = new ForexResearchFixture();
        using var journal = new ForexResearchFixture();
        journal.Dataset = new(Options.Create(new DatasetStorageSettings { RootPath = journal.DatasetPath,
            UseManifestJournal = true, ManifestJournalCheckpointBatches = 3 }), journal,
            NullLogger<ParquetMarketDatasetStore>.Instance);
        if (samePartitions)
            foreach (var group in ForexResearchFixture.Records().Chunk(32)) await legacy.Dataset.WriteBatchAsync(group);
        else await legacy.Dataset.WriteBatchAsync(ForexResearchFixture.Records());
        // Different partitioning, delta chains and checkpoints must not change replay decisions.
        foreach (var group in ForexResearchFixture.Records().Chunk(32)) await journal.Dataset.WriteBatchAsync(group);
        var request = new ReplayStartRequest("EURUSD", ForexResearchFixture.Start, ForexResearchFixture.Start.AddSeconds(192))
            { StrategyId = "patterns" };
        var first = await legacy.Replay().RunForexResearchAsync(request);
        var second = await journal.Replay().RunForexResearchAsync(request);
        Assert.True(first.ClosedTradeCount > 0);
        if (samePartitions)
        {
            Assert.Equal(first.InputSha256, second.InputSha256);
            Assert.Equal(first.OutputSha256, second.OutputSha256);
        }
        else
        {
            // Provenance binds the manifest/file partitioning as well as canonical events.
            Assert.NotEqual(first.InputSha256, second.InputSha256);
            Assert.Equal(first.RequestSha256, second.RequestSha256);
        }
        Assert.Equal(JsonSerializer.Serialize(first.Trades), JsonSerializer.Serialize(second.Trades));
    }

    [Fact]
    public async Task FailedConversionPreservesLegacyAndOldGenerationsSurviveCheckpoint()
    {
        await Store(false).WriteBatchAsync(Records(0));
        var old = File.ReadAllBytes(Head);
        var writer = Store(interval: 1);
        writer.PublicationHook = phase => { if (phase == "JournalCheckpointPublished") throw new IOException("Interrupted conversion"); };
        await Assert.ThrowsAsync<IOException>(() => writer.WriteBatchAsync(Records(1)));
        Assert.Equal(old, File.ReadAllBytes(Head));
        Assert.True((await Store(false).VerifyAsync()).IsValid);
        writer.PublicationHook = null;
        await writer.WriteBatchAsync(Records(1));
        var pinned = File.ReadAllBytes(Head);
        await writer.WriteBatchAsync(Records(2));
        var current = File.ReadAllBytes(Head);
        // Emulates a reader that pinned an old head before the new checkpoint was published.
        File.WriteAllBytes(Head, pinned);
        Assert.Equal(4, (await Store(false).VerifyAsync()).RowCount);
        File.WriteAllBytes(Head, current);
        Assert.Equal(6, (await Store(false).VerifyAsync()).RowCount);
    }

    [Fact]
    public async Task OrphanWithDifferentCanonicalContentCannotBeAdopted()
    {
        var writer = Store();
        writer.PublicationHook = phase => { if (phase == "ParquetPublished") throw new IOException("Interrupted"); };
        await Assert.ThrowsAsync<IOException>(() => writer.WriteBatchAsync(Records(0)));
        var orphan = Directory.GetFiles(root, "*.parquet", SearchOption.AllDirectories).Single();
        var other = Path.Combine(root, "other");
        var otherWriter = Store(path: other);
        await otherWriter.WriteBatchAsync(Records(5));
        var file = (await otherWriter.GetManifestAsync()).Files.Single(x => x.InstrumentId == "EURUSD");
        File.Copy(Path.Combine(other, file.RelativePath), orphan, true);
        writer.PublicationHook = null;
        await Assert.ThrowsAsync<InvalidDataException>(() => writer.WriteBatchAsync(Records(0)));
        Assert.False(File.Exists(Head));
    }

    public void Dispose()
    {
        if (!Path.GetFullPath(root).StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Test root escaped temporary directory.");
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }
}
