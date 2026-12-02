<p align="center"><img src="assets/logo.png" width="120" alt="Psychopompus logo"></p>

# Danger toy

Code, pre-registered design and results for the toy test in **"Danger Without a Body"** (*Peligro sin cuerpo*), by Enguelberth Jiménez Mora, November 2026: https://psychopompus.substack.com

A system observes only its own **declines** on two maintained quantities, plus a situation cue. Danger is estimated as a shrunk, context-conditioned log ratio:

    D̂_k(X | c) = [ n / (n + 20) ] · ln[ (a + 1e-4) / (b + 1e-4) ]

where:
- **a** is the fraction of object X's arrivals in context c that were followed by a decline on channel k within h = 5 steps;
- **b** is the same fraction over all steps in c;
- **n** is the number of X's arrivals in c.

There is no list of dangers. Seven predictions were registered before the code was written. Six held; the seventh (the horizon) failed on a tolerance, and it is reported as failed.

## Correction, 2 December 2026: the estimator above has a zero-count edge

**The problem.** The formula above shrinks the *logarithm*. When no decline at all has followed a rarely met object (a = 0), ln(1e-4 / b) is about −7 to −9, and the factor n / (n + 20) only scales it. So "no harm seen yet" reads as "strongly protective":
- three arrivals with no decline give −1.13 at h = 5;
- at single-step lags, the rare object reads below −1 in 66 of 2 000 values, down to −4.34.

A follow-up test found this (the toy's v0.2, not part of this release).

**The corrected estimator** shrinks the *proportion* toward the base rate, then takes the log:

    a' = (m + 20 · b) / (n + 20),    D̃_k(X | c) = ln( a' / b )

Here m is the number of X's arrivals followed by a decline. It is still zero with no evidence and approaches the full log ratio with plenty. With a = 0 it is bounded: ln(20 / (n + 20)), so −0.14 at n = 3 and −0.69 at n = 20.

**What it changes in the published results: nothing that matters.**
- Re-analysed with the corrected estimator, every estimate except the rare object's moves by less than 0.005.
- The rare object moves from +0.16–0.28 to +0.17–0.32.
- Every verdict is the same.
- See `src/DangerToyRevised.cs`, `run-revised.ps1` and `reference-results-revised/`.

**What is unchanged:** `src/DangerToy.cs` is still the exact file of the registered run, with its hash, and `verify.ps1` still checks it. The article ("Danger Without a Body", §3) states the corrected form, with a correction note.

## Contents

| Path | What it is |
|---|---|
| `src/DangerToy.cs` | the simulation, the estimator and the scoring. **This is the exact file that produced the published results** (SHA-256 `B57C13D6F7E0C7B845926F53564515267A72ECE05A7791DBC434026395C211B1`). Plain C# 5, no packages |
| `src/Program.cs` | a command-line entry point, added for this release. It only calls `DangerToy.RunAll` and writes the three outputs (with `revised`, it runs the re-analysis instead) |
| `src/DangerToyRevised.cs` | **added 2026-12-02:** the corrected estimator, re-analysing the same simulated worlds (see the correction above) |
| `run-revised.ps1`, `reference-results-revised/` | **added 2026-12-02:** the Windows runner for the re-analysis, and its outputs |
| `design/DANGER-TOY_design_v0.1_2026-11-30.md` | the design and the predictions, published **unedited**. §1–§5 were written before any code; §6 (the run log) was appended after the run |
| `reference-results/` | the published outputs: `verdicts.txt` (scored predictions), `checks.txt` (reported, not scored), `estimates.csv` (every estimate) |
| `run-danger-toy.ps1` | Windows runner. Needs nothing beyond Windows PowerShell. This is how the published results were produced |
| `DangerToy.csproj` | for `dotnet run` on any OS with the .NET SDK |
| `verify.ps1` | compares a run with `reference-results/`, ignoring the run-stamp line |

## Run it

**Windows, nothing to install** (a few seconds):

    powershell -NoProfile -ExecutionPolicy Bypass -File run-danger-toy.ps1
    powershell -NoProfile -ExecutionPolicy Bypass -File verify.ps1

**The re-analysis with the corrected estimator** (Windows):

    powershell -NoProfile -ExecutionPolicy Bypass -File run-revised.ps1

**Any OS, with the .NET SDK (8 or later):**

    dotnet run -c Release -- results
    dotnet run -c Release -- revised results-revised

To compare, use `verify.ps1` under PowerShell 7 (`pwsh`). On another OS, compare `results/` with `reference-results/` by hand, ignoring each file's last "Run at" line.

**What was checked before release (Windows):**
- **the runner above:** byte-identical to the reference;
- **a .NET Framework build** (`csc.exe`): byte-identical;
- **a .NET 10 build:** the same values. Two printed numbers differ only in their last digit or in the sign of zero. .NET Framework and .NET Core round exact ties differently (0.578125 prints as 0.57813 or 0.57812), and they print a tiny negative as "0.000" or "-0.000". `verify.ps1` reports such lines as formatting-only.

`DangerToy.csproj` itself was not built on the release machine, which has .NET runtimes but no SDK. The same two source files were compiled directly against .NET 10 instead.

## Notes on the design file

- **It is published as written,** because it holds the predictions registered before the code.
- **"Milo"** is the author.
- **"Milo's Claude"** is the AI assistant (Claude, by Anthropic) that wrote the registered predictions, as the article's Provenance says. The author's own prediction slot was left blank at his request.
- **Labels such as "stage 2a", "2a-L-N", "protocol v0.2"** and the families-loop design refer to unpublished project documents. Nothing in the toy depends on them.
- **The design's time was corrected after the run** (03:52 → 03:49:51 UTC, the file time). The correction is disclosed at its top. The order stayed design, then code, then run.
- **The code's header comment still says "03:52 UTC".** It is left unchanged, so the file keeps the hash of the published run.

## Licence

MIT: see `LICENSE`.

## Citing

Jiménez Mora, E. (2026). *Danger Without a Body: what is at stake for a system that maintains itself, and how it could learn what threatens it from its own interactions.* Substack, November 2026. Code: this repository.
