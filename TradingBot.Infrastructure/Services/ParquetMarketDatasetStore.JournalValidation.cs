using System.Diagnostics;
using System.Buffers;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;

namespace TradingBot.Infrastructure.Services;

public sealed partial class ParquetMarketDatasetStore
{
    // Bound handles, buffers and outstanding disk reads. No setting changes the integrity contract.
    internal const int JournalValidationConcurrency = 16;
    // Test-only scheduling/fault injection, never set by application configuration.
    internal Func<string, CancellationToken, Task>? JournalValidationReadHook { get; set; }

    private async Task RevalidateJournalAsync(JournalCache cache, CancellationToken token, bool firstWrite = false)
    {
        if (cache.Metadata.Count != cache.State.Depth + 1 || cache.Metadata[0] != cache.State.Checkpoint)
            throw new InvalidDataException("Journal cache references do not match its generation.");
        var total = Stopwatch.GetTimestamp();
        long bytes = 0;
        double slowestMs = 0;
        long slowestBytes = 0;
        var measurementGate = new object();
        await Parallel.ForEachAsync(cache.Metadata, new ParallelOptions
        {
            MaxDegreeOfParallelism = JournalValidationConcurrency, CancellationToken = token
        }, async (reference, ct) =>
        {
            var path = ResolveJournalFile(reference);
            var started = Stopwatch.GetTimestamp();
            if (JournalValidationReadHook is { } hook) await hook(reference.Path, ct).ConfigureAwait(false);
            // Stream the large checkpoint too: no second 130 MB byte array or JSON/index reconstruction.
            // FileShare.Read denies concurrent writes/deletion while that file is being hashed.
            await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                1, FileOptions.Asynchronous | FileOptions.SequentialScan);
            var length = stream.Length;
            var hash = await HashJournalStreamAsync(stream, ct).ConfigureAwait(false);
            if (!hash.Equals(reference.Sha256, StringComparison.Ordinal))
                throw new InvalidDataException("Journal metadata SHA-256 mismatch.");
            Interlocked.Add(ref bytes, length);
            var elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            lock (measurementGate)
                if (elapsed > slowestMs) { slowestMs = elapsed; slowestBytes = length; }
        }).ConfigureAwait(false);
        // ForEachAsync joins all readers on failure/cancellation; publication occurs only after success.
        var validationEvent = firstWrite ? new EventId(7303, "DatasetJournalPreloadValidation") : new EventId(7302, "DatasetJournalValidation");
        _logger.LogInformation(validationEvent,
            "Revalidated dataset journal Files={FileCount} Depth={JournalDepth} MetadataFiles={MetadataFiles} MetadataBytes={MetadataBytes} TotalMs={TotalMs} ReadConcurrencyLimit={ReadConcurrencyLimit} SlowestReadHashMs={SlowestReadHashMs} SlowestReadHashBytes={SlowestReadHashBytes} Phase={Phase}.",
            cache.Manifest.Files.Count, cache.State.Depth, cache.Metadata.Count, bytes,
            Stopwatch.GetElapsedTime(total).TotalMilliseconds, JournalValidationConcurrency, slowestMs, slowestBytes,
            firstWrite ? "FirstWrite" : "Checkpoint");
    }

    private static async Task<string> HashJournalStreamAsync(FileStream stream, CancellationToken token)
    {
        // Large explicit reads avoid thousands of tiny asynchronous reads on the checkpoint.
        // Small deltas use small pooled buffers; at most 16 buffers/handles can be live.
        var buffer = ArrayPool<byte>.Shared.Rent((int)Math.Clamp(stream.Length, 4096L, 131072L));
        try
        {
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            int read;
            while ((read = await stream.ReadAsync(buffer.AsMemory(), token).ConfigureAwait(false)) != 0)
                hash.AppendData(buffer, 0, read);
            return Convert.ToHexString(hash.GetHashAndReset());
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
    }
}
