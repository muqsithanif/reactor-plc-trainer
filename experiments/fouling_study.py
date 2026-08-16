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

import sys
from pathlib import Path

import numpy as np
import pandas as pd

HERE = Path(__file__).resolve().parent
MHM = Path(r"D:\02_Proyek_Dev\machine-health-monitor")
sys.path.insert(0, str(MHM))

from mhm.detectors import (  # noqa: E402
    EwmaControlChart,
    IsolationForestDetector,
    RollingZScore,
    valid_mask,
)
from mhm.evaluate import _first_sustained, threshold_from_healthy  # noqa: E402

TRAIN_FRACTION = 0.20      # batch komisioning
CONSECUTIVE = 6            # sama seperti studi aslinya
OUT_OF_SPEC = 1.20         # +20 % atas garis dasar = dianggap keluar spesifikasi


def per_batch(df: pd.DataFrame) -> pd.DataFrame:
    """Ringkas tiap batch jadi satu baris.

    Yang diamati adalah hal-hal yang dilihat operator pabrik: berapa lama
    memanaskan, berapa lama mendinginkan, dan berapa arus yang ditarik
    pengaduk. Tidak satupun membaca nilai keausan secara langsung.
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
            # kebenaran dasar, hanya untuk penilaian
            "fouling_wear": float(g["fouling_wear"].iloc[-1]),
            "seal_wear": float(g["seal_wear"].iloc[-1]),
        })
    return pd.DataFrame(rows).set_index("batch")


def features_of(summary: pd.DataFrame) -> pd.DataFrame:
    """Kolom yang dilihat detektor. Nilai keausan sengaja tidak ikut."""
    f = summary[["heat_seconds", "cool_seconds", "batch_seconds", "mean_current"]].copy()
    w = 12
    minp = max(4, w // 3)
    for c in list(f.columns):
        f[f"{c}_mean"] = f[c].rolling(w, min_periods=minp).mean()
        f[f"{c}_std"] = f[c].rolling(w, min_periods=minp).std()
    return f


def onset_batch(summary: pd.DataFrame, train_n: int) -> int | None:
    """Batch pertama saat pemanasan keluar spesifikasi, ditahan enam batch.

    Definisi ini operasional, bukan diambil dari nilai keausan: perencana
    perawatan tidak bisa membaca ketebalan kerak, dia hanya melihat batch
    yang makin lama.
    """
    baseline = summary["heat_seconds"].iloc[:train_n].mean()
    over = (summary["heat_seconds"] > baseline * OUT_OF_SPEC).to_numpy()
    idx = _first_sustained(over, consecutive=CONSECUTIVE)
    return None if idx is None else int(summary.index[idx])


def run_one(name: str, csv: Path, healthy_until: int | None) -> list[dict]:
    """`healthy_until` adalah batch terakhir sebelum servis dihentikan.

    Alarm apa pun sebelum batas itu adalah alarm palsu, karena mesinnya memang
    masih sehat. Setelahnya bukan lagi alarm palsu meski onset resmi belum
    tercapai, karena degradasinya sudah benar-benar berjalan. Versi pertama
    skrip ini menghitung semua yang mendahului onset sebagai alarm palsu dan
    menghasilkan angka 65 %, yang mengukur kebenaran sebagai kesalahan.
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
    print(f"  fouling akhir        : {summary['fouling_wear'].iloc[-1]:.3f}")
    print(f"  pemanasan awal       : {base_heat:.1f} s")
    print(f"  pemanasan akhir      : {end_heat:.1f} s  ({end_heat / base_heat - 1:+.1%})")
    print(f"  keluar spesifikasi   : {'batch ' + str(onset) if onset else 'tidak pernah'}")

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

        # Alarm palsu hanya dihitung selama mesin benar-benar sehat.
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
              f"   alarm palsu {int(healthy_flags.sum()):>3}/{n_healthy:<3} ({fa_rate:.1%})")

    return results


def main() -> None:
    data = HERE / "data"
    rows = []
    # Servis dihentikan setelah batch 150 pada mesin pertama; mesin kedua
    # diservis sepanjang studi dan tidak pernah menua.
    rows += run_one("degrading", data / "degrading.csv", healthy_until=150)
    rows += run_one("serviced (kontrol)", data / "serviced.csv", healthy_until=None)

    out = pd.DataFrame(rows)
    (HERE / "results").mkdir(exist_ok=True)
    out.to_csv(HERE / "results" / "fouling_leaderboard.csv", index=False)
    print(f"\nditulis ke {HERE / 'results' / 'fouling_leaderboard.csv'}")


if __name__ == "__main__":
    main()
