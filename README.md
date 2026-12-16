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

A follow-up test found this: the toy's v0.2, now in `v0.2/` (see below).

**The corrected estimator** shrinks the *proportion* toward the base rate, then takes the log:

    a' = (m + 20 · b) / (n + 20),    D̃_k(X | c) = ln( a' / b )

Here m is the number of X's arrivals followed by a decline. It is still zero with no evidence and approaches the full log ratio with plenty. With a = 0 it is bounded: ln(20 / (n + 20)), so −0.14 at n = 3 and −0.69 at n = 20.

**What it changes in the published results: nothing that matters.**
- Re-analysed with the corrected estimator, every estimate except the rare object's moves by less than 0.005.
- The rare object moves from +0.16–0.28 to +0.17–0.32.
- Every verdict is the same.
- See `src/DangerToyRevised.cs`, `run-revised.ps1` and `reference-results-revised/`.

**What is unchanged:** `src/DangerToy.cs` is still the exact file of the registered run, with its hash, and `verify.ps1` still checks it. The article ("Danger Without a Body", §3) states the corrected form, with a correction note.

## Toy v0.2, 2 December 2026: the context inferred, and the lag profile

In v0.1 the situation is **given** as a cue. v0.2 asks whether the system can find it itself.
- **The world:** v0.1's, unchanged, plus four "scene markers" with no effects, whose arrival rates differ between the two situations.
- **What the system tracks:** a slowly drifting trace of its own arrivals. Its declines are not in the trace.
- **How it weighs its history:** each moment is weighted by how similar its trace is to the current one. No labels are used.
- **The horizon:** it also estimates danger at every single lag from 1 to 50, with each tolerance set from that lag's own standard error.

The design, with ten predictions, was saved before the code (`v0.2/design/`, run log appended). Nine held and one failed.

**What held:**
- the sign of z's danger still flips with the inferred situation (9/10 seeds);
- a sham trace, and a world with no markers, show no flip (10/10 each);
- danger stays a vector and stays zero by default (10/10);
- the harmful lags are found at exactly 3, 4 and 5 (9/10 and 10/10);
- v0.1's failed horizon prediction, redone with per-setting tolerances, holds (10/10). v0.1's P7 stays failed as registered.

**What failed:** the prediction that the inferred flip would keep at least half the strength of the cued one held in 0 of 10 seeds. It kept 34–42 %.
- About 70 % of the weighting fell on the right situation, and a log ratio mixed in proportion p keeps about 2p − 1 of the difference.
- So the context-dependence of danger is only as sharp as the context inference.

The run also found the estimator's zero-count edge, which led to the correction above.

**To run it** (Windows, about 2 minutes):

    powershell -NoProfile -ExecutionPolicy Bypass -File v0.2\run-v02.ps1

This compares the outputs with `v0.2/reference-results/` and checks that v0.2 reproduces every one of v0.1's h = 5 estimates.

`v0.2/src/DangerToy2.cs` is the exact file of the run (SHA-256 `D74ABA218ABAE33CB5C712F7A81E55E19D45847346B27F4A421DCB31040D98E1`). It uses v0.1's estimator form, so its rare-object lag values show the zero-count edge described above.

## Toy v0.3, 2 December 2026: the first encounter

**The question:** how is the first encounter with an unknown danger paid for, when there is no list of dangers?

**The world:**
- Interaction types keep turning over: about 400 per run, each new one a first encounter.
- At each arrival the system **engages or avoids**. An avoided arrival has no effect and teaches nothing.
- It decides with the corrected estimator, plus a **novelty prior:** a never-met type starts at p₀ = b + δ(1 − b).
  - **N:** a neutral prior, δ = 0;
  - **F25 and F50:** neophobic priors, δ = 0.25 and 0.5, which avoid new things but sample them 10 % of the time;
  - **TRAP:** δ = 0.25 with no sampling.
- **Two worlds:** DANGEROUS (60 % of new types harmful, 5 % helpful) and BENIGN (the reverse).

The design, with five predictions, was saved before the code (`v0.3/design/`, run log appended). **Three held, and two failed.**

**What held:**
- **Neophobia makes first encounters cheaper,** about 7 times fewer harms in a harmful type's first 5 arrivals (10/10 seeds in each world).
- **It costs helpful engagements** (10/10).
- **It pays in the dangerous world and costs heavily in the benign one** (10/10 each).

**What failed:**
- **Learned safety:** helpful types' engagement rose from about 0.14 to about 0.49, but one seed rose by 0.296 against the registered 0.3 (9/10).
- **"More fear, fewer first harms"** (5/10 and 6/10). Doubling the prior changed nothing on first encounters.
  - Under a threshold rule, both priors avoid new types and meet them only through sampling.
  - **So the sampling rate, not the strength of the fear, sets the first-encounter cost.** Stronger fear only slows learned safety.

**Checks:**
- With no sampling, no new type is ever engaged, so nothing is ever learned to be safe (the avoidance trap).
- In the extreme dangerous world, avoiding everything new scores best of all.

**To run it** (Windows, a few seconds):

    powershell -NoProfile -ExecutionPolicy Bypass -File v0.3\run-v03.ps1

`v0.3/src/DangerToy3.cs` is the exact file of the run (SHA-256 `A2301E94BFB4BBFCA9B72ED4BD6E94FA49B60B9A7A931B0AA3C095BE446F12D9`).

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
| `article-images/` | the article's cover and its four table images, in English and Spanish (PNG) |
| `verify.ps1` | compares a run with `reference-results/`, ignoring the run-stamp line |
| `v0.3/` | **added 2026-12-02:** toy v0.3 (the first encounter: a novelty prior, engage or avoid): `src/DangerToy3.cs`, the unedited `design/`, `reference-results/` and `run-v03.ps1`, which runs it and compares |
| `v0.2/` | **added 2026-12-02:** toy v0.2 (the inferred context and the lag profile): `src/DangerToy2.cs`, the unedited `design/`, `reference-results/` and `run-v02.ps1`, which runs it and compares |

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
