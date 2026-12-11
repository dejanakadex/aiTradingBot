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
    public static async Task RunAsync(string root, int[] counts, int samples, int depth)
    {
        var results = new List<object>();
        await Run(10, 2, 1, "warmup", false);
        foreach (var count in counts) await Run(count, depth, samples, $"entries-{count}", true);
        var report = new { version = "manifest-journal-load-benchmark-v1", createdUtc = DateTime.UtcNow,
            counts, samples, depth, infrastructureSha256 = Hash(File.ReadAllBytes(typeof(ParquetMarketDatasetStore).Assembly.Location)),
            scope = "Synthetic linked metadata; production GetManifestAsync with new store per sample. No DB/broker/live dataset.",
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
            for (var n = 0; n < chainDepth; n++)
                tail = await Save(new { previous = tail, entries = new[] { Entry(count + n, seed.SchemaVersion) } });
            var state = new { checkpoint, tail, depth = chainDepth, updatedAtUtc = Now };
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
                var reader = new ParquetMarketDatasetStore(Options.Create(new DatasetStorageSettings { RootPath = directory }), new Clock(), logger);
                var allocated = GC.GetTotalAllocatedBytes(true); var started = DateTime.UtcNow;
                var watch = Stopwatch.StartNew();
                var manifest = await reader.GetManifestAsync();
                watch.Stop();
                var allocatedBytes = GC.GetTotalAllocatedBytes(true) - allocated;
                if (manifest.Files.Count != count + chainDepth || logger.Values == null)
                    throw new InvalidDataException("Journal count or load diagnostics missing.");
                // Outside timing. Same generation and every ordered entry must remain stable.
                var inventoryHash = Hash(JsonSerializer.SerializeToUtf8Bytes(manifest, Json));
                expectedInventoryHash ??= inventoryHash;
                var headAfter = await File.ReadAllBytesAsync(headPath);
                if (inventoryHash != expectedInventoryHash || !head.SequenceEqual(headAfter))
                    throw new InvalidDataException("Read changed generation or content.");
                var item = new { inventoryEntries = count, chainDepth, sample = n + 1, startedUtc = started,
                    milliseconds = watch.Elapsed.TotalMilliseconds, allocatedBytes, inventoryHash, metadataVerified = true,
                    phases = logger.Values };
                if (measured) { results.Add(item); Console.WriteLine(JsonSerializer.Serialize(item, Json)); }
            }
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
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (eventId.Id == 7301 && state is IEnumerable<KeyValuePair<string, object?>> values)
                Values = values.Where(x => x.Key != "{OriginalFormat}").ToDictionary(x => x.Key, x => x.Value);
        }
    }
}
