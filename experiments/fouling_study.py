"""Does a detector built for rotating machinery catch reactor fouling?

The reactor models heat-exchanger fouling and agitator seal wear as linear
functions of batch count. The `machine-health-monitor` project models bearing
degradation as an exponential curve with a knee, and its detectors were tuned
against that. The two models were written separately, months apart, with no
knowledge of each other.

That makes this an out-of-distribution test rather than a rehearsal. If the
EWMA control chart still wins here, the earlier result was about the method
and not about the simulation it was measured on.

What is reused from machine-health-monitor:
  * the three detectors, unmodified
  * `threshold_from_healthy`, so the alarm limit still comes from the
    commissioning window only
  * `_first_sustained`, so a single sample over the line is still not an alarm

Lead time is computed here in batches rather than hours, because a batch
process has no meaningful fixed sampling interval.
"""

from __future__ import annotations

import os
import sys
from pathlib import Path

import numpy as np
import pandas as pd

HERE = Path(__file__).resolve().parent
# machine-health-monitor, cloned next to this repository unless MHM_PATH says otherwise.
MHM = Path(os.environ.get("MHM_PATH", HERE.parents[1] / "machine-health-monitor"))
sys.path.insert(0, str(MHM))

from mhm.detectors import (  # noqa: E402
    EwmaControlChart,
    IsolationForestDetector,
    RollingZScore,
    valid_mask,
)
from mhm.evaluate import _first_sustained, threshold_from_healthy  # noqa: E402

TRAIN_FRACTION = 0.20      # commissioning batches
CONSECUTIVE = 6            # same as the original study
OUT_OF_SPEC = 1.20         # +20% over baseline counts as out of spec


def per_batch(df: pd.DataFrame) -> pd.DataFrame:
    """Summarise each batch as one row.

    The observations are what a plant operator sees: how long heating takes,
    how long cooling takes, and how much current the agitator draws. None of
    them reads the wear value directly.
    """
    rows = []
    for batch, g in df.groupby("batch", sort=True):
        heating = g[g["steam_pos_pct"] > 1.0]
        cooling = g[g["cool_pos_pct"] > 1.0]
        holding = g[(g["rpm"] > 1.0) & (g["steam_pos_pct"] <= 1.0)]

        rows.append({
            "batch": int(batch),
            "heat_seconds": float(len(heating)),
            "cool_seconds": float(len(cooling)),
            "batch_seconds": float(len(g)),
            "mean_current": float(holding["agit_current_a"].mean()) if len(holding) else np.nan,
            "peak_temp": float(g["temp_c"].max()),
            "peak_press": float(g["press_bar"].max()),
            # ground truth, used only for scoring
            "fouling_wear": float(g["fouling_wear"].iloc[-1]),
            "seal_wear": float(g["seal_wear"].iloc[-1]),
        })
    return pd.DataFrame(rows).set_index("batch")


def features_of(summary: pd.DataFrame) -> pd.DataFrame:
    """Columns the detectors see. The wear values are deliberately left out."""
    f = summary[["heat_seconds", "cool_seconds", "batch_seconds", "mean_current"]].copy()
    w = 12
    minp = max(4, w // 3)
    for c in list(f.columns):
        f[f"{c}_mean"] = f[c].rolling(w, min_periods=minp).mean()
        f[f"{c}_std"] = f[c].rolling(w, min_periods=minp).std()
    return f


def onset_batch(summary: pd.DataFrame, train_n: int) -> int | None:
    """First batch where heat-up stays out of spec for six batches.

    The definition is operational rather than taken from the wear value: a
    maintenance planner cannot measure scale thickness, only batches that
    keep getting slower.
    """
    baseline = summary["heat_seconds"].iloc[:train_n].mean()
    over = (summary["heat_seconds"] > baseline * OUT_OF_SPEC).to_numpy()
    idx = _first_sustained(over, consecutive=CONSECUTIVE)
    return None if idx is None else int(summary.index[idx])


def run_one(name: str, csv: Path, healthy_until: int | None) -> list[dict]:
    """`healthy_until` is the last batch before servicing stops.

    Any alarm before that point is false, because the machine really is
    healthy. After it, an alarm is no longer false even if the formal onset
    has not been reached, because degradation is genuinely under way. The
    first version of this script counted everything before onset as a false
    alarm and reported 65%, which scored correct detections as mistakes.
    """
    raw = pd.read_csv(csv)
    summary = per_batch(raw)
    feats = features_of(summary)
    train_n = int(len(summary) * TRAIN_FRACTION)

    onset = onset_batch(summary, train_n) if healthy_until is not None else None
    base_heat = summary["heat_seconds"].iloc[:train_n].mean()
    end_heat = summary["heat_seconds"].iloc[-10:].mean()

    print(f"\n=== {name} ===")
    print(f"  batch                : {len(summary)}")
    print(f"  final fouling        : {summary['fouling_wear'].iloc[-1]:.3f}")
    print(f"  heat-up at start     : {base_heat:.1f} s")
    print(f"  heat-up at end       : {end_heat:.1f} s  ({end_heat / base_heat - 1:+.1%})")
    print(f"  out of spec          : {'batch ' + str(onset) if onset else 'never'}")

    detectors = [
        EwmaControlChart(column="mean_current_mean"),
        RollingZScore(),
        IsolationForestDetector(),
    ]

    results = []
    for d in detectors:
        scores = d.fit_score(feats, train_fraction=TRAIN_FRACTION)
        threshold = threshold_from_healthy(scores, healthy_fraction=TRAIN_FRACTION)

        scored = ~np.isnan(scores)
        flags = np.zeros(len(scores), dtype=bool)
        flags[scored] = scores[scored] >= threshold
        first = _first_sustained(flags, consecutive=CONSECUTIVE)

        alarm_batch = int(summary.index[first]) if first is not None else None
        lead = (onset - alarm_batch) if (onset and alarm_batch) else None

        # False alarms only count while the machine is genuinely healthy.
        healthy_end = len(summary) if healthy_until is None else int(
            np.searchsorted(summary.index, healthy_until))
        healthy_flags = flags[:healthy_end] & scored[:healthy_end]
        n_healthy = int(scored[:healthy_end].sum())
        fa_rate = (int(healthy_flags.sum()) / n_healthy) if n_healthy else 0.0

        results.append({
            "machine": name,
            "detector": d.name,
            "alarm_batch": alarm_batch,
            "onset_batch": onset,
            "lead_batches": lead,
            "false_alarms_healthy": int(healthy_flags.sum()),
            "healthy_batches_scored": n_healthy,
            "false_alarm_rate": fa_rate,
        })
        lead_txt = f"{lead:+d}" if lead is not None else "  -"
        print(f"  {d.name:<22} alarm @ {str(alarm_batch):>5}   lead {lead_txt:>5} batch"
              f"   false alarms {int(healthy_flags.sum()):>3}/{n_healthy:<3} ({fa_rate:.1%})")

    return results


def main() -> None:
    data = HERE / "data"
    rows = []
    # Servicing stops after batch 150 on the first machine; the second is
    # serviced throughout the study and never ages.
    rows += run_one("degrading", data / "degrading.csv", healthy_until=150)
    rows += run_one("serviced (control)", data / "serviced.csv", healthy_until=None)

    out = pd.DataFrame(rows)
    (HERE / "results").mkdir(exist_ok=True)
    out.to_csv(HERE / "results" / "fouling_leaderboard.csv", index=False)
    print(f"\nwritten to {HERE / 'results' / 'fouling_leaderboard.csv'}")


if __name__ == "__main__":
    main()
