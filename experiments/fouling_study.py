"""Compare three anomaly detectors on simulated reactor fouling.

Each replicate is a pair of simulated reactors, 400 batches each:

  degrading   serviced every 10 batches up to batch 150, then never again
  serviced    serviced every 10 batches throughout, so it stays healthy

The simulator draws new sensor noise on every run, so the replicates are
independent. The detectors and the alarm threshold come unmodified from
machine-health-monitor.

Scoring rules
-------------
* An alarm is raised at the CONSECUTIVE-th flagged batch in a row. That is the
  first moment an operator could know about it.
* A detection counts only if its run of flagged batches starts after servicing
  has stopped. A run that began earlier started on a healthy machine, so it is
  reported as "in alarm before degradation" and gets no warning time.
* Warning time is the out-of-specification batch minus the batch at which the
  alarm was raised.
* False alarms are measured on the serviced reactor, outside the commissioning
  window that the threshold was taken from.

Usage
-----
    python fouling_study.py --simulator PATH/TO/ReactorSimulator.exe
    python fouling_study.py                # reuse the CSV files in data/
"""

from __future__ import annotations

import argparse
import os
import subprocess
import sys
from pathlib import Path

import numpy as np
import pandas as pd

HERE = Path(__file__).resolve().parent
# machine-health-monitor, cloned next to this repository unless MHM_PATH says otherwise.
MHM = Path(os.environ.get("MHM_PATH", HERE.parents[1] / "machine-health-monitor"))
sys.path.insert(0, str(MHM))

from mhm.detectors import EwmaControlChart, IsolationForestDetector, RollingZScore  # noqa: E402
from mhm.evaluate import threshold_from_healthy  # noqa: E402

BATCHES = 400
SERVICE_EVERY = 10
LAST_SERVICED = 150        # the service due before batch 151 is the first one missed
TRAIN_FRACTION = 0.20      # commissioning window: batches 1 to 80
CONSECUTIVE = 6            # flagged batches in a row before an alarm is raised
OUT_OF_SPEC = 1.20         # heat-up time 20 % above the commissioning mean


def simulate(simulator: Path, data: Path, replicates: int) -> None:
    data.mkdir(parents=True, exist_ok=True)
    for i in range(1, replicates + 1):
        for kind, extra in (("degrading", ["--service-until", str(LAST_SERVICED)]), ("serviced", [])):
            out = data / f"{kind}_{i:02d}.csv"
            if not out.exists():
                subprocess.run([str(simulator), "--study", str(out), "--batches", str(BATCHES),
                                "--service-every", str(SERVICE_EVERY), *extra],
                               check=True, stdout=subprocess.DEVNULL)


def per_batch(df: pd.DataFrame) -> pd.DataFrame:
    """One row per batch, using only quantities an operator can read."""
    rows = []
    for batch, g in df.groupby("batch", sort=True):
        holding = g[(g["rpm"] > 1.0) & (g["steam_pos_pct"] <= 1.0)]
        rows.append({
            "batch": int(batch),
            "heat_seconds": float((g["steam_pos_pct"] > 1.0).sum()),
            "cool_seconds": float((g["cool_pos_pct"] > 1.0).sum()),
            "batch_seconds": float(len(g)),
            "mean_current": float(holding["agit_current_a"].mean()) if len(holding) else np.nan,
        })
    return pd.DataFrame(rows).set_index("batch")


def features_of(summary: pd.DataFrame, window: int = 12) -> pd.DataFrame:
    f = summary.copy()
    for c in summary.columns:
        f[f"{c}_mean"] = summary[c].rolling(window, min_periods=4).mean()
        f[f"{c}_std"] = summary[c].rolling(window, min_periods=4).std()
    return f


def sustained_runs(flags: np.ndarray, consecutive: int = CONSECUTIVE) -> list[tuple[int, int]]:
    """(first, last) positions of every run of at least `consecutive` flags."""
    edges = np.diff(np.concatenate(([0], flags.astype(int), [0])))
    starts, ends = np.flatnonzero(edges == 1), np.flatnonzero(edges == -1) - 1
    return [(int(a), int(b)) for a, b in zip(starts, ends) if b - a + 1 >= consecutive]


def score_flags(flags: np.ndarray, onset: int | None, last_healthy: int) -> dict:
    """Score one degrading run. Position p holds batch p + 1."""
    runs = [(a + 1, b + 1) for a, b in sustained_runs(flags)]
    if any(a <= last_healthy < b for a, b in runs):
        return {"outcome": "in alarm before degradation", "raised_batch": None, "warning_batches": None}
    valid = [a for a, _ in runs if a > last_healthy]
    if not valid or onset is None:
        return {"outcome": "missed", "raised_batch": None, "warning_batches": None}
    raised = valid[0] + CONSECUTIVE - 1
    return {"outcome": "detected", "raised_batch": raised, "warning_batches": onset - raised}


def flags_of(detector, feats: pd.DataFrame) -> np.ndarray:
    scores = detector.fit_score(feats, train_fraction=TRAIN_FRACTION)
    limit = threshold_from_healthy(scores, healthy_fraction=TRAIN_FRACTION)
    return np.where(np.isnan(scores), -np.inf, scores) >= limit


def detectors():
    return [EwmaControlChart(column="mean_current_mean"), RollingZScore(), IsolationForestDetector()]


def study(data: Path) -> pd.DataFrame:
    train = int(BATCHES * TRAIN_FRACTION)
    rows = []
    for path in sorted(data.glob("degrading_*.csv")):
        rep = path.stem.split("_")[1]
        worn = per_batch(pd.read_csv(path))
        healthy = per_batch(pd.read_csv(data / f"serviced_{rep}.csv"))

        slow = (worn["heat_seconds"] > OUT_OF_SPEC * worn["heat_seconds"].iloc[:train].mean()).to_numpy()
        runs = sustained_runs(slow)
        onset = runs[0][0] + 1 if runs else None

        for det in detectors():
            result = score_flags(flags_of(det, features_of(worn)), onset, LAST_SERVICED)
            after = flags_of(det, features_of(healthy))[train:]
            rows.append({
                "replicate": int(rep), "detector": det.name, "out_of_spec_batch": onset, **result,
                "healthy_flagged_share": float(after.mean()),
                "healthy_sustained_alarms": len(sustained_runs(after)),
            })
    return pd.DataFrame(rows)


def summarise(runs: pd.DataFrame) -> pd.DataFrame:
    out = []
    for name, g in runs.groupby("detector", sort=False):
        w = g["warning_batches"].dropna().astype(float)
        flagged = 100 * g["healthy_flagged_share"]
        out.append({
            "detector": name,
            "replicates": len(g),
            "detected": int((g["outcome"] == "detected").sum()),
            "in_alarm_before_degradation": int((g["outcome"] == "in alarm before degradation").sum()),
            "missed": int((g["outcome"] == "missed").sum()),
            "warning_median": w.median(), "warning_min": w.min(), "warning_max": w.max(),
            "healthy_flagged_pct_median": round(flagged.median(), 1),
            "healthy_flagged_pct_min": round(flagged.min(), 1),
            "healthy_flagged_pct_max": round(flagged.max(), 1),
            "healthy_runs_with_sustained_alarm": int((g["healthy_sustained_alarms"] > 0).sum()),
            "healthy_sustained_alarms_mean": round(g["healthy_sustained_alarms"].mean(), 2),
        })
    return pd.DataFrame(out)


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--simulator", type=Path, help="ReactorSimulator.exe, to generate missing runs")
    ap.add_argument("--replicates", type=int, default=30)
    ap.add_argument("--data", type=Path, default=HERE / "data")
    args = ap.parse_args()
    if args.simulator:
        simulate(args.simulator, args.data, args.replicates)
    if not any(args.data.glob("degrading_*.csv")):
        ap.error(f"no runs in {args.data}; pass --simulator to generate them")

    runs = study(args.data)
    table = summarise(runs)
    (HERE / "results").mkdir(exist_ok=True)
    runs.to_csv(HERE / "results" / "fouling_runs.csv", index=False)
    table.to_csv(HERE / "results" / "fouling_summary.csv", index=False)
    first = runs.drop_duplicates("replicate")["out_of_spec_batch"]
    print(f"out of specification: median batch {first.median():.0f}, range {first.min()} to {first.max()}")
    print(table.T.to_string(header=False))


if __name__ == "__main__":
    main()
