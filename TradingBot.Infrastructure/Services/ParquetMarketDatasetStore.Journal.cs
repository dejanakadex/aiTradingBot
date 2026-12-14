using System.Security.Cryptography;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using TradingBot.Application.Configuration;
using TradingBot.Application.DTOs;
using TradingBot.Application.Interfaces;

namespace TradingBot.Infrastructure.Services;

public sealed partial class ParquetMarketDatasetStore
{
    private const string JournalFormat = "market-manifest-journal-v1";
    private const string JournalDirectory = "_manifest-journal";
    private const string UpgradeMessage = "Journal manifest: use a journal-aware reader or export a legacy snapshot.";
    private const int MaximumJournalRootBytes = 16384;
    private JournalCache? _journalCache;
    private JournalCache? _preloadedJournal;
    // Test fault injection at publication boundaries; never configured by application settings.
    internal Action<string>? PublicationHook { get; set; }

    private sealed record JournalFile(string Path, string Sha256);
    private sealed record JournalState(JournalFile Checkpoint, JournalFile? Tail, int Depth, DateTime UpdatedAtUtc);
    // Files deliberately has a non-array type: legacy readers fail instead of returning an empty/stale dataset.
    private sealed record JournalRoot(string Format, string Files, JournalState State, string Sha256);
    private sealed record JournalDelta(JournalFile? Previous, List<DatasetFileManifestEntry> Entries);
    private sealed record JournalCache(string RootHash, JournalState State, DatasetManifest Manifest,
        Dictionary<string, DatasetFileManifestEntry> Index, List<JournalFile> Metadata);
    private sealed class CaptureClock : IClock { public DateTime UtcNow => DateTime.UtcNow; }

    internal static bool IsJournalRoot(byte[] raw)
    {
        // The journal head has a bounded schema. Large roots are legacy manifests; avoid
        // materializing a second, enormous JSON DOM just to inspect their format.
        if (raw.Length > MaximumJournalRootBytes) return false;
        using var document = JsonDocument.Parse(raw);
        return document.RootElement.ValueKind == JsonValueKind.Object
            && document.RootElement.TryGetProperty("format", out var format)
            && format.GetString() == JournalFormat;
    }

    /// <summary>Pin one committed generation. Journal references are immutable and never deleted by writers.</summary>
    public static async Task<byte[]> CaptureManifestAsync(string root, CancellationToken token = default)
    {
        var store = new ParquetMarketDatasetStore(Microsoft.Extensions.Options.Options.Create(new DatasetStorageSettings { RootPath = root }),
            new CaptureClock(), NullLogger<ParquetMarketDatasetStore>.Instance);
        return await store.CaptureManifestCoreAsync(token).ConfigureAwait(false);
    }

    private async Task<byte[]> CaptureManifestCoreAsync(CancellationToken token)
    {
        var raw = await ReadRootAsync(token).ConfigureAwait(false);
        if (raw == null) throw new InvalidDataException("Manifest is missing.");
        return await CaptureManifestBytesAsync(raw, token).ConfigureAwait(false);
    }

    private async Task<byte[]> CaptureManifestBytesAsync(byte[] raw, CancellationToken token)
    {
        if (IsJournalRoot(raw))
        {
            var manifest = (await LoadJournalAsync(ParseRoot(raw), token).ConfigureAwait(false)).Manifest;
            manifest.Files = manifest.Files.OrderBy(x => x.RelativePath, StringComparer.Ordinal).ToList();
            return JsonSerializer.SerializeToUtf8Bytes(manifest, ManifestJsonOptions);
        }
        await ValidateLegacyHashAsync(raw, token).ConfigureAwait(false);
        return raw;
    }

    private async Task<byte[]?> ReadRootAsync(CancellationToken token)
    {
        var path = Path.Combine(_rootPath, ManifestFileName);
        var started = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                // File.Exists can report false on Windows sharing/access failures. Open directly;
                // a temporary sharing condition must never become a valid empty dataset.
                await using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete,
                    65536, FileOptions.Asynchronous);
                var bytes = new byte[checked((int)file.Length)];
                await file.ReadExactlyAsync(bytes, token).ConfigureAwait(false);
                return bytes;
            }
            catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
            {
                if (!Directory.Exists(Path.Combine(_rootPath, JournalDirectory))) return null;
                if (started.Elapsed >= TimeSpan.FromSeconds(1))
                    throw new InvalidDataException("Journal root is missing; existing metadata cannot be treated as an empty dataset.", ex);
            }
            catch (Exception ex) when (OperatingSystem.IsWindows()
                && ex is IOException or UnauthorizedAccessException
                && (ex.HResult & 0xffff) is 5 or 32 or 33 && started.Elapsed < TimeSpan.FromSeconds(1)) { }
            await Task.Delay(10, token).ConfigureAwait(false);
        }
    }

    private async Task ValidateLegacyHashAsync(byte[] raw, CancellationToken token)
    {
        var hashPath = Path.Combine(_rootPath, ManifestHashFileName);
        if (!File.Exists(hashPath)) throw new InvalidDataException("Manifest hash file is missing.");
        if (!HashBytes(raw).Equals((await File.ReadAllTextAsync(hashPath, token)).Trim(), StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Manifest SHA-256 mismatch.");
    }

    private static string HashBytes(byte[] raw) => Convert.ToHexString(SHA256.HashData(raw));
    private static JournalRoot ParseRoot(byte[] raw)
    {
        var root = JsonSerializer.Deserialize<JournalRoot>(raw, ManifestJsonOptions)
            ?? throw new InvalidDataException("Journal root is null.");
        if (root.Format != JournalFormat || root.Files != UpgradeMessage || root.State == null
            || root.State.Checkpoint == null || root.State.Depth is < 0 or > 4096
            || (root.State.Depth == 0) != (root.State.Tail == null) || root.State.UpdatedAtUtc.Kind != DateTimeKind.Utc
            || root.Sha256 != HashBytes(JsonSerializer.SerializeToUtf8Bytes(root.State, ManifestJsonOptions)))
            throw new InvalidDataException("Journal root checksum or state is invalid.");
        return root;
    }

    private sealed class JournalLoadTimings
    {
        public double CheckpointReadMs, DeltaReadMs, HashMs, CheckpointJsonMs, DeltaJsonMs, IndexMs;
        public long MetadataBytes;
        public int MetadataFiles;
    }

    private async Task<byte[]> ReadJournalFileAsync(JournalFile reference, CancellationToken token,
        JournalLoadTimings? timings = null, bool checkpoint = false)
    {
        var path = ResolveJournalFile(reference);
        var started = Stopwatch.GetTimestamp();
        var raw = await File.ReadAllBytesAsync(path, token).ConfigureAwait(false);
        var readMs = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        started = Stopwatch.GetTimestamp();
        var hash = HashBytes(raw);
        if (timings != null)
        {
            if (checkpoint) timings.CheckpointReadMs += readMs; else timings.DeltaReadMs += readMs;
            timings.HashMs += Stopwatch.GetElapsedTime(started).TotalMilliseconds;
            timings.MetadataBytes += raw.Length;
            timings.MetadataFiles++;
        }
        if (!hash.Equals(reference.Sha256, StringComparison.Ordinal))
            throw new InvalidDataException("Journal metadata SHA-256 mismatch.");
        return raw;
    }

    private string ResolveJournalFile(JournalFile reference)
    {
        if (reference == null || reference.Sha256 == null || reference.Sha256.Length != 64
            || !reference.Sha256.All(Uri.IsHexDigit)
            || reference.Path != $"{JournalDirectory}/{reference.Sha256}.json")
            throw new InvalidDataException("Journal reference is invalid or escapes its directory.");
        return ResolveManifestPath(reference.Path);
    }

    private async Task<JournalCache> LoadJournalAsync(JournalRoot root, CancellationToken token)
    {
        var total = Stopwatch.GetTimestamp();
        var timings = new JournalLoadTimings();
        var checkpoint = await ReadJournalFileAsync(root.State.Checkpoint, token, timings, checkpoint: true).ConfigureAwait(false);
        var phase = Stopwatch.GetTimestamp();
        var manifest = JsonSerializer.Deserialize<DatasetManifest>(checkpoint, ManifestJsonOptions)
            ?? throw new InvalidDataException("Journal checkpoint is null.");
        timings.CheckpointJsonMs = Stopwatch.GetElapsedTime(phase).TotalMilliseconds;
        if (manifest.Files == null || manifest.ForexDerivationVersion != null || manifest.RequiredForexCoverageSha256 != null
            || manifest.ForexDerivationProofSha256 != null || string.IsNullOrWhiteSpace(manifest.SchemaVersion))
            throw new InvalidDataException("Invalid or derived journal checkpoint.");
        var index = new Dictionary<string, DatasetFileManifestEntry>(StringComparer.Ordinal);
        phase = Stopwatch.GetTimestamp();
        foreach (var entry in manifest.Files) AddIndex(entry);
        timings.IndexMs += Stopwatch.GetElapsedTime(phase).TotalMilliseconds;
        var stack = new Stack<JournalDelta>();
        var metadata = new List<JournalFile>(root.State.Depth + 1) { root.State.Checkpoint };
        var next = root.State.Tail;
        var visited = new HashSet<string>(StringComparer.Ordinal);
        for (var n = 0; n < root.State.Depth; n++)
        {
            if (next == null || !visited.Add(next.Path)) throw new InvalidDataException("Missing or cyclic journal chain.");
            var deltaBytes = await ReadJournalFileAsync(next, token, timings).ConfigureAwait(false);
            metadata.Add(next);
            phase = Stopwatch.GetTimestamp();
            var delta = JsonSerializer.Deserialize<JournalDelta>(deltaBytes, ManifestJsonOptions)
                ?? throw new InvalidDataException("Journal delta is null.");
            timings.DeltaJsonMs += Stopwatch.GetElapsedTime(phase).TotalMilliseconds;
            if (delta.Entries == null || delta.Entries.Count == 0) throw new InvalidDataException("Empty journal delta.");
            stack.Push(delta); next = delta.Previous;
        }
        if (next != null) throw new InvalidDataException("Journal depth does not match its chain.");
        phase = Stopwatch.GetTimestamp();
        while (stack.TryPop(out var delta))
            foreach (var entry in delta.Entries) { AddIndex(entry); manifest.Files.Add(entry); }
        timings.IndexMs += Stopwatch.GetElapsedTime(phase).TotalMilliseconds;
        manifest.UpdatedAtUtc = root.State.UpdatedAtUtc;
        _logger.LogInformation(new EventId(7301, "DatasetJournalLoad"),
            "Loaded dataset journal Files={FileCount} Depth={JournalDepth} MetadataFiles={MetadataFiles} MetadataBytes={MetadataBytes} TotalMs={TotalMs} CheckpointReadMs={CheckpointReadMs} DeltaReadMs={DeltaReadMs} HashMs={HashMs} CheckpointJsonMs={CheckpointJsonMs} DeltaJsonMs={DeltaJsonMs} IndexMs={IndexMs}.",
            manifest.Files.Count, root.State.Depth, timings.MetadataFiles, timings.MetadataBytes,
            Stopwatch.GetElapsedTime(total).TotalMilliseconds, timings.CheckpointReadMs, timings.DeltaReadMs,
            timings.HashMs, timings.CheckpointJsonMs, timings.DeltaJsonMs, timings.IndexMs);
        return new JournalCache("", root.State, manifest, index, metadata);

        void AddIndex(DatasetFileManifestEntry entry)
        {
            if (entry == null || entry.RowCount <= 0 || entry.SchemaVersion != manifest.SchemaVersion
                || entry.ContentSha256 == null || entry.ContentSha256.Length != 64 || !entry.ContentSha256.All(Uri.IsHexDigit))
                throw new InvalidDataException("Invalid journal file entry.");
            _ = ResolveManifestPath(entry.RelativePath);
            if (!index.TryAdd(entry.RelativePath, entry)) throw new InvalidDataException("Duplicate journal file entry.");
        }
    }

    // The collector may wait for TWS for hours. Traverse the linked deltas while idle,
    // without creating files or holding the cross-process writer lease.
    internal async Task PreloadJournalAsync(CancellationToken token)
    {
        if (!_settings.Enabled || !_settings.UseManifestJournal) return;
        await _gate.WaitAsync(token).ConfigureAwait(false);
        try
        {
            if (_journalCache != null || _preloadedJournal != null) return;
            var head = new FileInfo(Path.Combine(_rootPath, ManifestFileName));
            if (!head.Exists || head.Length > MaximumJournalRootBytes) return;
            var raw = await ReadRootAsync(token).ConfigureAwait(false);
            if (raw == null || !IsJournalRoot(raw)) return;
            var loaded = await LoadJournalAsync(ParseRoot(raw), token).ConfigureAwait(false);
            _preloadedJournal = loaded with { RootHash = HashBytes(raw) };
        }
        finally { _gate.Release(); }
    }

    private async Task<(DatasetManifest Manifest, Dictionary<string, DatasetFileManifestEntry> Index, bool Journal)> LoadForWriteAsync(CancellationToken token)
    {
        var preloaded = _preloadedJournal;
        _preloadedJournal = null;
        if (File.Exists(Path.Combine(_rootPath, "derivation.json")))
            throw new InvalidOperationException("A derived FX dataset is immutable; use a new raw dataset root.");
        var path = Path.Combine(_rootPath, ManifestFileName);
        // Keep the default large legacy path streaming; do not allocate another full JSON DOM per append.
        if (!_settings.UseManifestJournal && File.Exists(path) && new FileInfo(path).Length > MaximumJournalRootBytes)
        {
            _journalCache = null;
            var legacy = await LoadManifestCoreAsync(token).ConfigureAwait(false);
            return (legacy, legacy.Files.ToDictionary(x => x.RelativePath, StringComparer.Ordinal), false);
        }
        var raw = await ReadRootAsync(token).ConfigureAwait(false);
        if (raw != null && IsJournalRoot(raw))
        {
            var root = ParseRoot(raw);
            var hash = HashBytes(raw);
            // Only writer-owned immutable metadata is cached. Public reads/verify reload and verify all metadata.
            if (preloaded?.RootHash == hash)
            {
                // Under the writer lease, check every reference again before trusting the
                // preloaded index. A changed head always takes the full load path.
                await RevalidateJournalAsync(preloaded, token, firstWrite: true).ConfigureAwait(false);
                _journalCache = preloaded;
            }
            else if (_journalCache?.RootHash != hash)
                _journalCache = (await LoadJournalAsync(root, token).ConfigureAwait(false)) with { RootHash = hash };
            return (_journalCache.Manifest, _journalCache.Index, true);
        }
        _journalCache = null;
        if (_settings.UseManifestJournal && raw != null) await ValidateLegacyHashAsync(raw, token).ConfigureAwait(false);
        var manifest = raw == null ? new DatasetManifest { SchemaVersion = _settings.SchemaVersion }
            : JsonSerializer.Deserialize<DatasetManifest>(raw, ManifestJsonOptions) ?? throw new InvalidDataException("Invalid manifest.");
        return (manifest, manifest.Files.ToDictionary(x => x.RelativePath, StringComparer.Ordinal), _settings.UseManifestJournal);
    }

    private async Task CommitJournalAsync(DatasetManifest manifest, List<DatasetFileManifestEntry> entries, CancellationToken token)
    {
        if (_settings.ManifestJournalCheckpointBatches is < 1 or > 4096)
            throw new InvalidOperationException("Invalid manifest checkpoint interval.");
        var state = _journalCache?.State;
        var updated = ToUtc(_clock.UtcNow);
        JournalState next;
        DatasetManifest? checkpoint = null;
        JournalFile published;
        if (state == null || state.Depth + 1 >= _settings.ManifestJournalCheckpointBatches)
        {
            // Both operations only read the writer-owned inventory. A different head
            // requires the full reader before we can even prepare a checkpoint.
            var validation = Task.CompletedTask;
            if (state != null)
            {
                var previous = await ReadRootAsync(token) ?? throw new InvalidDataException("Journal head disappeared.");
                var previousRoot = ParseRoot(previous);
                if (_journalCache!.RootHash == HashBytes(previous))
                {
                    manifest = _journalCache.Manifest;
                    validation = RevalidateJournalAsync(_journalCache, token);
                }
                else manifest = (await LoadJournalAsync(previousRoot, token).ConfigureAwait(false)).Manifest;
            }
            byte[] checkpointBytes;
            var preparationStart = Stopwatch.GetTimestamp();
            double preparationMs;
            try
            {
                token.ThrowIfCancellationRequested();
                checkpoint = new DatasetManifest
                {
                    SchemaVersion = _settings.SchemaVersion,
                    DatasetVersion = manifest.DatasetVersion,
                    UpdatedAtUtc = updated,
                    Files = manifest.Files.Concat(entries).OrderBy(x => x.RelativePath, StringComparer.Ordinal).ToList()
                };
                checkpointBytes = JsonSerializer.SerializeToUtf8Bytes(checkpoint, ManifestJsonOptions);
                preparationMs = Stopwatch.GetElapsedTime(preparationStart).TotalMilliseconds;
                PublicationHook?.Invoke("JournalCheckpointPrepared");
            }
            finally
            {
                // Join all readers even when preparation fails. No checkpoint file or
                // head can be published before every previous SHA-256 has passed.
                await validation.ConfigureAwait(false);
            }
            token.ThrowIfCancellationRequested();
            var writeStart = Stopwatch.GetTimestamp();
            var reference = await WriteImmutableJournalAsync(checkpointBytes, token);
            _logger.LogInformation(new EventId(7304, "DatasetCheckpointPreparation"),
                "Dataset checkpoint Files={FileCount} PrepareMs={PrepareMs} PrepareAndValidationMs={CombinedMs} ImmutableWriteMs={WriteMs}",
                checkpoint.Files.Count, preparationMs, Stopwatch.GetElapsedTime(preparationStart, writeStart).TotalMilliseconds,
                Stopwatch.GetElapsedTime(writeStart).TotalMilliseconds);
            published = reference;
            PublicationHook?.Invoke("JournalCheckpointPublished");
            next = new JournalState(reference, null, 0, updated);
        }
        else
        {
            var reference = await WriteImmutableJournalAsync(JsonSerializer.SerializeToUtf8Bytes(new JournalDelta(state.Tail, entries), ManifestJsonOptions), token);
            published = reference;
            PublicationHook?.Invoke("JournalDeltaPublished");
            next = state with { Tail = reference, Depth = state.Depth + 1, UpdatedAtUtc = updated };
        }
        var head = new JournalRoot(JournalFormat, UpgradeMessage, next,
            HashBytes(JsonSerializer.SerializeToUtf8Bytes(next, ManifestJsonOptions)));
        var raw = JsonSerializer.SerializeToUtf8Bytes(head, ManifestJsonOptions);
        await WriteAtomicAsync(Path.Combine(_rootPath, ManifestFileName), raw, token);
        PublicationHook?.Invoke("ManifestPublished");
        // Cache updates happen only after the single root replacement commits the entire batch.
        if (checkpoint != null)
            _journalCache = new JournalCache(HashBytes(raw), next, checkpoint,
                checkpoint.Files.ToDictionary(x => x.RelativePath, StringComparer.Ordinal), [published]);
        else
        {
            foreach (var entry in entries) { manifest.Files.Add(entry); _journalCache!.Index.Add(entry.RelativePath, entry); }
            manifest.UpdatedAtUtc = updated;
            _journalCache!.Metadata.Add(published);
            _journalCache = _journalCache! with { RootHash = HashBytes(raw), State = next };
        }
        _logger.LogInformation("Committed dataset journal with {FileCount} files, depth {JournalDepth}, checkpoint {CheckpointCreated} and head SHA-256 {HeadHash}.",
            _journalCache.Manifest.Files.Count, next.Depth, checkpoint != null, _journalCache.RootHash);
    }

    private async Task<JournalFile> WriteImmutableJournalAsync(byte[] raw, CancellationToken token)
    {
        var hash = HashBytes(raw);
        var reference = new JournalFile($"{JournalDirectory}/{hash}.json", hash);
        var path = ResolveManifestPath(reference.Path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        if (File.Exists(path)) { _ = await ReadJournalFileAsync(reference, token); return reference; }
        await WriteAtomicAsync(path, raw, token, overwrite: false);
        return reference;
    }

    private static async Task WriteAtomicAsync(string destination, byte[] bytes, CancellationToken token, bool overwrite = true)
    {
        var temporary = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536,
                FileOptions.Asynchronous | FileOptions.WriteThrough))
            { await stream.WriteAsync(bytes, token); await stream.FlushAsync(token); stream.Flush(flushToDisk: true); }
            token.ThrowIfCancellationRequested();
            // Windows can briefly deny replacing a head while a concurrent reader closes its
            // delete-shared handle (or an external scanner holds it). Never fall back to delete/write.
            var replaceStarted = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    if (!overwrite) File.Move(temporary, destination, false);
                    else
                    {
                        try { File.Replace(temporary, destination, null); }
                        catch (FileNotFoundException) { File.Move(temporary, destination, false); } // First head only.
                    }
                    break;
                }
                catch (Exception ex) when (OperatingSystem.IsWindows() && overwrite
                    && ex is IOException or UnauthorizedAccessException
                    && (ex.HResult & 0xffff) is 5 or 32 or 33 && replaceStarted.Elapsed < TimeSpan.FromSeconds(1))
                { await Task.Delay(10, token).ConfigureAwait(false); }
            }
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }

    private async Task<FileStream> AcquireWriterLeaseAsync(CancellationToken token)
    {
        Directory.CreateDirectory(_rootPath);
        var started = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try { return new FileStream(Path.Combine(_rootPath, "_manifest-writer.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (started.Elapsed < TimeSpan.FromSeconds(10)) { await Task.Delay(25, token); }
        }
    }
}
