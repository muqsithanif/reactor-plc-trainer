# About this source

**Read this before judging the code style, and before trying to build it.**

The original project folder was lost. What survived was a Debug build — `ReactorSimulator.dll`, its `.pdb`, and the runtime config. The code in this directory was **recovered from that build by decompilation**, not restored from a backup.

That makes it faithful in logic and useful to read, but it is **not the text that was originally written**.

## What was done

- Decompiled with [dnSpyEx](https://github.com/dnSpyEx/dnSpy) 6.6.0, targeting **Visual Basic** — the language the project was actually written in.
- The portable PDB shipped alongside the assembly, so local variable names survived. Without it, everything would read `V_0`, `V_1`, `V_2`.
- 734 lines of `' Token: 0x…` / `' RVA: …` decompiler annotations were stripped.

## What is missing, permanently

**Every comment.** Comments are not stored in a compiled assembly. Whatever reasoning the original author wrote down is gone, and no tool can bring it back.

**Original statement structure.** The compiler rewrote it and the decompiler rewrote it again. Where the original probably read `If temp > limit Then`, this reads:

```vb
Dim flag7 As Boolean = Me.ActiveAnomaly = ReactorModel.AnomalyMode.Runaway
If flag7 Then
```

Those `flag2`, `flag7`, `flag14` names were invented by the decompiler. They were not in the source.

**Original file layout.** The PDB names eight source files; the decompiler emitted fourteen, splitting out nested types into files of their own.

## Known defects in the recovered text

These were found by scanning the output and checking the disputed ones against the IL. They are listed rather than quietly patched, because each one is a claim that deserves to be checkable.

### Fixed — verified against IL

**`ReactorModel.vb`, trend ring buffer.** The decompiler emitted:

```vb
Me.TrendHead = Me.TrendHead + 1 Mod 300
```

In VB, `Mod` binds tighter than `+`, so that means `TrendHead + (1 Mod 300)`, i.e. `TrendHead + 1` — the index never wraps, and a 300-element array is overrun after 300 ticks. The original IL is `add.ovf` followed by `rem`, which is `(TrendHead + 1) Mod 300`.

**The parentheses were in the original source. The decompiler dropped them.** Restored, with a comment.

This one matters beyond itself: it is proof that decompiler output cannot be trusted as-is, and that the running application does not have this bug.

### Fixed — meaning-preserving rewrites

**`__ByRef(Of T)` pseudo-syntax.** 6 sites across 4 files. Not VB at all — it is how dnSpy renders a compound assignment to a field. `Me._nA` in `ReactorModel`, the sequence counter in `MeSimGatewayEngine`, the cycle and error counters in `ReactorMeLink`, and three bubble fields in `PidCanvas` collapse to ordinary `+=` / `-=`.

The `PidCanvas` case needed a check before it was safe: the decompiler introduced local copies (`bubble`, `bubble2`, `bubble3`) of the object being mutated. `Bubble` is declared `Class`, so those copies are aliases and the rewrite holds. Had it been `Structure`, they would have been copies and removing them would have silently changed behaviour.

**Compiler-generated lambda caching.** 11 sites across 3 files, all the same shape: a static field holding a cached `EventHandler`, populated on first use. `$` is not a legal VB identifier character, so it could never have been written this way. Writing the lambda inline restores it.

There is a small confirmation that this rewrite is right. In each of the three forms, the header close button has a `MouseEnter` and a `MouseLeave` handler side by side. `MouseEnter` captures `Me.C_ERR`, so the compiler could not cache it and the decompiler left it as a plain inline lambda. `MouseLeave` uses a literal colour, so it *was* cached and came back as the twelve-line block. After the rewrite the two read identically — which is obviously how they were written.

## Build status

**Not verified to compile.** There is no .NET 8 SDK on the machine this recovery was done on — only the runtime — so no build was attempted. Claiming it builds without having built it would be worth less than saying nothing.

No known artefacts remain: a scan for `__ByRef` and `_Closure$__` comes back clean. That is a weaker statement than "it builds", and it is deliberately the only one being made.

The shipped binary runs correctly; that is a separate fact, and the screenshots in this repository were taken from it.

## What to do with this

Treat it as a readable, accurate record of what the application does — good enough to study the process model, the scaling arithmetic, or the gateway protocol, and good enough to continue development from after the two artefact classes above are cleaned up.

Do not treat it as the author's code style. That was lost with the comments.
