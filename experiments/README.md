# Fouling detection study

This study tests three anomaly detectors from [machine-health-monitor](https://github.com/muqsithanif/machine-health-monitor) on a process they were not developed for: fouling of the heat exchanger in the simulated batch reactor.

## Method

Two simulated reactors run 400 batches each.

| Reactor | Servicing | Purpose |
|---|---|---|
| Degrading | Every 10 batches up to batch 150, then none | Detection and warning time |
| Serviced | Every 10 batches throughout | False alarms |

The simulator draws new sensor noise on every run. The pair was simulated **30 times**.

Each batch is described by four quantities that an operator can read: heat-up time, cool-down time, total batch time and mean agitator current. The wear values in the model are never given to the detectors. The detectors and the rule for the alarm limit are used unmodified.

**Rules**

- The first 80 batches are the commissioning window. The detectors are fitted and the alarm limits are set on it.
- An alarm is raised by the sixth flagged batch in a row.
- A detection counts only if its flagged batches start after servicing has stopped.
- The process is out of specification when the heat-up time stays more than 20 % above its commissioning mean for six batches. This happened at batch 278 (median; range 266 to 290).
- The warning time runs from the alarm to that batch.
- False alarms are measured on batches 81 to 400 of the serviced reactor.

## Results

| Detector | Detected | Warning time, median (range) | Healthy batches flagged, median (range) | Healthy runs with a sustained alarm |
|---|---:|---:|---:|---:|
| EWMA control chart | 23 of 30 | 118 batches (106 to 127) | 8.9 % (0 to 38.1 %) | 28 of 30 |
| Rolling z-score | 29 of 30 | 120 batches (106 to 130) | 5.2 % (0 to 21.2 %) | 15 of 30 |
| Isolation Forest | 30 of 30 | 104 batches (23 to 126) | 0.3 % (0 to 10.6 %) | 2 of 30 |

No fault was missed. In the runs not counted as detected, the detector was already in alarm before degradation began: seven runs for the EWMA chart and one for the z-score.

There is a trade-off. Isolation Forest raised the fewest false alarms, but it warned later and once only 23 batches ahead. The EWMA chart and the z-score warned about 15 batches earlier and more consistently, at the cost of more false alarms.

## Why the EWMA chart raises false alarms here

An earlier version of this page blamed the regular servicing, which makes the motor current rise and reset every ten batches. Two further checks were made.

**Service pattern.** With servicing before every batch, the rise-and-reset pattern is absent. The EWMA chart still flagged a median of 15.3 % of healthy batches, against 8.9 % with servicing every ten batches. The service pattern is therefore not needed to explain the false alarms.

**Commissioning length.** The alarm limit was set on commissioning windows of different lengths, and false alarms were counted on batches 201 to 400.

| Commissioning window | EWMA control chart | Rolling z-score | Isolation Forest |
|---:|---:|---:|---:|
| 40 batches | 25.2 % | 20.5 % | 0.0 % |
| 80 batches | 9.0 % | 5.0 % | 0.5 % |
| 120 batches | 9.2 % | 1.8 % | 0.5 % |
| 160 batches | 6.5 % | 0.8 % | 0.5 % |
| 200 batches | 4.8 % | 0.5 % | 0.5 % |

*Median share of healthy batches flagged.*

A longer window reduced the false alarms of the EWMA chart and the z-score. This agrees with the smoothing in the chart: neighbouring scores are strongly correlated, so 80 batches hold few independent observations from which to set a limit.

## Corrections to the earlier version

The first version of this study used one run per reactor and reported lead times of 129, 124 and 121 batches, with false alarm rates of 37.0 %, 7.6 % and 0.8 %.

- The alarm was dated to the first of the six flagged batches instead of the sixth, so every lead time was five batches too long.
- The EWMA alarm in that run started at batch 150, before degradation began, and should not have been counted as a detection.
- The EWMA false alarm rate of 37.0 % was close to the worst of the 30 runs, not a typical value.

## Limitations

- The data is simulated, and wear grows linearly with the batch count.
- Only one wear rate and one service interval were tested.
- The noise is not seeded. A new set of runs gives slightly different figures.

## Running the study

Clone [machine-health-monitor](https://github.com/muqsithanif/machine-health-monitor) next to this repository, install its requirements and build the simulator. Then run:

```bash
python experiments/fouling_study.py --simulator src/bin/Release/net8.0-windows/ReactorSimulator.exe
python experiments/false_alarm_checks.py --simulator src/bin/Release/net8.0-windows/ReactorSimulator.exe
```

The simulated runs take about 650 MB in `experiments/data/`, which is not part of the repository. The results of every run are in `results/fouling_runs.csv`. Set `MHM_PATH` if machine-health-monitor is stored elsewhere.
