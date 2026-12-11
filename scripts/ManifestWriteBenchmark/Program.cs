using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TradingBot.Application.Configuration;
using TradingBot.Application.DTOs;
using TradingBot.Application.Interfaces;
using TradingBot.Infrastructure.Services;

// Metadata scale experiment through the production writer. No DB, broker or source-data input.
// Seed entries deliberately reference nonexistent files: these are NOT replay datasets.
var counts = new[] { 1000, 25000, 250000 };
var samples = 3;
var mode = "legacy";
var depth = 1650;
for (var i = 0; i < args.Length; i += 2)
{
    if (i + 1 == args.Length) throw new ArgumentException("Expected --counts N,N,N, --samples N, --mode legacy/journal/journal-load/journal-checkpoint or --depth N.");
    switch (args[i])
    {
        case "--counts": counts = args[i + 1].Split(',').Select(int.Parse).ToArray(); break;
        case "--samples": samples = int.Parse(args[i + 1]); break;
        case "--mode": mode = args[i + 1]; break;
        case "--depth": depth = int.Parse(args[i + 1]); break;
        default: throw new ArgumentException("Only synthetic counts/samples/mode/depth are accepted; no dataset or DB path.");
    }
}
if (counts.Length is < 1 or > 5 || counts.Distinct().Count() != counts.Length
    || counts.Any(x => x is < 1 or > 250000) || samples is < 1 or > 10 || depth is < 0 or > 4095
    || mode is not ("legacy" or "journal" or "journal-load" or "journal-checkpoint"))
    throw new ArgumentException("Use 1-5 distinct counts in 1..250000, 1-10 samples, depth 0..4095 and legacy/journal/journal-load/journal-checkpoint mode.");
if (mode is not ("journal-load" or "journal-checkpoint") && args.Contains("--depth"))
    throw new ArgumentException("--depth applies only to journal-load/checkpoint mode.");
if (mode == "journal-checkpoint" && depth < 1)
    throw new ArgumentException("Checkpoint benchmark needs depth 1..4095 before the measured write.");
if (!File.Exists("TradingBot.sln")) throw new InvalidOperationException("Run from the repository root.");
var root = Path.GetFullPath(Path.Combine("TestResults", "manifest-write-benchmark", Guid.NewGuid().ToString("N")));
Directory.CreateDirectory(root);
await File.WriteAllTextAsync(Path.Combine(root, "NOT-A-REPLAY-DATASET.txt"),
    "Synthetic manifest inventory; old entries have no files. Never use as research/training input.\n");
if (mode is "journal-load" or "journal-checkpoint")
{
    await JournalLoadBenchmark.RunAsync(root, counts, samples, depth, mode == "journal-checkpoint");
    return;
}
var json = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
var reportJson = new JsonSerializerOptions(json) { WriteIndented = true };
var now = new DateTime(2026, 1, 5, 12, 0, 0, DateTimeKind.Utc);
const string instrument = "FX-CASH-EUR-USD-IDEALPRO";
const string schema = "market-data-v2.parquet-v1";
var timingType = typeof(ParquetMarketDatasetStore).Assembly.GetType("TradingBot.Infrastructure.Services.CollectionTiming", true)!;
var snapshotMethod = timingType.GetMethod("Snapshot", BindingFlags.Public | BindingFlags.Instance)!;
var results = new List<object>();
// Warm up Parquet/JIT separately; never include this observation in measured cases.
await RunCase(10, 1, "warmup", false);
foreach (var count in counts) await RunCase(count, samples, $"entries-{count}", true);
var report = new
{
    version = "manifest-write-benchmark-v2", createdUtc = DateTime.UtcNow, counts, samples, mode,
    infrastructureSha256 = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(typeof(ParquetMarketDatasetStore).Assembly.Location))),
    scope = "Synthetic metadata inventory; production WriteBatchAsync, no SQLite/broker/live data. Not a valid replay dataset.",
    limitations = new[] { "Sequential warm-cache experiment, not an isolated disk or cold-cache benchmark.",
        "Active collector/other processes may share CPU and disk; timestamps identify interference.",
        "Append timings do not include producer queue/flush interval; no profitability or N3 acceptance claim." },
    results, canSendOrders = false
};
await File.WriteAllTextAsync(Path.Combine(root, "report.json"), JsonSerializer.Serialize(report, reportJson));
Console.WriteLine($"Report: {Path.Combine(root, "report.json")}");

async Task RunCase(int count, int iterations, string name, bool measured)
{
    var path = Path.Combine(root, name);
    Directory.CreateDirectory(path);
    var manifest = new DatasetManifest { SchemaVersion = schema, UpdatedAtUtc = now };
    for (var n = 0; n < count; n++)
        manifest.Files.Add(new DatasetFileManifestEntry
        {
            RelativePath = $"instrument={instrument}/date=2026-01-05/type=bid/part-20260105T0000000000000Z-20260105T0000010000000Z-{n:x16}.parquet",
            InstrumentId = instrument, DateUtc = now.Date, DataType = "bid", RowCount = 100,
            MinimumEventTimeUtc = now.AddSeconds(-1), MaximumEventTimeUtc = now,
            CreatedAtUtc = now, SchemaVersion = schema, ContentSha256 = new string('A', 64)
        });
    var manifestPath = Path.Combine(path, "_manifest.json");
    await using (var stream = File.Create(manifestPath)) await JsonSerializer.SerializeAsync(stream, manifest, json);
    await File.WriteAllTextAsync(Path.Combine(path, "_manifest.sha256"), Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(manifestPath))));
    manifest.Files.Clear();
    var store = new ParquetMarketDatasetStore(Options.Create(new DatasetStorageSettings { RootPath = path, Enabled = true,
        UseManifestJournal = mode == "journal", ManifestJournalCheckpointBatches = iterations + 1 }),
        new FixedClock(now), NullLogger<ParquetMarketDatasetStore>.Instance);
    // Report conversion and a forced checkpoint separately from steady appends, rather than hiding their cost.
    var total = iterations + (mode == "journal" ? 2 : 0);
    for (var n = 0; n < total; n++)
    {
        var records = Enumerable.Range(0, 100).Select(k => new MarketDatasetRecord
        {
            EventId = $"synthetic-{n}-{k}", InstrumentId = instrument, Symbol = "EURUSD",
            DataType = k % 2 == 0 ? "bid" : "ask", EventTimeUtc = now.AddSeconds(n).AddMilliseconds(k),
            ReceivedTimeUtc = now.AddSeconds(n).AddMilliseconds(k + 10), Source = "Synthetic.ManifestBenchmark",
            Price = k % 2 == 0 ? 1.1m : 1.10001m, Size = 1, IsFinal = true,
            QualityStatus = "Healthy", CanPersist = true, CanTriggerTrading = false
        }).ToArray();
        using var timing = (IDisposable)Activator.CreateInstance(timingType, nonPublic: true)!;
        var beforeBytes = new FileInfo(manifestPath).Length;
        var allocated = GC.GetTotalAllocatedBytes(true);
        var gc = Enumerable.Range(0, 3).Select(GC.CollectionCount).ToArray();
        var started = DateTime.UtcNow;
        var stopwatch = Stopwatch.StartNew();
        var written = await store.WriteBatchAsync(records);
        stopwatch.Stop();
        var allocatedBytes = GC.GetTotalAllocatedBytes(true) - allocated;
        var gcDelta = Enumerable.Range(0, 3).Select(i => GC.CollectionCount(i) - gc[i]).ToArray();
        var phases = (Dictionary<string, double>)snapshotMethod.Invoke(timing, null)!;
        if (written.FilesCreated != 2 || written.RowsWritten != 100) throw new InvalidDataException("Unexpected synthetic write result.");
        // Full generation verification outside the measured write, including immutable journal reference hashes.
        var captured = await ParquetMarketDatasetStore.CaptureManifestAsync(path);
        var capturedManifest = JsonSerializer.Deserialize<DatasetManifest>(captured, json)!;
        if (capturedManifest.Files.Count != count + (n + 1) * 2) throw new InvalidDataException("Manifest entry count mismatch.");
        var item = new { inventoryEntriesBefore = count + n * 2, sample = n + 1, startedUtc = started,
            kind = mode != "journal" ? "legacy-append" : n == 0 ? "conversion" : n == total - 1 ? "checkpoint" : "journal-append",
            manifestBytesBefore = beforeBytes, writeMilliseconds = stopwatch.Elapsed.TotalMilliseconds,
            allocatedBytes, gcCollections = gcDelta,
            phases, written.FilesCreated, written.RowsWritten, manifestHashVerified = true };
        if (measured) { results.Add(item); Console.WriteLine(JsonSerializer.Serialize(item, json)); }
    }
}

sealed class FixedClock(DateTime now) : IClock { public DateTime UtcNow => now; }
