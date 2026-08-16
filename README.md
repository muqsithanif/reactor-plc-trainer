# Reactor PLC Trainer

A chemical reactor that exists only in software, built so that students can practise industrial control on it.

![Reactor at idle](screenshots/01-idle.png)

---

## The problem this solves

Factories are run by a **PLC**, a programmable logic controller. It is an industrial computer that reads sensors, decides what to do, and drives valves and motors. Learning to program one is a normal part of an automation engineering education.

The difficulty is that a PLC on its own does nothing visible. It needs a plant to control, and no institution hands a beginner a chemical plant. Students therefore learn the syntax of the control language without ever seeing what their program does to a process, which is the part that actually matters.

This application supplies the plant. It simulates a batch chemical reactor in enough detail to respond the way a real one would, and it accepts a real PLC program as its controller. A student writes their logic in Schneider EcoStruxure Machine Expert, connects it to this simulator, and watches their own decisions play out.

If they forget a safety interlock, the reactor overpressures. Nothing is damaged, and the lesson still lands.

---

## What a session looks like

Working through it by hand is the fastest way to see what the simulator does, so that is where the built-in course starts too.

Open the feed valve for reactant A. The level rises, the liquid turns blue, and pH falls toward 3, because reactant A is an acid.

![Charging reactant A](screenshots/02-charging.png)

Open the steam valve. Temperature climbs, pressure follows it, and dissolved oxygen falls, because hot water holds less gas. The vessel colour shifts from blue toward orange as it heats.

![Heating](screenshots/03-heating.png)

Keep heating with no cooling and no safety logic, and the reaction begins to feed itself. It releases heat, that heat speeds the reaction, and the faster reaction releases more heat. The result is 123 °C and 5.5 bar, which is where the relief valve lifts, with every alarm switch latched on.

![Runaway](screenshots/04-runaway.png)

That last screenshot carries the whole teaching point. The simulator never intervenes, because it holds no opinion about safety. Closing the steam valve, opening the cooling valve, blocking the feed: each of those is a decision the student has not yet written into their program. The reactor simply does what physics says it should.

---

## How the PLC connects

The student runs their controller inside Machine Expert in **simulation mode**, which turns their PC into a virtual PLC. No hardware, no fieldbus, no wiring.

That virtual PLC exposes its variables through the **CODESYS gateway**, a network service that development tools use to read and write a running controller. This simulator speaks that gateway protocol directly, over a TCP socket to port 1217.

The exchange runs about five times per second. The simulator sends its sensor readings to the PLC, the PLC decides what the valves and motor should do, and those commands come back. That loop is what industrial control actually is, and here it runs entirely inside one computer.

Speaking to the gateway directly cost more effort than the alternatives, and it was chosen for a specific reason. OPC UA would require configuring a server inside the PLC project, and Modbus would require mapping every signal to a register number by hand and maintaining that mapping in two places. Both add a setup step that can fail quietly, before the student has written a single line of logic. With the gateway, a variable added to the PLC's global variable list is simply there, by name.

The wire format is written up byte by byte in [`docs/CODESYS_GATEWAY_PROTOCOL.md`](docs/CODESYS_GATEWAY_PROTOCOL.md), including which constants are understood and which are values that were found to work.

### Two failures the protocol client had to survive

Request and response are matched only by a sequence number the gateway echoes back. A client that assumes the next frame off the socket is its reply will work perfectly until the first time it is not, and after that it stays one cycle behind forever, reporting stale values without ever raising an error.

Two defences handle this. A response declaring an implausible payload length means the stream is no longer aligned to a frame boundary, so the cycle is abandoned rather than trusted. A reply carrying an older sequence number is read in full, so the stream stays aligned, and then discarded until the awaited frame arrives.

Reading the stale frame completely before discarding it is the part that is easy to get wrong. Dropping only its header would leave the payload in the buffer and guarantee the desynchronisation it was meant to fix.

---

## The signals, and why they look strange

An industrial sensor does not report 82 °C. It reports a current between 4 and 20 milliamps, and the receiving hardware converts that to a whole number between 4000 and 20000. The student's program has to do the conversion back.

That convention exists for a reason worth understanding. The lower bound is 4 mA rather than 0, which is called a **live zero**. A healthy sensor reading its absolute minimum still draws 4 mA, so a reading of zero cannot be a real measurement. It can only mean a broken wire. Choosing 0 to 20 mA instead would make a cut cable indistinguishable from a genuine zero.

This simulator uses the same convention, so the arithmetic a student learns here is the arithmetic they will use on real equipment.

There are 23 signals in total, named the way instrumentation is named on a real plant:

| Kind | Count | Direction | Examples |
|---|---:|---|---|
| **Analogue input** | 6 | simulator to PLC | Temperature 0–150 °C, pressure 0–6 bar, level, pH, dissolved oxygen, motor current |
| **Analogue output** | 3 | PLC to simulator | Steam valve opening, cooling valve opening, agitator speed |
| **Digital input** | 10 | simulator to PLC | Six valve position switches, agitator running feedback, high level, high pressure, high temperature |
| **Digital output** | 4 | PLC to simulator | Two feed valves, drain valve, agitator |

![Tag table](screenshots/05-tag-table.png)

The tag table shows both numbers side by side while the process runs. Temperature reads 130 °C and 17867 at the same moment, and `4000 + 130/150 × 16000` is 17867. Watching that relationship hold while the value moves teaches the conversion faster than the formula does.

Two details in that list are there because real plants have them. The **valve position switches** report whether a valve has actually finished moving, so a student learns that commanding a valve open is not the same as it being open. The **high-level, high-pressure and high-temperature switches** are separate hardware from the analogue sensors, which is how real safety systems are built, so that a failed transmitter cannot disable the protection.

The full list, exported by the application itself, is in [`docs/reactor_tags.txt`](docs/reactor_tags.txt). The student pastes it straight into Machine Expert.

---

## What the simulator computes

Everything below exists to make the reactor respond correctly to something a student might do. The list is long because a process that only models temperature would teach a student that only temperature matters.

| Behaviour | How it is modelled |
|---|---|
| **Reaction rate** | Arrhenius, `k = 10⁷ · exp(−6000 / T)`, multiplied by both reactant concentrations. Rate rises steeply with temperature, which is what makes runaway possible |
| **Contents of the vessel** | Moles of reactant A, reactant B and product tracked separately, with feed inflow, consumption by reaction, and outflow at whatever concentration is present |
| **Temperature** | Heat in from steam, heat out through cooling, heat released by the reaction, heat lost to the room, integrated against a thermal capacity that grows with liquid level. A half-full vessel heats twice as fast as a full one |
| **Delay before heat arrives** | Steam heat passes through a 25-step delay line before it reaches the temperature. Opening a valve does not change the temperature in the same instant, and a student tuning a controller has to account for that |
| **Pressure** | Rises with the square of temperature increase, plus a term for dissolved product, hard-limited at 5.5 bar where the relief valve opens |
| **pH** | Follows the running balance between the acid feed and the base feed, lagged by three seconds |
| **Dissolved oxygen** | Gas transfer into the liquid minus consumption by the reaction. Saturation falls as temperature rises while transfer improves with agitation, so two effects pull in opposite directions |
| **Motor current** | Derived from speed, seal wear, fill level, and viscosity, and viscosity itself rises as product accumulates |
| **Valve movement** | Feed valves take about 1.4 seconds to travel, control valves move at 45 % per second, and position is reported through the limit switches |
| **Draining** | Outflow proportional to the square root of level, following Torricelli's law, so a nearly empty tank drains slowly |
| **Heat exchanger fouling** | Reduces heat transfer by up to 40 %, so the same valve opening delivers less duty as deposits build |
| **Agitator seal wear** | Adds drag, which shows up in motor current before it shows up anywhere else |

### Why the PLC never sees the true values

The model keeps its internal state separate from the numbers it publishes. Every published reading is a lagged, noisy version of the truth.

This matters for teaching. A student who writes `IF temperature > 78 THEN close steam` with no hysteresis will watch that bit switch on and off rapidly as noise carries the reading back and forth across the threshold. They then learn why a deadband exists from the process itself, rather than from being told.

### Faults that can be armed deliberately

Three of them, each breaking something different.

**Cooling failure** cuts heat transfer on the cooling side to 35 %, which is the standard route to a runaway.

**Agitator seizure** drops the motor to 15 % of commanded speed while its current *rises* by 8 amps, and dissolved oxygen decays because mixing has stopped. This is the useful one for teaching. The obvious interlock tests whether the agitator was commanded on but is not running, and this fault defeats it, because the agitator is running. It is running badly. Catching it requires reading the current, which is what a real diagnostic would do.

**Contamination** introduces an acid offset that pushes the batch out of its pH specification with no other visible cause.

---

## The built-in course

![Guide contents](screenshots/06-guide-contents.png)

Twelve chapters in Indonesian, written for a reader who has never seen a PLC. The full text is in [`docs/PANDUAN_PLC_PEMULA.md`](docs/PANDUAN_PLC_PEMULA.md).

1. What a PLC is, and what this simulator is, introduced by comparison with cooking in a large pot
2. The four kinds of signal, described from the PLC's point of view
3. Reading analogue values, covering the 4000 to 20000 convention and the conversion in both directions
4. All 23 signals
5. The batch recipe as a sequence of steps, each with the condition for moving to the next
6. Interlocks, and why safety logic is written above recipe logic
7. Setting up the Machine Expert project, click by click
8. Connecting to the simulated PLC, with a troubleshooting table
9. Writing the ladder program, using the scaling function block
10. A first hands-on exercise in manual mode
11. Glossary
12. The complete program, all 18 networks, annotated

![Scaling chapter](screenshots/07-guide-scaling.png)

The order is deliberate rather than encyclopaedic. Chapter 3 derives the scaling formula by hand and then tells the student to stop doing that and use the library block, so understanding comes before tooling. Chapter 8 has them establish the connection before writing complicated logic, so a connection failure is never mistaken for a logic bug. Chapter 10 has them drive the reactor by hand before automating it, because automating a process you have not felt produces guesswork.

![Ladder chapter](screenshots/08-guide-ladder.png)

Chapter 9 documents a trap that costs beginners an afternoon. The scaling block outputs a decimal number, the signal variable holds a whole number, and CODESYS converts whole to decimal silently while refusing to convert decimal to whole. The chapter states this in bold, beside the diagram that needs it.

Chapter 12 ends with a section listing three defects in its own reference program: a sensor scaled to the wrong maximum, three alarm switches copied into the program but never actually evaluated, and a finish condition that leaves the batch repeating forever.

Leaving them there is the point. A reference program that documents its own faults gives the student something to find, and finding it is the exercise.

---

## Running it

Requires Windows and the .NET 8 Desktop Runtime.

```bash
ReactorSimulator.exe
```

The physics run with no PLC attached and the manual control panel stays live, which covers chapter 10 and needs nothing else installed.

For connected mode: in Machine Expert enable `Online > Simulation`, build the project, log in, start the PLC, then press CONNECT in the simulator. Manual control locks out the moment the PLC takes over, so there is never any doubt about which side is driving.

---

## Does the degradation show up downstream?

Fouling and seal wear were in the model from the start, so it was worth asking whether a detector built for entirely different equipment could see them.

Four hundred simulated batches from this reactor were fed to the anomaly detectors from [machine-health-monitor](https://github.com/muqsithanif/machine-health-monitor), a separate project that models bearing failure and had never seen this data. Fouling grew the heat-up time by 51.5 %, and all three detectors caught it more than 120 batches before the process left specification.

The interesting result came from the healthy control machine, the one serviced on a fixed schedule so it never degrades. The EWMA control chart that wins the original study raised false alarms on 37 % of its batches, while Isolation Forest, which loses badly there, raised them on 0.8 %.

The reason is understandable rather than accidental. Servicing every ten batches makes wear climb and reset, climb and reset. A control chart is built to detect a small persistent shift, and a maintenance sawtooth is a small persistent shift repeated, so the chart reports the maintenance schedule as a fault.

The full write-up is in [`experiments/README.md`](experiments/README.md), including the first version of the study whose design was wrong and the number that gave it away.

> One caveat belongs with that result. In the application as shipped, fouling and seal wear never actually advance, because the batch counter they depend on is never incremented anywhere in the code. The headless study mode owns that counter, which is what makes the study possible. This is a defect in the original application rather than something lost in recovery, and it was verified against the compiled assembly.

---

## Source

VB.NET on .NET 8, WinForms, with no third-party dependencies at all. The process diagram, the trend chart, the sliders and the gauges are drawn with the graphics library built into the framework rather than taken from a charting package.

| File | Role |
|---|---|
| `ReactorModel.vb` | The process itself: reaction, energy balance, delays, degradation |
| `MeSimGatewayEngine.vb` | The CODESYS gateway protocol, over a raw socket |
| `ReactorMeLink.vb` | Polling loop, cycle and error counters, signal binding |
| `ReactorRegisterMap.vb` | Signal definitions, scaling in both directions, list export |
| `PidCanvas.vb` | The process diagram: pipes, vessel, valve states, liquid colour, bubbles, trend |
| `MainForm.vb` | Application shell, manual controls, PLC lockout |
| `HelpForm.vb` | The twelve-chapter course |
| `TagTableForm.vb` | Live signal table with raw and engineering values together |
| `HeadlessRun.vb` | Batch study mode, used to generate the degradation data |

> **The original project folder was lost.** This source was recovered from the compiled application by decompilation. It builds and runs:
>
> ```bash
> dotnet build src/ReactorSimulator.vbproj -c Release
> ```
>
> Reaching that took four build attempts and exposed thirteen classes of decompiler defect, three found by reading the code and ten found by the compiler. One of them was a dropped pair of parentheses that introduced a buffer overrun the shipped application does not have.
>
> The comments are gone permanently, because a compiled program does not store them. [`src/RECOVERY.md`](src/RECOVERY.md) lists every defect, what was verified against the compiled output, and one mistake introduced during the recovery itself.

---

## Limits

**One reactor, one recipe.** The vessel, the signal list, and the batch sequence are fixed. A second exercise means editing code rather than changing configuration.

**The chemistry is representative rather than a specific reaction.** Rate constants and heats of reaction were chosen so the failure modes are visible within a lab session. A runaway that took eight hours would be accurate and useless for teaching.

**One controller, one application.** The gateway connection assumes a single simulated PLC running a single program, which covers the teaching setup and nothing beyond it.

**Windows only,** because the interface is built on WinForms.

---

## Documentation

- [`docs/PANDUAN_PLC_PEMULA.md`](docs/PANDUAN_PLC_PEMULA.md) — the complete twelve-chapter course, in Indonesian
- [`docs/CODESYS_GATEWAY_PROTOCOL.md`](docs/CODESYS_GATEWAY_PROTOCOL.md) — the wire protocol, byte by byte
- [`docs/reactor_tags.txt`](docs/reactor_tags.txt) — the signal list, exported by the application
- [`experiments/README.md`](experiments/README.md) — the degradation detection study
- [`src/RECOVERY.md`](src/RECOVERY.md) — how the source was recovered, and what that cost

---

Built by [Muqsit Muhammad Hanif](https://github.com/muqsithanif) · muqsithanif29@gmail.com
