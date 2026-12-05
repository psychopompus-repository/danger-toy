# Danger without a body: the toy test, design v0.3 (the first encounter)

*2026-12-02. Milo: "Toy v0.3 first". Written before any v0.3 code. The predictions (§6) are dated by this file's save time, which the run log (§8) records from the file system.*

**Why v0.3.** Milo watched his kitten approach a still-lit cigarette ash: slowly, then a sudden retreat with a strange face. That raised the question the article left nearly unexamined: **how is the first encounter with an unknown danger paid for?**
- **The article's §3** takes the "accepted window of vulnerability": with no innate list, the first harmful encounter is paid in full.
- **Animals do better without a list:** they treat novelty itself as mildly suspect, and the suspicion fades with safe exposures (neophobia and learned safety; `publication-danger-without-a-body\FIRST-ENCOUNTER_notes_2026-12-01.md`).
- **That is a prior on novelty, not on objects.** v0.3 tests it.

**v0.1 and v0.2 are not changed.**

---

## 1. What it tests, and what it does not

**It tests a novelty prior in the corrected estimator** (the article's §3; `DangerToyRevised.cs`). With a′ = (m + κ·p₀)/(n + κ) and D̂ = ln(a′/b):
- **Neutral** (v0.1, v0.2 and the article): p₀ = b. A never-met interaction starts at D̂ = 0.
- **Neophobic:** p₀ = b + δ(1 − b), with δ > 0. A never-met interaction starts slightly dangerous, D̂₀ = ln(p₀/b) > 0. The prior fades as safe evidence accumulates. It is the same for every new interaction: **no list.**

**For the prior to matter, the system must choose.** At each arrival it engages or avoids. An avoided arrival has no effect, and teaches nothing. So v0.3, unlike v0.1 and v0.2, **acts** (welfare, §7).

**Not tested:**
- context (there is one situation);
- vectors (one channel);
- social learning;
- graded approach.

Each is for later.

---

## 2. The world

- **One maintained quantity, E,** as in v0.1. Each step it changes by Δ = (effects of engaged arrivals) + ε, with ε ~ N(0, 1). **A decline is Δ ≤ −1.**
- **Interaction types turn over.**
  - At any time there are **K = 8 active types**. Each arrives with probability 0.01 per step.
  - A type **retires after 40 arrivals** and is replaced by a **new, never-met type**, so each run meets about 400 types, each starting as a first encounter.
- **A new type's valence** is drawn from the world's distribution:
  - **harmful:** an engaged arrival adds −1 to Δ at lags 3, 4 and 5, as in v0.1;
  - **helpful:** it adds +1 at those lags;
  - **neutral:** it adds nothing.
- **Two worlds:**

  | World | harmful | helpful | neutral |
  |---|---|---|---|
  | **DANGEROUS** | 0.60 | 0.05 | 0.35 |
  | **BENIGN** | 0.05 | 0.60 | 0.35 |

- **T = 200 000 steps,** seeds 0–9 for each world.
- **Random streams:**
  - world (arrivals and valences): seed 3 000 017·(s + 1) + 31·world;
  - noise: seed 4 000 037·(s + 1) + 31·world;
  - sampling decisions: seed 5 000 011·(s + 1) + 31·world + 7·arm.

  The world and noise streams are **shared across arms** (common random numbers), so arms are compared on the same arrivals.

---

## 3. The estimator and the decision (causal, online)

- **Horizon** h = 5. The window event W(t) = 1 if any decline occurs in steps t + 1 … t + h.
  - An arrival, or a step, enters the counts **only once its window has closed** (current time > t + h). Nothing is estimated from the future.
- **b:** the fraction of all closed steps with W = 1.
- **For type X:** n = its engaged arrivals with closed windows, and m = how many of them had W = 1.
  - **Avoided arrivals are not counted:** nothing was experienced.
- a′ = (m + κ·p₀)/(n + κ), with **κ = 20**, p₀ = b + δ(1 − b), and **D̂(X) = ln(a′/b)**.
- **The decision at each arrival of X:**
  - **engage if D̂(X) < θ = 0.1;**
  - otherwise **engage with probability ε_s = 0.1 (sampling),** else avoid.

  Before 1 000 closed steps, b is not yet estimated; then every arrival is engaged, and that warm-up is the same in every arm.
- **The arms:**
  - **N** (neutral, δ = 0);
  - **F25** (δ = 0.25);
  - **F50** (δ = 0.5), each with ε_s = 0.1;
  - a check arm, **TRAP** (δ = 0.25, ε_s = 0): no sampling.

---

## 4. The readouts

Counts over all types that both start and retire within the run:
- **H:** harmful engagements;
- **G:** helpful engagements;
- **net = G − H,** since each engagement moves E by the same magnitude, 3 units of drift over three steps, in either direction;
- **H₅:** harmful engagements among each harmful type's **first 5 arrivals** (the first encounters);
- **learned safety:** the engagement rate of helpful types over their arrivals 1–10, against over 31–40.

---

## 5. Expected values (design calculation, rough)

Take b ≈ 0.6 (it depends on the arm and the world, and is estimated in the run). A harmful engaged arrival has a ≈ 0.91, a helpful one a ≈ 0.34 (v0.1's analytics), and θ means a′ > b·e^0.1 ≈ 0.663.

- **N, harmful type:** D̂ crosses θ after about 5 engagements. After that it is sampled at 0.1, so about 8–9 harms over 40 arrivals, and H₅ ≈ 5.
- **N, helpful type:** D̂ < 0 from the start, so it is engaged on all 40 arrivals.
- **F25:** p₀ ≈ 0.70, D̂₀ ≈ 0.15 > θ, so new types start avoided and are sampled at 0.1.
  - **Harmful:** about 4 harms over 40 arrivals, H₅ ≈ 0.5.
  - **Helpful:** it takes about 3 samples to fall below θ, at 0.1, so roughly 30 arrivals. About 10–15 engagements in all.
  - **Neutral:** it stays avoided (about 12 samples would be needed), at no cost.
- **Per type, net (G − H):**

  | | N | F25 |
  |---|---|---|
  | DANGEROUS | 0.05·40 − 0.6·8.5 ≈ −3.1 | 0.05·13 − 0.6·4 ≈ −1.8 |
  | BENIGN | 0.6·40 − 0.05·8.5 ≈ +23.6 | 0.6·13 − 0.05·4 ≈ +7.6 |

  So **neophobia pays where new things are mostly dangerous, and costs where they are mostly good.** That matches the ecology of neophobia.
- **These numbers are rough:** the learning is noisy, b moves with the arm, and sampling delays vary. The predictions below use only signs and generous margins.

---

## 6. Predictions

### By Milo's Claude (recorded 2026-12-02, before any v0.3 code; the time is the file's save time, §8)

Ten seeds per world. Comparisons are within a seed (the same arrivals and noise).

- **F1, the first encounter is cheaper.** In both worlds, H₅ is lower for F25 than for N, and lower for F50 than for N, in 10/10 seeds each. *High.*
- **F2, caution has a cost.** In both worlds, G is lower for F25 than for N, in 10/10. *High.*
- **F3, it depends on the world.** net(F25) > net(N) in DANGEROUS in ≥ 9/10, and net(F25) < net(N) in BENIGN in ≥ 9/10. *Medium.* This is the least certain prediction: it rests on §5's rough numbers.
- **F4, learned safety.** In BENIGN, under F25, helpful types' engagement rate over arrivals 31–40 exceeds their rate over arrivals 1–10 by at least 0.3, in 10/10. *Medium.*
- **F5, more fear, fewer first harms.** In both worlds, H₅(F50) ≤ H₅(F25), in ≥ 9/10. *Medium-high.*

### Milo's predictions ✍️

*(blank: to be filled before the run, or left empty)*

---

## 7. Checks (reported, not scored), and welfare

**Checks:**
- **The avoidance trap.** TRAP, with no sampling and δ = 0.25, engages no new type after warm-up. So H = G = 0 after warm-up, and nothing is learned. Fear kept up by avoidance never meets the evidence that would end it. This is a deterministic consequence, reported, not scored.
- **Determinism:** world 0, seed 0, arm N, run twice, gives the same fingerprint.
- **b** per arm and world.

**Welfare (protocol v0.2, in force; v0.3 draft and [EJ1] noted): level 0, by this reasoning.**
- **The system acts:** it engages or avoids. And the link from its own declines to its actions is learned (D̂). So it closes a loop with a self-formed link.
- **But nothing in it is at stake in the protocol's sense.** E has no floor, no upkeep and no dissolution. A decline is an event, not a loss of anything the system needs to persist. The system has no structures that can be lost, so level 1's first condition, "something it maintains (structures with upkeep and a dissolution hazard)", is not met.
- **Route B (indicators) does not apply:** none of §3.1's indicators is studied or readable here. The system is counts and a threshold, with no self-model and no state it can be in besides its counts.
- **A version that adds a floor to E** (dissolution when the store runs out) **would be level 1,** and would need a written review and stop conditions before its first run.
- **Stop conditions here:** the run is finite (T fixed). There are no saved states, and nothing is copied off the machine besides code and results.

---

## 8. Code, outputs and run log

- **Code:** `src\DangerToy3.cs` (C# 5), a new file. Run by `run\run-danger-toy-v03.ps1`.
- **Outputs:** `results\danger-toy-v03\` (`verdicts.txt`, `checks.txt`, `per-type.csv`).

### Run log (appended; nothing above changed)

**2026-12-02, 04:37:40–04:39:09 UTC: design, code, and the one scored run.**
- **Order, from file times:**
  1. this design was saved at 04:37:40 UTC (SHA-256 565F9957…);
  2. `src\DangerToy3.cs` was saved at 04:38:48 UTC (SHA-256 A2301E94…) and compile-checked once without running;
  3. it was run once by `run\run-danger-toy-v03.ps1`, finishing at 04:39:09 UTC (4.5 s).
- **Determinism:** fingerprint 6BAC0D3E0E9DD8E2, twice.

**Verdicts: 3 pass, 2 fail.** Means over 10 seeds:

| Prediction | Result | Values |
|---|---|---|
| **F1, the first encounter is cheaper** | **PASS,** 10/10 in each world | harms in a harmful type's first 5 arrivals, H₅: DANGEROUS N 1 064, F25 141, F50 145; BENIGN N 81, F25 12, F50 11. **About 7 times fewer** |
| **F2, caution has a cost** | **PASS,** 10/10 in each world | helpful engagements, G: DANGEROUS N 688 against F25 266; BENIGN N 9 394 against F25 2 993 |
| **F3, it depends on the world** | **PASS,** 10/10 in each world | net = G − H: DANGEROUS N −1 569, F25 −762 (neophobia **better**); BENIGN N 9 219, F25 2 905 (neophobia **far worse**) |
| **F4, learned safety** | **FAIL, 9/10** | the rise in helpful engagement, arrivals 31–40 against 1–10, under F25 in BENIGN: 0.30–0.41, but seed 8 gave 0.2963, below the 0.3 registered. The substance held (engagement of helpful types rose from about 0.1 to about 0.45). The threshold was set at the edge of §5's rough estimate |
| **F5, more fear, fewer first harms** | **FAIL,** 5/10 and 6/10 | H₅ for F50 is about the same as for F25 (145 against 141; 11 against 12) |

**Reading F5's failure.** This is the main lesson of v0.3, and it was not foreseen:
- **Under a threshold rule, the cost of first encounters is set by the sampling rate, not by the strength of the fear.**
  - Once the prior puts a new type above θ, both F25 and F50 avoid it, and both meet it only through ε_s = 0.1 sampling. So their first harms are the same.
- **What the stronger prior does change is learning safety:** it slows it.
  - F50's helpful engagement barely rises (0.0–0.1, against F25's 0.3–0.4).
  - Its G is a third of F25's (1 139 against 2 993 in BENIGN).
- **So more fear buys nothing on first encounters and costs heavily later.** In animal terms, how cautiously one approaches matters more than how afraid one is.

**Checks (reported, not scored):**
- **The avoidance trap holds:** with no sampling, no new type is ever engaged after warm-up, in any seed or world. The engagements counted for TRAP all come from the warm-up.
- **In DANGEROUS, TRAP has the best net of all arms** (−36). In a world this dangerous, avoiding everything new beats neophobia with sampling. The DANGEROUS world as designed (60 % harmful, 5 % helpful) is extreme. Neophobia's advantage over N is real, but avoiding everything does better still.
- **b moves with the arm:** BENIGN N 0.527 against F50 0.573. Engaging helpful things lowers the base rate of decline.
- **§5's rough numbers were close.** Per harmful type, N had about 9.5 harms (predicted 8.5) and F25 about 4.3 (predicted 4). H₅ per harmful type was 4.5 under N and 0.6 under F25 (predicted 5 and 0.5).

**Not done:**
- graded approach (smaller first exposures instead of all-or-none sampling);
- social learning;
- a world between the two extremes, to find where neophobia stops paying.

**Erratum, 2026-12-04 (appended; nothing above changed).** The F4 row and the README said helpful engagement "rose from about 0.1 to about 0.45". The pooled rates over the 10 seeds of BENIGN, F25, are **0.144** (arrivals 1–10) and **0.492** (arrivals 31–40), from `per-type.csv`. Per seed, they are 0.136–0.154 and 0.441–0.548. The verdict is unchanged: F4 failed 9/10, with seed 8's rise at 0.2963.