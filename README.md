# Reactor PLC Trainer

A batch chemical reactor that exists only in software, and pushes back like the real thing.

Students learning PLC programming face a chicken-and-egg problem: you cannot practise industrial control without a plant, and nobody hands a beginner a plant. This is the plant. It runs the physics, exposes 23 industrial I/O tags over the **CODESYS gateway protocol**, and lets a student write actual ladder logic in Schneider EcoStruxure Machine Expert that drives it.

Write a bad interlock and the reactor overpressures. Nothing explodes, and the lesson still lands.

![Reactor at idle](screenshots/01-idle.png)

---

## Two halves

**A process simulator** — energy balance, exothermic kinetics, acid–base neutralisation, dissolved oxygen, valve travel, heat-exchanger fouling, agitator seal wear.

**A course** — 12 chapters in Indonesian, built into the application, taking a beginner from "what is a PLC" to a complete annotated 18-network ladder program.

The second half is why this exists. A simulator without a route through it is a toy.

---

## What a session looks like

Open feed valve FV-01. Level rises, the liquid turns blue, pH drops toward 3 — reactant A is the acid.

![Charging reactant A](screenshots/02-charging.png)

Open the steam valve. Temperature climbs, pressure follows it, and dissolved oxygen falls — hot water holds less gas. The vessel warms from blue through orange.

![Heating](screenshots/03-heating.png)

Keep heating with no cooling and no interlock, and the exotherm takes over. 123 °C, 5.5 bar, relief-valve territory, every alarm switch latched.

![Runaway](screenshots/04-runaway.png)

**That last screenshot is the entire pedagogical point.** The simulator never intervenes. It has no opinion about safety. Everything that should have stopped this — close steam, open cooling, block the feed — is logic the student has not written yet.

---

## The process model

| Phenomenon | How it is modelled |
|---|---|
| **Reaction kinetics** | Arrhenius: `k = 10⁷ · exp(−6000 / T_K)`, rate `= k · c_A · c_B`. Second order, and temperature-driven |
| **Species balance** | Moles of A, B and product tracked separately, with feed inflow, reaction consumption and outflow at the current concentration |
| **Energy balance** | `q_net = q_actuator + q_reaction − q_loss`, integrated against a thermal capacitance that **scales with liquid level** — a half-full vessel heats twice as fast |
| **Thermal dead time** | Actuator heat passes through a 25-tick delay line before it reaches the temperature state. Steam does not arrive the instant the valve opens |
| **Exotherm feedback** | Reaction heat raises temperature, which raises `k`, which raises reaction heat. That loop is what makes runaway possible |
| **Pressure** | Quadratic in temperature rise plus a product-concentration term, first-order lagged, hard-limited at 5.5 bar where the relief valve lifts |
| **Acid–base** | pH from the running acid–base difference, lagged with a 3-second time constant |
| **Dissolved oxygen** | `dDO/dt = kLa · (DO_sat − DO) − consumption`, where saturation **falls** with temperature and `kLa` **rises** with agitator speed. Two opposed drivers |
| **Agitator load** | Motor current from speed, seal wear, fill level, and viscosity — and viscosity rises as product accumulates |
| **Valve travel** | Feed valves take ~1.4 s to stroke; control valves move at 45 %/s. Position is reported through open/closed limit switches |
| **Gravity drain** | Outflow proportional to `√level` — Torricelli, not a constant rate |
| **Heat-exchanger fouling** | Degrades the heat-transfer coefficient by up to 40 %, so the same valve opening buys less duty over a shift |
| **Agitator seal wear** | Adds drag, showing up as motor current before it shows up as anything else |

Fouling and seal wear matter more than they look. They mean two identical batches, run a month apart, do not behave identically — the thing textbook exercises never teach.

### Measurement is not truth

The model keeps internal state (`_T`, `_P`, `_phv`, `_DO`, `_I`) separately from the values it publishes to the PLC. Every published value is a **first-order lag on the internal state, plus Gaussian noise**.

So the temperature the PLC reads is not the temperature the vessel has. It trails it, and it jitters. A student who writes `IF temp > 78 THEN` with no hysteresis will watch the bit chatter, and will learn why deadbands exist — from the process, not from being told.

### Fault injection

Three anomalies can be armed, and each degrades something different:

- **Cooling failure** — heat-transfer coefficient on the cooling side cut to 35 %. The classic route to runaway
- **Agitator stuck** — speed collapses to 15 % of demand while current *rises* by 8 A, and dissolved oxygen decays. A motor drawing more while turning less is exactly what a seized machine looks like
- **Contamination** — an acid offset that pushes the batch out of pH specification with no other visible cause

The second is the interesting one for teaching. The naive interlock is "agitator commanded but not running"; the anomaly defeats it, because the agitator *is* running — just badly. Catching it requires reading the current.

---

## I/O, the way a PLC actually sees it

23 tags. Analogues are **not** sent in engineering units; they are sent as raw counts from **4000 to 20000**, because real transmitters are 4–20 mA loops and the count is milliamps × 1000.

| | Count | Examples |
|---|---:|---|
| **AI** — simulator → PLC | 6 | Temperature 0–150 °C, pressure 0–6 bar, level, pH, dissolved oxygen, agitator current |
| **AO** — PLC → simulator | 3 | Steam valve, cooling valve, agitator speed |
| **DI** — simulator → PLC | 10 | Six valve limit switches, agitator running feedback, level/pressure/temperature high switches |
| **DO** — PLC → simulator | 4 | Two feed valves, drain valve, agitator |

![Tag table](screenshots/05-tag-table.png)

The tag table shows engineering value and raw count side by side, live. 130 °C reads as 17867, and `4000 + 130/150 × 16000` is 17867 — the arithmetic the student has to internalise, visible while it happens.

Choosing live-zero 4–20 mA rather than 0–20 mA is deliberate: a broken wire reads 0 counts, which is *below* the valid range and therefore distinguishable from a genuine zero reading. That distinction is the whole reason industry standardised on it.

The full list, exported by the application itself, is in [`docs/reactor_tags.txt`](docs/reactor_tags.txt) — the student pastes it straight into the Machine Expert global variable list.

---

## The gateway link

The simulator does not use OPC UA, and it does not use Modbus. It implements the **CODESYS gateway protocol** directly, in VB.NET, over TCP to port 1217 on node `MachineExpert_Simulation`.

The session is a sequence: capability exchange, channel open, node select, channel create, login, application info fetch (returning an application pointer and cookie), then a subscription over the named variable list. After that it polls at roughly 200 ms, matching each response to its request by echoed sequence number.

Two details give away that this was debugged against a real gateway rather than written from a specification:

- **Length sanity checking.** A response whose declared payload length is implausible is rejected and the cycle skipped, rather than trusted and used to mis-slice the stream.
- **Stale frame draining.** When a reply arrives bearing an older sequence number, it is drained and discarded until the awaited one appears — the fix for a desynchronised stream that would otherwise return the previous cycle's values forever.

That second bug is nasty precisely because it does not crash. It just quietly serves stale data.

The wire format — framing, the session handshake, the subscription layout, and both desynchronisation defences — is written up byte by byte in **[`docs/CODESYS_GATEWAY_PROTOCOL.md`](docs/CODESYS_GATEWAY_PROTOCOL.md)**, including which constants are understood and which are simply values that were found to work.

Talking to the gateway directly is the harder path, and it is the right one for teaching: the student runs Machine Expert in simulation mode and needs no PLC hardware, no fieldbus, no licence beyond the IDE, and no configuration step that can silently go wrong.

---

## The built-in course

![Guide contents](screenshots/06-guide-contents.png)

Twelve chapters, written for someone who has never seen a PLC:

1. What a PLC is, and what this simulator is — introduced through cooking a large pot of soup
2. The four signal types, from the PLC's point of view
3. Reading analogue counts — 4000–20000 and the conversion in both directions
4. All 23 tags
5. The batch recipe as a sequence, with the transition condition for every step
6. Interlocks, and why safety logic is written above recipe logic
7. Machine Expert project setup, click by click
8. Connecting to the simulated PLC, with a troubleshooting table
9. Ladder programming with `FB_Scaling`
10. A first hands-on exercise in manual mode
11. Glossary
12. The complete SR_Main program, all 18 networks, annotated

![Scaling chapter](screenshots/07-guide-scaling.png)

The teaching moves are considered. Chapter 3 derives the scaling formula by hand, then tells the student to stop doing that and use the library block instead — understanding first, tooling second. Chapter 8 says to connect *before* writing complicated logic, so a connection failure never gets confused with a logic bug. Chapter 10 makes the student drive the reactor by hand before automating it, because you cannot automate a process you have not felt.

![Ladder chapter](screenshots/08-guide-ladder.png)

Chapter 9 documents a trap that costs beginners an afternoon: `FB_Scaling` outputs `REAL`, the tag is `INT`, and CODESYS widens `INT → REAL` silently but will not narrow `REAL → INT` for you. The chapter says so, in bold, next to the box that needs it.

Chapter 12 ends with a section titled **"Yang masih perlu diperbaiki"** — what still needs fixing — listing three genuine defects in its own reference program:

- `IT_Agit` is scaled to a maximum of 100 where the simulated current range is 0–30 A
- The three alarm switches are copied into the program but never actually evaluated, so the interlocks are inert
- `PROSES_FINISH` resets the step latches but leaves `RUN_PROSES` on, so the batch silently repeats forever

A reference program that documents its own bugs teaches better than a perfect one. The student has something to find.

---

## Running it

Needs Windows and the .NET 8 Desktop Runtime.

```bash
ReactorSimulator.exe
```

The physics run with no PLC attached, and the manual control panel is live — this is chapter 10's exercise and it needs nothing else installed.

For the connected mode: in Machine Expert enable `Online > Simulation`, build, log in, start the PLC, then press **CONNECT** in the simulator. Manual control locks itself out the moment the PLC takes over, so there is never ambiguity about who is driving.

---

## Limits

**One reactor, one recipe.** The vessel, the tag list, and the batch sequence are fixed. A second exercise means editing code, not configuration.

**The chemistry is representative, not a specific reaction.** Rate constants and heats of reaction were chosen to make the failure modes visible on a teaching timescale, not taken from a real process. A runaway that took eight hours would be pedagogically useless.

**Single connection, single application.** The gateway link assumes one simulated controller with one application, which is exactly the teaching setup and nothing more.

**Windows only,** because it is WinForms.

---

## Source

VB.NET on .NET 8, WinForms, **no third-party dependencies at all** — the P&ID, the trend strip, the sliders and the gauges are drawn with GDI+ rather than pulled from a charting library.

| File | Role |
|---|---|
| `ReactorModel.vb` | The process. Kinetics, energy balance, dead time, degradation |
| `MeSimGatewayEngine.vb` | The CODESYS gateway protocol, spoken over a raw socket |
| `ReactorMeLink.vb` | Polling loop, cycle and error counters, tag binding |
| `ReactorRegisterMap.vb` | Tag definitions, 4–20 mA scaling both directions, tag-list export |
| `PidCanvas.vb` | The P&ID: pipes, vessels, valve states, liquid colour, bubbles, trend |
| `MainForm.vb` | Shell, manual controls, PLC lockout |
| `HelpForm.vb` | The 12-chapter course |
| `TagTableForm.vb` | Live tag table with raw and engineering values side by side |

> ⚠️ **The original project folder was lost.** The source here was recovered from the compiled assembly by decompilation. It is faithful in logic and readable, but the comments are gone and it needs cleanup before it will build. What was done, what is missing, and one bug the *decompiler* introduced are documented in **[`src/RECOVERY.md`](src/RECOVERY.md)**.

---

## Documentation

- [`docs/PANDUAN_PLC_PEMULA.md`](docs/PANDUAN_PLC_PEMULA.md) — the complete 12-chapter course, in Indonesian
- [`docs/CODESYS_GATEWAY_PROTOCOL.md`](docs/CODESYS_GATEWAY_PROTOCOL.md) — the wire protocol, byte by byte
- [`docs/reactor_tags.txt`](docs/reactor_tags.txt) — the tag list, exported by the application
- [`src/RECOVERY.md`](src/RECOVERY.md) — how the source was recovered, and what that costs

---

Built by [Muqsit Muhammad Hanif](https://github.com/muqsithanif) · muqsithanif29@gmail.com
