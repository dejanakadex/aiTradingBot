# Manifest write diagnostic

Run from the repository root:

```powershell
dotnet run --project scripts/ManifestWriteBenchmark/ManifestWriteBenchmark.csproj -c Release -- --counts 1000,25000,250000 --samples 3
dotnet run --project scripts/ManifestWriteBenchmark/ManifestWriteBenchmark.csproj -c Release -- --counts 1000,25000,250000 --samples 3 --mode journal
```

For fresh-store loading of a long journal chain (no writer or Parquet work):

```powershell
dotnet run --project scripts/ManifestWriteBenchmark/ManifestWriteBenchmark.csproj -c Release -- --counts 250000 --samples 3 --mode journal-load --depth 1650
```

`journal-load` accepts a depth of 0–4095 and creates synthetic checkpoint/delta
metadata in a new TestResults directory. It calls production `GetManifestAsync`
with a new store for every observation, checks the inventory/content hash and
unchanged head, and records the `DatasetJournalLoad` phase metrics. There is no
source dataset, broker or DB argument. The number of old inventory entries plus
chain depth is the expected final inventory count. Seed Parquet files do not exist.
The cache is fresh only at the store level: files were just created and Windows
cache is **not** purged. This does not reproduce a machine reboot or certify the
observed 25-second startup stall as fixed. Full checkpoint creation and publication
remain covered separately by `--mode journal`.

For a full checkpoint with a warm writer and 4,095 pending delta references:

```powershell
dotnet run --project scripts/ManifestWriteBenchmark/ManifestWriteBenchmark.csproj -c Release -- --counts 250000 --samples 3 --mode journal-checkpoint --depth 4095
```

This mode seeds depth minus one, performs one preparation append to populate the
writer cache, then times the next real `WriteBatchAsync` including revalidation,
sorting/serialization, durable checkpoint and atomic head publication. The existing
reader independently verifies the resulting inventory and newly written Parquet
hashes outside timing. Each sample restores the same seed head only within the new
synthetic root; it never resets or forces the active collector. Preparation time is
reported separately. Samples deliberately contain different deterministic batches;
compare matching sample inventory hashes across builds. Both the old full-load
and new revalidation diagnostic events are captured. Keep slow/first samples.

Depth is 1–4095 for this mode. This is still a warm OS-cache test on a shared machine,
not reproduction of the observed 51-second runtime stall or a cold-start acceptance.

In write modes the diagnostic calls the existing `ParquetMarketDatasetStore.WriteBatchAsync` and
reads its existing `CollectionTiming` measurements through reflection. It does not
implement another writer, access SQLite/TWS, load a real dataset or launch Web.
Only `--counts` (1–5 distinct values, each 1–250000), `--samples` (1–10),
`--mode legacy|journal|journal-load|journal-checkpoint` (default legacy), and `--depth` (0–4095,
only for journal-load/checkpoint, with checkpoint minimum 1) are accepted. Every invocation creates a fresh directory under
`TestResults/manifest-write-benchmark`; there is no arbitrary output/data path.

A small unreported case warms up the relevant reader/writer. In write modes each inventory size receives
the same three batches of 100 synthetic events. Journal mode additionally reports
the initial legacy conversion and a forced checkpoint as separate `kind` values;
do not include these in the steady-append median or omit their cost from conclusions.
The inventory entries intentionally
reference nonexistent files: **these output directories are not valid replay or
training datasets**. The report captures a verified manifest generation (including
journal checkpoint/delta hashes) and checks its inventory count, not the
existence/integrity of those seeded files. No live prices or reserved N5 data are used.

The report includes timestamps, inventory and manifest size, total write time,
phase timings, allocated bytes, GC collections, and the Infrastructure DLL hash.
Allocation/GC sampling stops before the separate manifest-hash verification.
Output grows with the requested inventory; the default leaves about 144 MB of
synthetic metadata plus small Parquet batches (roughly twice that for journal mode,
which retains both checkpoints). Full generation verification occurs outside timing
but may affect GC/cache behavior in the next sample. Do not compare this warm-cache,
sequential run as though disk/CPU were isolated from the active collector. There
are no performance assertions in CI; its 10/20-entry smoke run checks the executable
and hash/write-result invariants in both modes, not N3 acceptance.

Pair the experiment with the maintained read-only log analyzer:

```powershell
python scripts/analyze-collection-latency.py --log C:/PrivateGit/aiTradingBot/data/eurusd-collection/logs/trading-2026-12-10.log --from 2026-12-09T23:00:00Z --to 2026-12-10T18:30:00Z --output TestResults/new-storage-report.json
```

`storageAttribution` uses phases from the same **slowest flush in each reporting
window**. Its sum/median/share are for those selected observations, not all writes
or global percentiles. Separate histogram maxima must not be added as though they
belonged to one flush. `maxSlowDatabaseMilliseconds` is a separate SQL observation;
it does not imply SQLite was executing inside the Parquet writer.
