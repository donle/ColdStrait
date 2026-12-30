"""Create a portable CSV from the opt-in Unity player benchmarks.

    python3 AgentScripts/benchmark_report.py Logs/Run*.log > results.csv

Only emit named metrics. Ignore stack traces and filesystem locations.
"""
import argparse
import csv
import re
import sys
from pathlib import Path


FIELDS = """run system gpu api ramMiB pixels quality cap sync version result
seconds n fps low1 worst1s p50ms p95ms p99ms maxms over16ms units buildings revenue new
shotsMax firingFrames scale zoom samples main95ms render95ms gpu95ms
allocatedMiB gc0 created reused mainAllocatedMiB maxWithGCms maxWithSpawnms
worstAtSec worstTicks worstGC worstCreated worstReused p999ms missed streak resized sim95ms scene95ms hud95ms orders orderMs orderFrameMs hudPeakMs hudPeakAtSec scanHudMs scanFrameMs hudNotice maxFrameSim maxFrameScene maxFrameHud mainPeakMs renderPeakMs gpuPeakMs simPeakMs scenePeakMs restoreMs firstShotAt volleyFrameMs volleyCameraMs sector unfocused developments sites workers ships embarked troops""".split()
DISPATCH = "run dispatch number side seconds commanded costMs frameMs ticks simMs sceneMs hudMs".split()
INTERVAL = ("run interval at ms afterOrders beforeCamera afterCamera end input "
            "orderMs simMs sceneMs hudMs shots zoom focused").split()

WINDOW = ("run window second n elapsedMs fps missed maxMs gaps gapMeanMs gapMaxMs "
          "gapMissed simMeanMs sceneMeanMs background scale reduced").split()


def fields(line):
    pattern = r"(\w+)=([^\n]+?)(?=\s+\w+=|\s*$)"
    return dict(re.findall(pattern, line))


def summary(path, orders=None, intervals=None, windows=None):
    commands, stages, buckets = [], [], []
    header, trial, rows = {}, {}, []
    finished = False
    with path.open(encoding="utf-8", errors="replace") as source:
        for line in source:
            if not line.startswith("STRAIT "):
                continue
            if line.startswith("STRAIT system="):
                if header:
                    raise ValueError(f"{path.name} contains multiple sessions")
                header = fields(line)
                header["run"] = path.stem
            elif line.startswith("STRAIT developments="):
                meta=fields(line)
                if (not header or trial or "developments" in header or set(meta)!={"developments","sites","workers"}
                        or not re.fullmatch(r"[0-9]+/[0-9]+",meta["sites"])
                        or int(meta["developments"])<=0 or int(meta["workers"])<=0):
                    raise ValueError("Unexpected industry setup in " + path.name)
                header.update(meta)
            elif line.startswith("STRAIT sampling="):
                if trial:
                    raise ValueError("Incomplete preceding sample in " + path.name)
                trial = fields(line)
            elif line.startswith("STRAIT fleet="):
                meta = fields(line)
                if (not trial or trial["sampling"] != meta.get("fleet") or "ships" in trial
                        or set(meta) != {"fleet", "ships", "embarked", "troops"}
                        or not re.fullmatch(r"[0-9]+/[0-9]+", meta["troops"])
                        or not 0 <= int(meta["ships"]) + int(meta["embarked"]) <= sum(map(int, meta["troops"].split("/")))):
                    raise ValueError("Invalid fleet sample in " + path.name)
                trial.update(meta)
            elif line.startswith("STRAIT window="):
                record = fields(line)
                if (not trial or record["window"] != trial["sampling"]
                        or set(record) != set(WINDOW[1:])
                        or (buckets and int(record["second"]) <= int(buckets[-1]["second"]))
                        or not 0 <= int(record["gapMissed"]) <= int(record["gaps"]) <= int(record["n"])
                        or not 0 <= int(record["background"]) <= int(record["n"])
                        or not 0 <= int(record["missed"]) <= int(record["n"])
                        or float(record["gapMaxMs"]) > float(record["maxMs"]) + .002
                        or abs(float(record["elapsedMs"]) * float(record["fps"])/1000 - int(record["n"])) > .05):
                    raise ValueError("Invalid timeline in " + path.name)
                buckets.append({"run": path.stem, **record})
            elif line.startswith("STRAIT interval="):
                record = fields(line)
                record.setdefault("focused", "unavailable")
                if (not trial or record["interval"] != trial["sampling"]
                        or not float(record["ms"]) > 0
                        or set(record) != set(INTERVAL[1:])
                        or any(not -1 <= float(record[k]) <= float(record["ms"]) + .002
                               for k in ("afterOrders", "beforeCamera", "afterCamera", "end", "input"))
                        or stages and float(record["at"]) < float(stages[-1]["at"])):
                    raise ValueError("Invalid frame breakdown in " + path.name)
                stages.append({"run": path.stem, **record})
            elif line.startswith("STRAIT dispatch="):
                record = fields(line)
                if (not trial or record["dispatch"] != trial["sampling"]
                        or int(record["number"]) != len(commands) + 1
                        or int(record["side"]) != len(commands) % 2
                        or not 0 < int(record["commanded"]) <= 144
                        or not 0 < float(record["costMs"]) <= float(record["frameMs"]) + 0.002):
                    raise ValueError("Invalid dispatch sample in " + path.name)
                commands.append({"run": path.stem, **record})
            elif line.startswith(("STRAIT trace=", "STRAIT timings=", "STRAIT result=")):
                values = fields(line)
                if not trial or next(iter(values.values())) != trial.get("sampling"):
                    raise ValueError("Out-of-order sample in " + path.name)
                trial.update(values)
                if "result" not in trial:
                    continue
                row = {**header, **trial}
                if "developments" in row and row["result"]!="industry":
                    raise ValueError("Industry metadata on another workload in " + path.name)
                if row.get("sector")=="Reach" and row["result"]=="industry":
                    if (row.get("developments"),row.get("sites"),row.get("workers"))!=("20","72/72","40"):
                        raise ValueError("Incomplete Reach industry in " + path.name)
                if row.get("sector") == "Tide":
                    if row.get("result") == "industry" and (row.get("developments"), row.get("sites"), row.get("workers")) != ("19", "72/72", "38"):
                        raise ValueError("Incomplete Tide industry in " + path.name)
                    population = {"tide": "49/49", "chart": "89/89"}.get(row["result"], "144/144")
                    if row.get("troops") != population or row.get("embarked") != "12" or int(row.get("ships", 0)) < 4:
                        raise ValueError("Missing initial sea or land units in " + path.name)
                if row.get("resolution") != row.get("pixels") or int(row.get("resized", 0)):
                    raise ValueError("Display resized during " + path.name + " / " + row["result"])
                if (not header or not row.get("samples") or "trace" not in row
                        or not 0 < float(row["low1"]) <= float(row["fps"]) + .1
                        or float(row["p99ms"]) < float(row["p95ms"])
                        or abs(float(row["seconds"]) * float(row["fps"]) - int(row["n"])) > 5):
                    raise ValueError("Metric validation failed in " + path.name)
                if "unfocused" in row and not 0 <= int(row["unfocused"]) <= int(row["n"]):
                    raise ValueError("Invalid focus sample count in " + path.name)
                if "missed" in row:
                    misses, n = int(row["missed"]), int(row["n"])
                    if (not 0 <= int(row["streak"]) <= misses <= n
                            or abs(misses * 100 / n - float(row["over16ms"].rstrip("%"))) > .006
                            or not float(row["p99ms"]) <= float(row["p999ms"]) <= float(row["maxms"])):
                        raise ValueError("Frame count validation failed in " + path.name)
                if commands or "simPeakMs" in row:
                    if len(commands) != int(row["orders"]):
                        raise ValueError("Missing dispatch sample in " + path.name)
                    for metric, name in (("orderFrameMs", "frameMs"), ("orderMs", "costMs")):
                        if float(row[metric]) != max((float(r[name]) for r in commands), default=0):
                            raise ValueError("Dispatch peak differs in " + path.name)
                if stages or "firstShotAt" in row:
                    needed = max(1, min(24, int(row["missed"])))
                    if (not needed <= len(stages) <= needed + (int(row["missed"]) > 24)
                            or max(float(g["ms"]) for g in stages) != float(row["maxms"])
                            or float(stages[-1]["at"]) > float(row["seconds"]) + .01):
                        raise ValueError("Frame breakdown is incomplete in " + path.name)
                    if intervals is not None:
                        intervals.extend(stages)
                    stages = []
                if buckets:
                    if (sum(int(b["n"]) for b in buckets) != int(row["n"])
                            or sum(int(b["missed"]) for b in buckets) != int(row["missed"])
                            or sum(int(b["background"]) for b in buckets) != int(row["unfocused"])
                            or max(float(b["maxMs"]) for b in buckets) != float(row["maxms"])
                            or abs(sum(float(b["elapsedMs"]) for b in buckets) - 1000*float(row["seconds"])) > 6):
                        raise ValueError("Inconsistent timeline in " + path.name)
                    if windows is not None:
                        windows.extend(buckets)
                    buckets = []
                if orders is not None:
                    orders.extend(commands)
                commands = []
                rows.append({name: row.get(name, "") for name in FIELDS})
                trial = {}
            elif line.startswith("STRAIT completed"):
                finished = True
            else:
                raise ValueError("Aborted run in " + path.name)
    names = [row["result"] for row in rows]
    if names not in (["west"], ["match"], ["soak"], ["delta"], ["estuary"], ["reach"], ["tide"], ["chart"], ["march"], ["redirect"], ["mass"], ["industry"], ["pass", "harbour", "island"]) or not finished or trial:
        raise ValueError("Incomplete run in " + path.name)
    return rows


def main():
    parser = argparse.ArgumentParser(description="Collect Cold Strait frame statistics")
    parser.add_argument("reports", type=Path, nargs="+")
    parser.add_argument("--orders", type=Path, help="Also export a row per timed army order")
    parser.add_argument("--intervals", type=Path, help="Export slow intervals or the longest interval of a run with no misses")
    parser.add_argument("--windows", type=Path, help="Export the second-by-second frame and pacing statistics")
    args = parser.parse_args()
    orders, intervals, windows = [], [], []
    rows = [r for path in args.reports for r in summary(path, orders, intervals, windows)]
    for path, columns, records in ((args.orders, DISPATCH, orders), (args.intervals, INTERVAL, intervals),
                                    (args.windows, WINDOW, windows)):
        if not path:
            continue
        if not records:
            raise ValueError("No measurements found for " + str(path))
        with path.open("w", encoding="utf8", newline="") as dst:
            data = csv.DictWriter(dst, fieldnames=columns, lineterminator="\n")
            data.writeheader()
            data.writerows(records)
    writer = csv.DictWriter(sys.stdout, fieldnames=FIELDS, lineterminator="\n")
    writer.writeheader()
    writer.writerows(rows)


if __name__ == "__main__":
    main()
