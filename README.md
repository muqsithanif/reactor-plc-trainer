# Reactor PLC Trainer

A batch chemical reactor implemented in software, responding the way the physical process would.

Students learning PLC programming face a circular problem. Practising industrial control requires a plant, and no institution hands a beginner a plant. This application supplies one. It runs the process physics, exposes 23 industrial I/O tags over the CODESYS gateway protocol, and accepts ladder logic written in Schneider EcoStruxure Machine Expert as its controller.

A poorly written interlock leads to an overpressure. Nothing is damaged, and the lesson still registers.

![Reactor at idle](screenshots/01-idle.png)

---

## Two halves

**A process simulator** covering energy balance, exothermic kinetics, acid-base neutralisation, dissolved oxygen, valve travel, heat-exchanger fouling, and agitator seal wear.

**A course** of 12 chapters in Indonesian, built into the application, carrying a beginner from the definition of a PLC to a complete annotated 18-network ladder program.

The course is the reason the project exists. A simulator without a route through it teaches nobody.

---

## What a session looks like

Open feed valve FV-01. The level rises, the liquid turns blue, and pH drops toward 3, since reactant A is the acid.

![Charging reactant A](screenshots/02-charging.png)

Open the steam valve. Temperature climbs, pressure follows, and dissolved oxygen falls, because hot water holds less gas. The vessel colour moves from blue through orange.

![Heating](screenshots/03-heating.png)

Continue heating without cooling and without an interlock, and the exotherm takes over: 123 °C, 5.5 bar, relief-valve territory, with every alarm switch latched.

![Runaway](screenshots/04-runaway.png)

That last screenshot carries the teaching point. The simulator does not intervene and holds no opinion about safety. Closing the steam valve, opening cooling, blocking the feed: each of those is logic the student has yet to write.

---

## The process model

| Phenomenon | How it is modelled |
|---|---|
| **Reaction kinetics** | Arrhenius, `k = 10⁷ · exp(−6000 / T_K)`, with rate `= k · c_A · c_B`. Second order and temperature-driven |
| **Species balance** | Moles of A, B and product tracked separately, with feed inflow, reaction consumption, and outflow at the current concentration |
| **Energy balance** | `q_net = q_actuator + q_reaction − q_loss`, integrated against a thermal capacitance that scales with liquid level, so a half-full vessel heats twice as fast |
| **Thermal dead time** | Actuator heat passes through a 25-tick delay line before reaching the temperature state. Steam does not arrive the instant the valve opens |
| **Exotherm feedback** | Reaction heat raises temperature, temperature raises `k`, and `k` raises reaction heat. That loop makes runaway possible |
| **Pressure** | Quadratic in temperature rise plus a product-concentration term, first-order lagged, hard-limited at 5.5 bar where the relief valve lifts |
| **Acid-base** | pH follows the running acid-base difference, lagged with a 3-second time constant |
| **Dissolved oxygen** | `dDO/dt = kLa · (DO_sat − DO) − consumption`, where saturation falls with temperature while `kLa` rises with agitator speed. Two opposed drivers |
| **Agitator load** | Motor current derived from speed, seal wear, fill level, and viscosity, with viscosity rising as product accumulates |
| **Valve travel** | Feed valves stroke in about 1.4 s and control valves move at 45 %/s. Position is reported through open and closed limit switches |
| **Gravity drain** | Outflow proportional to `√level`, following Torricelli rather than a constant rate |
| **Heat-exchanger fouling** | Degrades the heat-transfer coefficient by up to 40 %, so the same valve opening delivers less duty over a shift |
| **Agitator seal wear** | Adds drag, appearing in motor current before it appears anywhere else |

> ⚠️ **Fouling and seal wear never advance in the shipped application.** Both are computed from `BatchAge`, and no code path anywhere in the assembly increments it. The formulas are correct, the physics is wired to them, the health panel displays them, and the service button resets the counter, but the counter never moves. Verified against the original IL: the only `set_BatchAge` call is `ldc.i4.0` in the constructor.
>
> This is a defect in the application rather than a decompilation loss. The headless study mode added in `HeadlessRun.vb` owns the batch counter, which is what makes the degradation study below possible.

With the counter driven, the two wear terms do what they were written to do: two identical batches run a month apart stop behaving identically, which textbook exercises omit.

### Does the degradation show up downstream?

Four hundred batches of this reactor were fed to the detectors from [`machine-health-monitor`](https://github.com/muqsithanif/machine-health-monitor), a separate project that had never seen this data. Fouling grew heat-up time by 51.5%, and all three detectors caught it more than 120 batches before the process left specification.

The interesting part is the healthy control machine, where the EWMA control chart that wins the original study raised false alarms on 37% of batches while Isolation Forest raised them on 0.8%. Servicing on a fixed interval creates a sawtooth in wear, and a sawtooth is a small persistent shift repeated, which is exactly what EWMA is built to detect.

Full write-up in [`experiments/README.md`](experiments/README.md), including the first version of the study whose design was wrong and what gave it away.

### Measurement is not truth

The model holds internal state (`_T`, `_P`, `_phv`, `_DO`, `_I`) separately from the values it publishes to the PLC. Each published value is a first-order lag on the internal state with Gaussian noise added.

The temperature the PLC reads therefore differs from the temperature the vessel holds. It trails and it jitters. A student who writes `IF temp > 78 THEN` without hysteresis watches the bit chatter, and learns the purpose of a deadband from the process rather than from instruction.

### Fault injection

Three anomalies can be armed, each degrading a different mechanism:

- **Cooling failure.** Heat-transfer coefficient on the cooling side cut to 35 %, the standard route to runaway
- **Agitator stuck.** Speed collapses to 15 % of demand while current rises by 8 A and dissolved oxygen decays. A motor drawing more while turning less is the signature of a seizing machine
- **Contamination.** An acid offset that pushes the batch out of pH specification with no other visible cause

The second anomaly is the useful one for teaching. A naive interlock tests for "agitator commanded but not running", and this fault defeats it, since the agitator is running badly rather than stopped. Detecting it requires reading the motor current.

---

## I/O, as a PLC sees it

23 tags. Analogue values travel as raw counts from 4000 to 20000 rather than in engineering units, because real transmitters are 4-20 mA loops and the count is milliamps multiplied by 1000.

| | Count | Examples |
|---|---:|---|
| **AI**, simulator to PLC | 6 | Temperature 0–150 °C, pressure 0–6 bar, level, pH, dissolved oxygen, agitator current |
| **AO**, PLC to simulator | 3 | Steam valve, cooling valve, agitator speed |
| **DI**, simulator to PLC | 10 | Six valve limit switches, agitator running feedback, level, pressure and temperature high switches |
| **DO**, PLC to simulator | 4 | Two feed valves, drain valve, agitator |

![Tag table](screenshots/05-tag-table.png)

The tag table displays engineering value and raw count side by side while the process runs. 130 °C reads as 17867, and `4000 + 130/150 × 16000` gives 17867. The student sees the arithmetic they need to internalise as it happens.

Live-zero 4-20 mA was chosen over 0-20 mA for a reason. A broken wire reads 0 counts, which falls below the valid range and stays distinguishable from a genuine zero measurement. Industry standardised on the live zero for that property.

[`docs/reactor_tags.txt`](docs/reactor_tags.txt) holds the full list, exported by the application. The student pastes it into the Machine Expert global variable list.

---

## The gateway link

The simulator uses neither OPC UA nor Modbus. It implements the CODESYS gateway protocol directly, in VB.NET, over TCP to port 1217 on node `MachineExpert_Simulation`.

The session runs as a sequence: capability exchange, channel open, node select, channel create, login, application info fetch returning an application pointer and cookie, then a subscription over the named variable list. Polling follows at roughly 200 ms, with each response matched to its request by echoed sequence number.

Two details show that this client was debugged against a live gateway rather than written from a specification:

- **Length sanity checking.** A response declaring an implausible payload length is rejected and the cycle skipped, instead of being trusted and used to mis-slice the stream.
- **Stale frame draining.** A reply carrying an older sequence number is read in full and discarded until the awaited frame arrives. Without this, a desynchronised stream returns the previous cycle's values indefinitely.

The second failure is hard to notice because it never crashes. It serves stale data while appearing healthy.

[`docs/CODESYS_GATEWAY_PROTOCOL.md`](docs/CODESYS_GATEWAY_PROTOCOL.md) documents the wire format byte by byte: framing, the session handshake, the subscription layout, and both desynchronisation defences. It also separates the constants whose meaning is established from those that were found to work.

Speaking to the gateway directly costs more effort and suits teaching better. The student runs Machine Expert in simulation mode and needs no PLC hardware, no fieldbus, no licence beyond the IDE, and no configuration step that can fail without saying so.

---

## The built-in course

![Guide contents](screenshots/06-guide-contents.png)

Twelve chapters, written for a reader who has never seen a PLC:

1. What a PLC is and what this simulator is, introduced through cooking a large pot of soup
2. The four signal types, from the PLC's point of view
3. Reading analogue counts: 4000–20000 and the conversion in both directions
4. All 23 tags
5. The batch recipe as a sequence, with the transition condition for every step
6. Interlocks, and why safety logic sits above recipe logic
7. Machine Expert project setup, click by click
8. Connecting to the simulated PLC, with a troubleshooting table
9. Ladder programming with `FB_Scaling`
10. A first hands-on exercise in manual mode
11. Glossary
12. The complete SR_Main program, all 18 networks, annotated

![Scaling chapter](screenshots/07-guide-scaling.png)

The teaching sequence is deliberate. Chapter 3 derives the scaling formula by hand, then directs the student to stop doing that and use the library block, putting understanding before tooling. Chapter 8 instructs the student to establish the connection before writing complicated logic, so a connection failure never gets mistaken for a logic bug. Chapter 10 has the student drive the reactor by hand before automating it, since automating a process you have not felt produces guesswork.

![Ladder chapter](screenshots/08-guide-ladder.png)

Chapter 9 documents a trap that costs beginners an afternoon. `FB_Scaling` outputs `REAL`, the tag is `INT`, and CODESYS widens `INT` to `REAL` silently while refusing to narrow `REAL` to `INT`. The chapter states this in bold, beside the box that needs it.

Chapter 12 closes with a section headed "Yang masih perlu diperbaiki", meaning what still needs fixing, listing three defects in its own reference program:

- `IT_Agit` is scaled to a maximum of 100 where the simulated current range runs 0–30 A
- The three alarm switches are copied into the program and never evaluated, leaving the interlocks inert
- `PROSES_FINISH` resets the step latches and leaves `RUN_PROSES` on, so the batch repeats without stopping

A reference program that documents its own defects teaches more than a correct one. The student is given something to find.

---

## Running it

Requires Windows and the .NET 8 Desktop Runtime.

```bash
ReactorSimulator.exe
```

The physics run with no PLC attached and the manual control panel stays live. This covers chapter 10's exercise and requires nothing further to be installed.

For connected mode, enable `Online > Simulation` in Machine Expert, build, log in, start the PLC, then press CONNECT in the simulator. Manual control locks out as soon as the PLC takes over, leaving no ambiguity about which side is driving.

---

## Limits

**One reactor, one recipe.** The vessel, the tag list, and the batch sequence are fixed. A second exercise requires editing code rather than configuration.

**The chemistry is representative rather than a specific reaction.** Rate constants and heats of reaction were chosen to make the failure modes visible on a teaching timescale. A runaway developing over eight hours would teach nothing in a lab session.

**Single connection, single application.** The gateway link assumes one simulated controller running one application, which covers the teaching setup and nothing beyond it.

**Windows only,** since the application is WinForms.

---

## Source

VB.NET on .NET 8, WinForms, with no third-party dependencies. The P&ID, the trend strip, the sliders and the gauges are drawn with GDI+ rather than taken from a charting library.

| File | Role |
|---|---|
| `ReactorModel.vb` | The process: kinetics, energy balance, dead time, degradation |
| `MeSimGatewayEngine.vb` | The CODESYS gateway protocol over a raw socket |
| `ReactorMeLink.vb` | Polling loop, cycle and error counters, tag binding |
| `ReactorRegisterMap.vb` | Tag definitions, 4-20 mA scaling in both directions, tag-list export |
| `PidCanvas.vb` | The P&ID: pipes, vessels, valve states, liquid colour, bubbles, trend |
| `MainForm.vb` | Shell, manual controls, PLC lockout |
| `HelpForm.vb` | The 12-chapter course |
| `TagTableForm.vb` | Live tag table with raw and engineering values side by side |

> **The original project folder was lost.** This source was recovered from the compiled assembly by decompilation. It builds and the resulting application runs:
>
> ```bash
> dotnet build src/ReactorSimulator.vbproj -c Release
> ```
>
> Reaching that took four rounds and exposed thirteen classes of decompiler defect, three found by scanning the text and ten by the compiler. [`src/RECOVERY.md`](src/RECOVERY.md) lists all of them, including one where the decompiler dropped a pair of parentheses and introduced a buffer overrun that the shipped application does not have. The comments are gone permanently, because a compiled assembly does not store them.

---

## Documentation

- [`docs/PANDUAN_PLC_PEMULA.md`](docs/PANDUAN_PLC_PEMULA.md), the complete 12-chapter course, in Indonesian
- [`docs/CODESYS_GATEWAY_PROTOCOL.md`](docs/CODESYS_GATEWAY_PROTOCOL.md), the wire protocol, byte by byte
- [`docs/reactor_tags.txt`](docs/reactor_tags.txt), the tag list, exported by the application
- [`src/RECOVERY.md`](src/RECOVERY.md), how the source was recovered and what that costs

---

Built by [Muqsit Muhammad Hanif](https://github.com/muqsithanif) · muqsithanif29@gmail.com
