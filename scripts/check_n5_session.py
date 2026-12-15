"""Cross-check a frozen N5 daylight report bundle. Never opens prices or the broker."""
import argparse
from datetime import datetime, timedelta, timezone
from hashlib import sha256
import json
from pathlib import Path


def require(ok, message):
    if not ok:
        raise ValueError(message)


def digest(path):
    return sha256(path.read_bytes()).hexdigest().upper()


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def utc(value):
    instant = datetime.fromisoformat(value.replace("Z", "+00:00"))
    require(instant.utcoffset() == timedelta(0), "Expected UTC")
    return instant


def daylight(plan, start, end):
    # N5 v6 reserves winter sessions (UTC+1). Do not silently apply this to summer.
    first, split, last = (utc(plan[k]) for k in ("trainingFromUtc", "validationFromUtc", "holdoutFromUtc"))
    require(utc(plan["reservedUtc"]) <= first < split < last and
            first <= start < end <= last and not start < split < end, "Outside training/validation")
    require(start.month in (11, 12, 1, 2) and start.weekday() < 5 and
            start == datetime(start.year, start.month, start.day, 8, tzinfo=timezone.utc) and
            end == start + timedelta(hours=8), "Expected the full winter 09-17 Zagreb session")
    return "training" if start < split else "validation"


def thresholds(minutes, final, expected, missing_rules):
    # 8 hours, 5-second windows, 2-second finalization delay, open weekday.
    require(0 <= minutes <= 480 and expected == 5759 and 0 <= final <= expected and
            missing_rules >= 0, "Invalid 5s session counts")
    return minutes >= 360 and final * 100 >= 95 * expected and missing_rules == 0


def check(folder, plan_path, config_path):
    plan = read(plan_path)
    config = read(config_path)
    require(config["ShortAggregates"]["AllowedLatenessSeconds"] == 2, "Unexpected finalization delay")
    plan_hash, config_hash = digest(plan_path), digest(config_path)
    reports = {}
    for name, version in (("audit", "fx-collection-stream-audit-v1"), ("derived-audit", "fx-collection-stream-audit-v1"),
                          ("derivation", "fx-derivation-v1"), ("review", "fx-dataset-review-v1")):
        data = read(folder / (name + ".json"))
        require(data["configSha256"] == config_hash and data["planSha256"] == plan_hash,
                "Mixed config or reservation in " + name)
        row = reports[name] = data["review"]
        require(row["version"] == version and row["canSendOrders"] is False, "Unexpected report type")
    raw, clean, proof, review = (reports[k] for k in ("audit", "derived-audit", "derivation", "review"))
    start, end = utc(raw["fromUtc"]), utc(raw["toUtc"])
    partition = daylight(plan, start, end)
    require(review["plan"] == plan and proof["instrumentId"] == plan["instrumentId"] and
            proof["configSha256"] == config_hash and proof["planSha256"] == plan_hash and
            all(utc(r["fromUtc"]) == start and utc(r["toUtc"]) == end for r in reports.values()),
            "Inconsistent plan or time range")
    derived = folder / "quotes-derived"
    require(proof == read(derived / "derivation.json") and proof["strictReplayInputVerified"] is True and
            digest(folder / "quotes" / "_manifest.json") == raw["manifestSha256"] == proof["sourceManifestSha256"] and
            digest(derived / "_manifest.json") == clean["manifestSha256"] == proof["outputManifestSha256"] == review["manifestSha256"]
            and digest(derived / "exclusions.jsonl") == proof["ledgerSha256"]
            and digest(derived / "coverage.json") == proof["coverageSha256"], "Manifest or ledger mismatch")
    require(raw["coverage"] == proof["originalCoverage"] == read(folder / "coverage.json") and
            clean["coverage"] == read(derived / "coverage.json") and
            all(a["coverage"]["instrumentId"] == plan["instrumentId"] and
                utc(a["coverage"]["fromUtc"]) == start and utc(a["coverage"]["toUtc"]) == end
                for a in (raw, clean)), "Coverage mismatch")
    require(raw["canonicalSha256"] == proof["sourceCanonicalSha256"] and
            clean["canonicalSha256"].upper() == proof["retainedCanonicalSha256"].upper() == review["canonicalSha256"].upper()
            and raw["eventCount"] == proof["sourceEvents"] == proof["retainedEvents"] + proof["excludedEvents"]
            and clean["eventCount"] == proof["retainedEvents"] == review["eventCount"]
            and clean["rejectedDiagnosticEvents"] == clean["duplicateEvents"] == review["duplicateEvents"] == 0,
            "Unreconciled events")
    day, = review["days"]
    require(utc(day["dayUtc"]).date() == start.date() and day["pairs"] * 2 == clean["eventCount"]
            and day["pairs"] > 0 and day["rulesUnavailablePairs"] <= day["pairs"], "Pair count mismatch")
    counts = []
    for audit in (raw, clean):
        bar, = (i for i in audit["intervals"] if i["intervalSeconds"] == 5)
        counts.append((audit["usableQuoteMinutes"], bar["finalBars"], bar["expectedFinalWindows"]))
    passed = all(thresholds(*c, day["rulesUnavailablePairs"]) for c in counts)
    return dict(sessionStartUtc=raw["fromUtc"], partition=partition, planSha256=plan_hash, configSha256=config_hash,
                derivedManifestSha256=clean["manifestSha256"], sourceManifestSha256=raw["manifestSha256"],
                countsMinutesFinalExpected=counts, featureParity=raw["featureSha256"] == clean["featureSha256"],
                excludedEvents=proof["excludedEvents"], pairs=day["pairs"], unavailableRules=day["rulesUnavailablePairs"],
                daylightThresholdsMet=passed, n5Complete=False, canSendOrders=False,
                scope="Report consistency and daylight thresholds only. Review exclusions, features and actual labels separately.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for key in ("folder", "plan", "config", "output"):
        parser.add_argument("--" + key, type=Path, required=True)
    args = parser.parse_args()
    result = check(args.folder, args.plan, args.config)
    with args.output.open("x", encoding="utf-8") as file:
        json.dump(result, file, indent=2)
        file.write("\n")
    print(json.dumps(result))
    raise SystemExit(0 if result["daylightThresholdsMet"] and result["featureParity"] else 3)
