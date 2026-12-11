# Incremental dataset manifest

This is an **opt-in storage implementation**, not an N3 acceptance result.
The EUR/USD collector was explicitly migrated on 10 December 2026 at 22:42 Zagreb;
see the [controlled activation record](N3_COLLECTION_LATENCY.md#kontrolirano-uključivanje--10122026).
`DatasetStorage:UseManifestJournal` still defaults to `false` in the project; the
dedicated runtime profile enables it with a checkpoint interval of 4096 batches.
The raw dataset schema, source/receipt timestamps, Parquet serialization, replay
engine, model approvals and trading settings are unchanged.

## Format and commit boundary

The first successful append with opt-in converts a legacy manifest into a verified
immutable checkpoint. Existing Parquet files and manifest entries are retained.
Conversion verifies the old manifest checksum; it does not reread every old Parquet
file. Full dataset verification and snapshot copy still validate physical hashes.
`_manifest.json` then contains the small `market-manifest-journal-v1` head: checkpoint
reference, latest delta reference, chain depth, UTC update time and state SHA-256.
Each immutable `_manifest-journal/<SHA256>.json` contains either an ordinary full
manifest checkpoint or a delta of new file entries with its predecessor reference.
The path must match the hash and remain within that directory.

Parquet and metadata are flushed before a same-directory atomic head replacement
commits the **whole batch**. No delete-and-rewrite fallback is used. Windows sharing
or transient access errors on replacement are retried for at most one second;
failure leaves the previous head intact. Existing heads use `File.Replace`; only
the first head uses a non-overwriting move. Reads open the file directly rather
than trusting `File.Exists`, which can return false on Windows sharing errors.
Transient read failures are retried; a missing head with journal metadata is an
integrity failure, never a successful empty dataset. Current writers also hold an exclusive
`_manifest-writer.lock` handle across reading, writing and publication (10-second
bounded acquisition). This coordinates current binaries, not older writers which
do not participate in this protocol; never mix writer versions on a root.

`ManifestJournalCheckpointBatches` defaults to 4096 and accepts 1–4096. Checkpoint
creation revalidates the committed chain before publishing a new full inventory.
This is still an O(inventory) operation and can pause writes. Cold writer startup
also loads the checkpoint/chain. Ordinary appends use a private path index and the
small head; they do not read, sort and rewrite the entire inventory. The index
retains O(inventory) memory. Published immutable metadata is trusted by the warm
writer until checkpoint/reload; public reads, capture and verification independently
rehash it. This is corruption detection, not a signature against a hostile writer.
Each commit logs file count, chain depth, checkpoint creation and the head hash;
existing collection phase timings remain available for latency attribution.

### Cold-load diagnostics (deployed 11 December)

Development adds `DatasetJournalLoad` (event 7301), emitted after a successful
full load: inventory/depth/metadata byte counts and elapsed checkpoint read,
delta reads, SHA-256, checkpoint JSON, delta JSON and path/index validation.
It emits no prices, account data or credentials and does not add a per-delta log.
The total includes small unclassified work; phase sums are not a global percentile.
Failures still propagate rather than being logged as successful loads.

An experimental bounded synchronous delta reader was not retained: the synthetic
case looked faster but alternating old/new reads of pinned real metadata did not
confirm the benefit. The final implementation keeps asynchronous file reads and
the existing SHA-256/structural/path checks. No format, checkpoint interval,
publication boundary, source timestamp or acceptance threshold changes.

Synthetic long-chain measurements use the existing diagnostic's new
`--mode journal-load --depth 1650` mode. Fresh store instances do not imply a cold
OS/disk cache, and a faster warm-file experiment does not establish that the real
25.29 s first flush after reboot is resolved. The separately authorized rollout
on 11 December at 11:02 Zagreb deployed the tested `03aefa0` diagnostics, preserving
all runtime settings, the 4096 interval and N5 reservations. The first warmed-file
load measured 1,144.63 ms; backup/hash reads preceded it, so it is not a cold-OS
measurement. N3 remains open, including a real 4096-batch checkpoint and
representative restart/daytime observations. See the
[rollout evidence](evidence/n3-diagnostics-rollout-2026-12-11.json).

Old checkpoints/deltas and crash leftovers are **not automatically deleted**:
readers may have pinned an older head. Disk usage therefore grows. Safe retention
and explicit offline pruning are deferred. Do not manually delete journal files
from an active dataset. Atomic replacement and `Flush(true)` are tested at logical
publication boundaries; sudden power loss, filesystem corruption and directory
durability are not certified by these tests.

## Recovery and compatibility

- An exact retried batch whose Parquet file exists without a committed entry is
  adopted only after deserialization and full canonical-record hash equality.
  A committed retry verifies the physical file hash before skipping it. Cache
  state is discarded after failure, including a failure just after head commit.
- There is no automatic scan that invents missing events or imports arbitrary
  orphan files. Recovery requires the exact batch to be retried. Queued events
  lost during a process/OS crash still require honest coverage evidence; this is
  not a persistent input queue or tick backfill mechanism.
- If a head is absent while journal metadata exists, writes fail closed. This
  includes interruption of the very first journal initialization after metadata
  publication but before any head existed. Preserve those files and explicitly
  recover from a known committed backup or use a new root; automatic guessing is
  unsafe. Legacy-to-journal conversion retains the previous legacy head until
  the new head is committed, so that migration remains retryable.
- Default settings continue writing legacy format for legacy roots. An existing
  journal root is automatically recognized even with opt-in disabled; setting it
  back to false is **not a rollback**. Derived FX datasets remain immutable.
- Old readers deliberately fail on the non-array `files` marker in a journal
  head instead of silently consuming an empty or stale inventory. An old
  `_manifest.sha256` can remain after conversion but is not the journal authority;
  head checksum and referenced immutable hashes are authoritative.
- `CaptureManifestAsync` pins one committed generation and exports ordinary
  legacy manifest bytes. `GetManifestAsync`, batch reads and `VerifyAsync` support
  both formats. ModelOps `fx-snapshot` uses capture and still exports legacy
  `_manifest.json`/SHA-256 plus source provenance. Previously exported snapshots
  and derived coverage bindings are unchanged. Legacy capture still rejects a
  manifest/hash race, requiring a new capture attempt.
- Replay input hashes include file inventory/provenance. With identical batch
  partitions, journal and compact legacy manifests yield identical input/output
  hashes. Changing partitions changes provenance hashes even for identical events;
  canonical signals, fills, exits and costs must still match. No replay identity
  or leakage/quality/cost rule is relaxed to hide this distinction.

## Offline verification and deployment boundary

Checkpoint revalidation uses the writer's private, previously verified generation
only when its exact head hash still matches. Every referenced checkpoint/delta is
reopened and SHA-256 checked, with at most 16 concurrent readers and bounded pooled
buffers. Only then can that identical inventory be reused without reparsing/indexing
it. A different head uses the full reader. Missing/corrupt metadata or cancellation
prevents publication; all readers are joined before releasing the writer. Cache and
reference updates happen only after atomic head publication. Public capture/read/verify
still reload the complete chain, and cold startup still uses the original reader.

`DatasetJournalValidation` (7302) records elapsed validation time, metadata count/bytes,
concurrency limit and slowest file read+hash. Concurrent durations are not summed as
wall time. The existing `DatasetJournalLoad` event remains for full loads. Neither
the format, 4,096 interval, write-through/flush behavior nor N5 inputs change.

Use the existing procedure, with no broker or operational database:

```powershell
./scripts/verify-review-checks.ps1 -Scope Strategy
dotnet test TradingBot.Tests/TradingBot.Tests.csproj -c Release --no-build --no-restore
dotnet run --project scripts/ManifestWriteBenchmark/ManifestWriteBenchmark.csproj -c Release -- --counts 1000,25000,250000 --samples 3 --mode journal
```

`ParquetManifestJournalTests` covers migration, publication interruption/retry,
cancellation, independent writers/concurrent capture, corrupted/missing metadata,
path/depth rejection, corrupted committed/orphan Parquet, pinned old generations,
stock/FX reads, snapshot export and exact synthetic FX replay parity. Existing stock
canonical feature round-trip tests run in both modes. These do not replace a real
collection acceptance session or confirm any broker execution or profitability.

Before a separate authorized deployment: preserve the runtime configuration and
data, coordinate the recovery watcher with a controlled collector stop, publish a
journal-capable reader/writer, and explicitly opt in only for the intended raw
collection root. Never convert a reserved snapshot, derived dataset or holdout.
Allow time/memory for the initial conversion and confirm logical manifest and
Parquet integrity. Use the existing snapshot exporter for legacy consumers.
Then measure a representative N3 session for at least 60 minutes with the original
thresholds, including checkpoint/startup pauses and separate SQLite timings.
Keep read-only/AnalysisOnly guards and N5 reservations intact. The optimization
does not by itself resolve SQLite outliers, close N3/N5/FX-12, or authorize orders.
