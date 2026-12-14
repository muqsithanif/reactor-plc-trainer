"""Two checks on why the detectors raise false alarms on a healthy reactor.

1. Service pattern. Servicing every 10 batches makes the motor current rise and
   reset. The check repeats the study on reactors serviced before every batch,
   where that pattern is absent.
2. Commissioning length. The check takes the alarm limit from 40 to 200 batches
   and counts false alarms on batches 201 to 400.

    python false_alarm_checks.py --simulator PATH/TO/ReactorSimulator.exe
"""

from __future__ import annotations

import argparse
import subprocess
from pathlib import Path

import numpy as np
import pandas as pd

from fouling_study import (BATCHES, HERE, TRAIN_FRACTION, detectors, features_of, flags_of, per_batch,
                           sustained_runs, threshold_from_healthy)


def load(data: Path, pattern: str) -> list[pd.DataFrame]:
    return [features_of(per_batch(pd.read_csv(p))) for p in sorted(data.glob(pattern))]


def row(check: str, condition: str, name: str, flags: list[np.ndarray]) -> dict:
    share = [100 * f.mean() for f in flags]
    return {"check": check, "condition": condition, "detector": name, "runs": len(flags),
            "flagged_pct_median": round(float(np.median(share)), 1),
            "flagged_pct_mean": round(float(np.mean(share)), 1),
            "runs_with_sustained_alarm": sum(bool(sustained_runs(f)) for f in flags)}


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--simulator", type=Path)
    ap.add_argument("--replicates", type=int, default=30)
    ap.add_argument("--data", type=Path, default=HERE / "data")
    args = ap.parse_args()
    if args.simulator:
        for i in range(1, args.replicates + 1):
            out = args.data / f"every_batch_{i:02d}.csv"
            if not out.exists():
                subprocess.run([str(args.simulator), "--study", str(out), "--batches", str(BATCHES),
                                "--service-every", "1"], check=True, stdout=subprocess.DEVNULL)

    every10, every1 = load(args.data, "serviced_*.csv"), load(args.data, "every_batch_*.csv")
    train = int(BATCHES * TRAIN_FRACTION)
    rows = []
    for k, det in enumerate(detectors()):
        for label, feats in (("service every 10 batches", every10), ("service every batch", every1)):
            rows.append(row("service pattern", label, det.name,
                            [flags_of(detectors()[k], f)[train:] for f in feats]))
    for k, det in enumerate(detectors()):
        for n in (40, 80, 120, 160, 200):
            flags = []
            for f in every10:
                scores = detectors()[k].fit_score(f, train_fraction=n / BATCHES)
                flags.append(scores[200:] >= threshold_from_healthy(scores, healthy_fraction=n / BATCHES))
            rows.append(row("commissioning length", f"{n} batches", det.name, flags))
    table = pd.DataFrame(rows)
    table.to_csv(HERE / "results" / "false_alarm_checks.csv", index=False)
    print(table.to_string(index=False))


if __name__ == "__main__":
    main()
