# About this source

**Read this before judging the code style.**

The original project folder was lost. What survived was a Debug build: `ReactorSimulator.dll`, its `.pdb`, and the runtime config. The code in this directory was recovered from that build by decompilation, not restored from a backup.

It is faithful in logic and useful to read. It is not the text that was originally written.

## Build status

**It compiles, and the resulting application runs.**

```
dotnet build src/ReactorSimulator.vbproj -c Release
Build succeeded. 9 Warning(s) 0 Error(s)
```

Verified on .NET SDK 8.0.424. The rebuilt binary launches, renders the P&ID identically to the original, and runs its physics loop: the trend strip fills over 25 seconds and dissolved oxygen relaxes from 97% to 100%, which is what `doSat = 100 − 0.6·(T − 25)` gives at 25 °C.

Getting there took four rounds and exposed ten more decompiler defects that a source-level scan had missed. The compiler found every one of them.

## What was done

- Decompiled with [dnSpyEx](https://github.com/dnSpyEx/dnSpy) 6.6.0, targeting **Visual Basic**, the language the project was written in.
- The portable PDB shipped alongside the assembly, so local variable names survived. Without it, every local would read `V_0`, `V_1`, `V_2`.
- 734 lines of `' Token: 0x…` and `' RVA: …` annotations stripped.

## What is missing, permanently

**Every comment.** A compiled assembly does not store them. Whatever reasoning the original author wrote down is gone, and no tool recovers it.

**Original statement structure.** The compiler rewrote it and the decompiler rewrote it again. Where the original probably read `If temp > limit Then`, this reads:

```vb
Dim flag7 As Boolean = Me.ActiveAnomaly = ReactorModel.AnomalyMode.Runaway
If flag7 Then
```

The names `flag2`, `flag7`, `flag14` were invented by the decompiler.

**Original file layout.** The PDB names eight source files; the decompiler emitted fourteen, splitting nested types into files of their own.

---

## Defects found and fixed

Thirteen classes in total. Three were caught by scanning the text, ten by the compiler.

### Verified against the IL

**Operator precedence in the trend ring buffer.** The decompiler emitted:

```vb
Me.TrendHead = Me.TrendHead + 1 Mod 300
```

In VB, `Mod` binds tighter than `+`, making that `TrendHead + (1 Mod 300)`, which is `TrendHead + 1`. The index never wraps and a 300-element array is overrun after 300 ticks. The original IL is `add.ovf` followed by `rem`, which is `(TrendHead + 1) Mod 300`.

**The parentheses were in the original source and the decompiler dropped them.** The shipped application does not have this bug.

This one matters beyond itself. It is proof that decompiler output cannot be trusted as written.

### Found by scanning the source

| Sites | Defect | Fix |
|---:|---|---|
| 6 | `__ByRef(Of T)` pseudo-syntax, which is not VB. dnSpy renders a compound assignment to a field this way | Restored to `+=` / `-=` |
| 11 | Compiler-generated lambda caching (`_Closure$__.$I21-2`). `$` is not a legal VB identifier character | Collapsed back to inline lambdas |

The `PidCanvas` case needed a check first. The decompiler introduced local copies (`bubble`, `bubble2`, `bubble3`) of the object being mutated. `Bubble` is declared `Class`, so those copies alias the same instance and the rewrite holds. Had it been `Structure`, removing them would have silently changed behaviour.

### Found by the compiler

| Sites | Defect | Error |
|---:|---|---|
| 1 | `TargetFramework` written as `net8.0`; the PDB records `net8.0-windows`, and WinForms requires the platform suffix | NETSDK1136 |
| 1 | `RootNamespace` left set while every source file declares `Namespace ReactorSimulator`, so the compiler nested it twice into `ReactorSimulator.ReactorSimulator` | BC30002, BC30420 |
| 1 | A string `Select Case` emitted as `<PrivateImplementationDetails>.ComputeStringHash` plus a nested binary search over hash values | BC31151 and 5 more |
| 1 | `$VB$Local_connected`, a compiler-generated local for a lambda capture | BC30203, BC30037 |
| 1 | `<DesignerGenerated()>` copied onto both halves of a partial class | BC30663 |
| 4 | `NotInheritable Module`. VB modules are sealed implicitly; this is how the decompiler reads the sealed flag on the IL | BC31052 |
| 3 files | The `My` namespace emitted as source. The VB compiler generates it, so the decompiled copy collides with the generated one | BC36015 |
| 19 | VB's implicit function return variable declared as an explicit local (`Dim ParseValues As Integer()` inside `Function ParseValues`) | BC30290 |
| 1 | `Exit For` inside a `While` block, left over from the decompiler's `GoTo Block_4` reconstruction | BC30096 |
| 1 | `Me._pollThread = AddressOf Me.PollLoop`, with the `New Thread(...)` construction dropped | BC30581 |

The string `Select Case` deserves a note. The VB compiler turns a switch over string literals into a hash-based jump table, and the decompiler reproduced the jump table rather than the switch. Reading it back meant walking the binary search tree and collecting the ten leaves. The recovered tag order matches `docs/reactor_tags.txt` exactly, which is a reasonable sign the original ordering was preserved.

### One defect introduced during recovery

Removing the `__ByRef` block in `ReactorModel` deleted a `Dim ptr` declaration that five later statements still used. The compiler caught it (BC30451, six sites) and the fix was the same compound-assignment rewrite applied to those statements.

Worth recording, because it is the exact failure mode this document warns about: a meaning-preserving rewrite that reaches further than intended.

## The `My` folder

`My/MyApplication.vb`, `My/MyComputer.vb`, and `My/MyProject.vb` are present and excluded from compilation. The VB compiler generates them, and `MyType=WindowsFormsWithCustomSubMain` in the project file asks it to generate the same ones the original build used. They are kept as a record of what the decompiler produced.

## Changes since recovery

The recovered version matched the original window. These later changes affect only the interface:

- Labels, log messages and the exported tag list are in English. The beginner's guide is still in Indonesian.
- In the process diagram, the instruments no longer overlap the steam valve, and pressure is shown in bar.
- The trend uses the instrument ranges (0–150 °C, pH 0–14). With the earlier ranges of 20–95 °C and pH 3.5–7.5, high temperatures and low pH values were drawn outside the chart.

The process model and the gateway protocol were not changed.

## What to do with this

Treat it as an accurate record of what the application does, and as a working base to continue development from. It compiles, it runs, and it behaves like the original.

Do not treat it as the author's code style. That was lost with the comments.
