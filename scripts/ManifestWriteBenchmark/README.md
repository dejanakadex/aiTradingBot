# Manifest write diagnostic

Run from the repository root:

```powershell
dotnet run --project scripts/ManifestWriteBenchmark/ManifestWriteBenchmark.csproj -c Release -- --counts 1000,25000,250000 --samples 3
```

The diagnostic calls the existing `ParquetMarketDatasetStore.WriteBatchAsync` and
reads its existing `CollectionTiming` measurements through reflection. It does not
implement another writer, access SQLite/TWS, load a real dataset or launch Web.
Only `--counts` (1–5 distinct values, each 1–250000) and `--samples` (1–10) are
accepted. Every invocation creates a fresh directory under
`TestResults/manifest-write-benchmark`; there is no arbitrary output/data path.

A small unreported case warms up JIT/Parquet. Each inventory size then receives
the same three batches of 100 synthetic events. The inventory entries intentionally
reference nonexistent files: **these output directories are not valid replay or
training datasets**. The report verifies the rewritten manifest hash, not the
existence/integrity of those seeded files. No live prices or reserved N5 data are used.

The report includes timestamps, inventory and manifest size, total write time,
phase timings, allocated bytes, GC collections, and the Infrastructure DLL hash.
Allocation/GC sampling stops before the separate manifest-hash verification.
Output grows with the requested inventory; the default leaves about 144 MB of
synthetic metadata plus small Parquet batches. Do not compare this warm-cache,
sequential run as though disk/CPU were isolated from the active collector. There
are no performance assertions in CI; its 10/20-entry smoke run checks the executable
and hash/write-result invariants, not N3 acceptance.

Pair the experiment with the maintained read-only log analyzer:

```powershell
python scripts/analyze-collection-latency.py --log C:/PrivateGit/aiTradingBot/data/eurusd-collection/logs/trading-2026-12-10.log --from 2026-12-09T23:00:00Z --to 2026-12-10T18:30:00Z --output TestResults/new-storage-report.json
```

`storageAttribution` uses phases from the same **slowest flush in each reporting
window**. Its sum/median/share are for those selected observations, not all writes
or global percentiles. Separate histogram maxima must not be added as though they
belonged to one flush. `maxSlowDatabaseMilliseconds` is a separate SQL observation;
it does not imply SQLite was executing inside the Parquet writer.
