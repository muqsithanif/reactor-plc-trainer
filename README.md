# Reactor PLC Trainer

A simulated batch reactor for practising PLC programming. The simulator takes the place of the plant: it exchanges sensor readings and valve commands with a control program running in Schneider EcoStruxure Machine Expert, without any hardware.

![Operator window of the simulator with an empty vessel](screenshots/01-idle.png)

*Figure 1. Operator window: process diagram (left), manual controls (right) and trend of the last 300 samples (bottom). The vessel is empty and the PLC is not connected.*

## Contents

1. [Purpose](#1-purpose)
2. [System design](#2-system-design)
3. [Process model](#3-process-model)
4. [Operating sequence](#4-operating-sequence)
5. [Signals](#5-signals)
6. [Beginner's guide](#6-beginners-guide)
7. [Degradation study](#7-degradation-study)
8. [Building and running](#8-building-and-running)
9. [Source code](#9-source-code)
10. [Limitations](#10-limitations)

## 1. Purpose

A programmable logic controller (PLC) reads sensors, evaluates a control program and drives valves and motors. A student who only has the programming software sees the program run but not its effect on a process.

This simulator supplies that process. The student writes the logic in Machine Expert, connects it to the simulated reactor and observes the result. A missing safety interlock leads to overheating and overpressure on the screen, with no risk to people or equipment.

## 2. System design

Machine Expert runs the student's program in simulation mode, which turns the PC into a virtual PLC. The simulator connects to it through the CODESYS gateway, the service that development tools use to read and write variables of a running controller.

```
Machine Expert, simulation mode        TCP port 1217         Reactor simulator
   student's control program     <-- sensor readings ---      process model
                                 --- valve and motor -->      operator window
                                         commands
```

The simulator waits 200 ms between exchanges. While the PLC is connected, the manual controls are locked, so only one side drives the process.

**Choice of protocol.** OPC UA would need a server configured inside the PLC project, and Modbus would need every signal mapped to a register by hand. With the gateway, a variable in the global variable list is available by name and needs no further setup.

**Handling of misaligned frames.** The gateway matches a reply to its request by a sequence number only. The client therefore applies two checks:

- A reply with an implausible length means that the stream is no longer aligned, and the cycle is abandoned.
- A reply with an older sequence number is read completely and discarded, so the next frame starts at the correct byte.

The frame layout is documented in [docs/CODESYS_GATEWAY_PROTOCOL.md](docs/CODESYS_GATEWAY_PROTOCOL.md), including the constants whose meaning is not known.

## 3. Process model

The model advances in steps of 0.1 s. It describes a stirred, jacketed vessel in which reactants A and B form one product.

| Quantity | Model |
|---|---|
| Reaction rate | `r = k · cA · cB`, with `k = 10⁷ · exp(−6000 / T)` and T in kelvin |
| Contents | Separate balances for A, B and product, with feed, reaction and outflow |
| Temperature | Steam heating, jacket cooling, reaction heat and loss to the surroundings. The heat capacity grows with the level, so a half-full vessel heats about 1.6 times as fast as a full one |
| Jacket delay | Steam and cooling act on the temperature after 2.5 s |
| Pressure | Rises with temperature and dissolved product, and is limited to 5.5 bar by the relief valve |
| pH | Follows the difference between A (acid) and B (base), with a time constant of 3 s |
| Dissolved oxygen | Gas transfer, which improves with agitation, minus consumption by the reaction. Saturation falls with temperature |
| Motor current | Depends on speed, level, product concentration and seal wear |
| Valves | On/off valves need 1.4 s for a full stroke; control valves move at 45 % per second |
| Draining | Outflow proportional to the square root of the level (Torricelli's law) |
| Wear | Fouling reduces heat transfer by up to 40 %; seal wear raises the motor current |

The published temperature, pressure, pH, oxygen and current are filtered and carry random noise, while the model keeps the true values internally. A threshold without hysteresis will therefore switch repeatedly near its limit, which shows the student why a deadband is needed.

## 4. Operating sequence

The figures show one batch driven by the manual controls.

**Charging.** Opening FV-01 admits reactant A. The level rises and the pH falls, because A is an acid.

![Charging reactant A, level 23 %, pH 5.0](screenshots/02-charging.png)

*Figure 2. Charging reactant A.*

**Heating.** After both reactants have been charged, steam heats the vessel. The pressure rises with the temperature, the oxygen saturation falls and the reaction proceeds.

![Heating with steam, 60 °C and 2.6 bar](screenshots/03-heating.png)

*Figure 3. Heating with the steam valve at 87 %.*

**Overheating without an interlock.** If the steam valve stays open and no logic intervenes, the temperature reaches 123 °C and the pressure reaches the relief limit of 5.5 bar. The high-level, high-pressure and high-temperature switches are all on. The simulator does not intervene, because closing the steam valve or opening the cooling valve is a decision for the student's program.

![Overheated vessel, 123 °C and 5.5 bar](screenshots/04-overpressure.png)

*Figure 4. Overheating and overpressure with no interlock.*

**This is not a thermal runaway.** The steam causes almost all of the temperature rise. In a full vessel with equal amounts of A and B, complete reaction releases enough heat for a rise of about 1.8 °C. In a test of the model, closing the steam valve at 60 °C let the temperature reach 63.3 °C, mainly because of the jacket delay, and then fall. An earlier version of this README described the sequence as a runaway, which was incorrect.

## 5. Signals

The simulator exchanges 23 signals with the PLC.

| Type | Number | Direction | Signals |
|---|---:|---|---|
| Analogue input | 6 | Simulator to PLC | Temperature, pressure, level, pH, dissolved oxygen, motor current |
| Analogue output | 3 | PLC to simulator | Steam valve, cooling valve, agitator speed |
| Digital input | 10 | Simulator to PLC | Six valve position switches, agitator running, high level, high pressure, high temperature |
| Digital output | 4 | PLC to simulator | Two feed valves, drain valve, agitator |

Analogue values are scaled from 4000 to 20000, which corresponds to a 4–20 mA current loop. The lower limit is not zero, so on real equipment a reading of zero indicates a broken wire rather than a low value.

![Tag table with engineering and raw values](screenshots/05-tag-table.png)

*Figure 5. Tag table during overheating. A temperature of 130 °C on a range of 0–150 °C gives a raw value of 4000 + 130/150 × 16000 = 17867. The analogue and digital outputs read zero because they show PLC commands and no PLC is connected.*

Two properties follow real installations. The valve position switches show that a valve has finished moving, which a command alone does not. The high-level, high-pressure and high-temperature switches are signals separate from the analogue readings, with set points of 95 %, 4.5 bar and 95 °C.

The complete list is in [docs/reactor_tags.txt](docs/reactor_tags.txt) and can be exported from the application.

## 6. Beginner's guide

The application includes a twelve-chapter guide for readers who have not used a PLC before. It is written in Indonesian and is also available as [docs/PANDUAN_PLC_PEMULA.md](docs/PANDUAN_PLC_PEMULA.md).

| Chapter | Content |
|---:|---|
| 1–2 | What a PLC is; the four types of signal |
| 3–4 | Scaling of analogue values; list of all signals |
| 5–6 | Batch sequence; safety interlocks and their place above the sequence logic |
| 7–8 | Setting up the Machine Expert project; connecting to the simulator, with a troubleshooting table |
| 9 | Writing the ladder program with the scaling function block |
| 10 | Operating the reactor by hand before automating it |
| 11 | Glossary |
| 12 | Reference program with 18 annotated networks |

The reference program contains three documented faults for the student to correct: a wrong scaling range for the motor current, alarm switches that are read but never used, and a finish condition that restarts the batch.

## 7. Degradation study

Fouling was used to test three anomaly detectors from a separate project, [machine-health-monitor](https://github.com/muqsithanif/machine-health-monitor), on data they had not been developed for. Two reactors were simulated for 400 batches each. One was no longer serviced after batch 150; the other was serviced every ten batches throughout. The pair was simulated 30 times.

| Detector | Degradation detected | Median warning before the process left specification | Median share of healthy batches flagged |
|---|---:|---:|---:|
| EWMA control chart | 23 of 30 | 118 batches | 8.9 % |
| Rolling z-score | 29 of 30 | 120 batches | 5.2 % |
| Isolation Forest | 30 of 30 | 104 batches | 0.3 % |

Isolation Forest raised the fewest false alarms but usually warned later. In the runs not counted as detected, the detector was already in alarm before degradation began. These figures replace an earlier version based on a single run. The method, the corrections and the limits are described in [experiments/README.md](experiments/README.md).

## 8. Building and running

The application needs Windows and the .NET 8 SDK.

```bash
dotnet build src/ReactorSimulator.vbproj -c Release
src\bin\Release\net8.0-windows\ReactorSimulator.exe
```

The process model and the manual controls work without a PLC. To connect one:

1. In Machine Expert, enable `Online > Simulation`, build the project, log in and start the PLC.
2. In the simulator, press **CONNECT**.

## 9. Source code

The application is written in VB.NET with Windows Forms and uses no third-party packages.

| File | Content |
|---|---|
| `ReactorModel.vb` | Process model |
| `MeSimGatewayEngine.vb` | CODESYS gateway protocol |
| `ReactorMeLink.vb` | Cyclic exchange with the PLC |
| `ReactorRegisterMap.vb` | Signal list, scaling and export |
| `PidCanvas.vb` | Process diagram |
| `MainForm.vb` | Main window, manual controls and trend |
| `TagTableForm.vb` | Tag table |
| `HelpForm.vb` | Beginner's guide |
| `HeadlessRun.vb` | Batch runs without a window, for the degradation study |

The original project folder was lost. This source was recovered by decompiling the built application and then corrected until it compiled and ran. [src/RECOVERY.md](src/RECOVERY.md) lists the defects that were found and the changes made since.

## 10. Limitations

- **The chemistry is illustrative.** The rate constants do not represent a specific reaction, and the reaction heat is too small to demonstrate a thermal runaway.
- **Fault modes have no control in the window.** The model contains a cooling failure, an agitator seizure and a contamination fault, but they can only be set in code.
- **Wear does not advance in normal use.** The batch counter that drives fouling and seal wear is only increased in the headless mode used for the study.
- **The process is fixed.** There is one vessel, one signal list and one connected PLC program. A different exercise requires changes to the code.
- **Only the simulated PLC is supported.** The connection is written for the simulation mode of Machine Expert.

## License

MIT; see [LICENSE](LICENSE).

Muqsit Muhammad Hanif · [github.com/muqsithanif](https://github.com/muqsithanif) · muqsithanif29@gmail.com
