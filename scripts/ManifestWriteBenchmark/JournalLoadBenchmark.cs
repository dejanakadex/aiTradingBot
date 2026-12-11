using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingBot.Application.Configuration;
using TradingBot.Application.DTOs;
using TradingBot.Application.Interfaces;
using TradingBot.Infrastructure.Services;

// Synthetic metadata only. Reads use the actual store, not a second journal/replay engine.
internal static class JournalLoadBenchmark
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly DateTime Now = new(2026, 1, 5, 12, 0, 0, DateTimeKind.Utc);
    public static async Task RunAsync(string root, int[] counts, int samples, int depth, bool checkpointWrites = false)
    {
        var results = new List<object>();
        await Run(10, 2, 1, "warmup", false);
        foreach (var count in counts) await Run(count, depth, samples, $"entries-{count}", true);
        var report = new { version = "manifest-journal-load-benchmark-v2", createdUtc = DateTime.UtcNow, checkpointWrites,
            counts, samples, depth, infrastructureSha256 = Hash(File.ReadAllBytes(typeof(ParquetMarketDatasetStore).Assembly.Location)),
            scope = "Synthetic metadata; production reader or warm-writer full checkpoint. No DB/broker/live dataset.",
            limitations = new[] { "Cold store cache, NOT cold OS/disk cache: metadata was just created and OS caches are not purged.",
                "Runtime shares machine resources; this diagnostic interval is not collector acceptance.",
                "Nonexistent seed Parquet files: output is not valid research input. No N3 or power-loss claim." },
            results, canSendOrders = false };
        var reportPath = Path.Combine(root, "report.json");
        await File.WriteAllTextAsync(reportPath, JsonSerializer.Serialize(report, new JsonSerializerOptions(Json) { WriteIndented = true }));
        Console.WriteLine($"Report: {reportPath}");

        async Task Run(int count, int chainDepth, int iterations, string name, bool measured)
        {
            var directory = Path.Combine(root, name);
            Directory.CreateDirectory(Path.Combine(directory, "_manifest-journal"));
            var seed = new DatasetManifest { SchemaVersion = "market-data-v2.parquet-v1", UpdatedAtUtc = Now };
            for (var n = 0; n < count; n++) seed.Files.Add(Entry(n, seed.SchemaVersion));
            var checkpoint = await Save(seed);
            FileReference? tail = null;
            var seedDepth = checkpointWrites ? chainDepth - 1 : chainDepth;
            for (var n = 0; n < seedDepth; n++)
                tail = await Save(new { previous = tail, entries = new[] { Entry(count + n, seed.SchemaVersion) } });
            var state = new { checkpoint, tail, depth = seedDepth, updatedAtUtc = Now };
            var head = JsonSerializer.SerializeToUtf8Bytes(new { format = "market-manifest-journal-v1",
                files = "Journal manifest: use a journal-aware reader or export a legacy snapshot.",
                state, sha256 = Hash(JsonSerializer.SerializeToUtf8Bytes(state, Json)) }, Json);
            var headPath = Path.Combine(directory, "_manifest.json");
            await File.WriteAllBytesAsync(headPath, head);
            seed.Files.Clear();
            string? expectedInventoryHash = null;
            for (var n = 0; n < iterations; n++)
            {
                var logger = new LoadLogger();
                var reader = new ParquetMarketDatasetStore(Options.Create(new DatasetStorageSettings { RootPath = directory,
                    UseManifestJournal = checkpointWrites, ManifestJournalCheckpointBatches = chainDepth + 1 }), new Clock(), logger);
                double? preparationMs = null;
                if (checkpointWrites)
                {
                    // This is a disposable synthetic root only. Restore the same starting generation per sample.
                    await File.WriteAllBytesAsync(headPath, head);
                    var warm = Stopwatch.StartNew();
                    await reader.WriteBatchAsync(Batch(n, 0));
                    preparationMs = warm.Elapsed.TotalMilliseconds;
                    logger.Reset();
                }
                var allocated = GC.GetTotalAllocatedBytes(true); var started = DateTime.UtcNow;
                var watch = Stopwatch.StartNew();
                DatasetManifest? manifest = null;
                if (checkpointWrites) await reader.WriteBatchAsync(Batch(n, 1));
                else manifest = await reader.GetManifestAsync();
                watch.Stop();
                var allocatedBytes = GC.GetTotalAllocatedBytes(true) - allocated;
                var phases = logger.Values; // Public verification below emits a separate load event.
                manifest ??= await reader.GetManifestAsync();
                if (manifest.Files.Count != count + seedDepth + (checkpointWrites ? 2 : 0) || phases == null)
                    throw new InvalidDataException("Journal count or load diagnostics missing.");
                // Outside timing. Same generation and every ordered entry must remain stable.
                var inventoryHash = Hash(JsonSerializer.SerializeToUtf8Bytes(manifest, Json));
                var headAfter = await File.ReadAllBytesAsync(headPath);
                if (!checkpointWrites)
                {
                    expectedInventoryHash ??= inventoryHash;
                    if (inventoryHash != expectedInventoryHash || !head.SequenceEqual(headAfter))
                        throw new InvalidDataException("Read changed generation or content.");
                }
                else
                {
                    using var document = JsonDocument.Parse(headAfter);
                    if (document.RootElement.GetProperty("state").GetProperty("depth").GetInt32() != 0)
                        throw new InvalidDataException("Measured write did not create a checkpoint.");
                    foreach (var entry in manifest.Files.Where(x => x.InstrumentId == "BENCH"))
                        if (Hash(await File.ReadAllBytesAsync(Path.Combine(directory, entry.RelativePath))) != entry.ContentSha256)
                            throw new InvalidDataException("Checkpoint lost or corrupted new batch.");
                }
                var item = new { inventoryEntries = count, chainDepth, sample = n + 1, startedUtc = started,
                    milliseconds = watch.Elapsed.TotalMilliseconds, allocatedBytes, inventoryHash, metadataVerified = true,
                    preparationMs, phases };
                if (measured) { results.Add(item); Console.WriteLine(JsonSerializer.Serialize(item, Json)); }
            }
            MarketDatasetRecord[] Batch(int sample, int batch) => [new()
            {
                EventId = $"checkpoint-{sample}-{batch}", InstrumentId = "BENCH", Symbol = "BENCH",
                DataType = "trade", EventTimeUtc = Now.AddSeconds(sample * 2 + batch),
                ReceivedTimeUtc = Now.AddSeconds(sample * 2 + batch).AddMilliseconds(10), Source = "Synthetic",
                Price = 1, Size = 1, IsFinal = true, QualityStatus = "Healthy", CanPersist = true, CanTriggerTrading = false
            }];
            async Task<FileReference> Save<T>(T value)
            {
                var raw = JsonSerializer.SerializeToUtf8Bytes(value, Json); var sha = Hash(raw);
                var relative = $"_manifest-journal/{sha}.json";
                await File.WriteAllBytesAsync(Path.Combine(directory, relative), raw);
                return new FileReference(relative, sha);
            }
        }
    }
    private static DatasetFileManifestEntry Entry(int n, string schema) => new()
    {
        RelativePath = $"instrument=SYNTHETIC/date=2026-01-05/type=bid/part-{n:x16}.parquet",
        InstrumentId = "SYNTHETIC", DateUtc = Now.Date, DataType = "bid", RowCount = 1,
        MinimumEventTimeUtc = Now, MaximumEventTimeUtc = Now, CreatedAtUtc = Now,
        SchemaVersion = schema, ContentSha256 = new string('A', 64)
    };
    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));
    private sealed record FileReference(string Path, string Sha256);
    private sealed class Clock : IClock { public DateTime UtcNow => Now; }
    private sealed class LoadLogger : ILogger<ParquetMarketDatasetStore>
    {
        public Dictionary<string, object?>? Values { get; private set; }
        public void Reset() => Values = null;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (eventId.Id is 7301 or 7302 && state is IEnumerable<KeyValuePair<string, object?>> values)
                Values = values.Where(x => x.Key != "{OriginalFormat}").ToDictionary(x => x.Key, x => x.Value);
        }
    }
}
