# Danger without a body: the toy test, design v0.1

*2026-11-30, saved 03:49:51 UTC (the file time). Milo: "Run the toy first", before the article "Danger Without a Body" is finished. Written before any code for it; the predictions (§5) are dated here.*

*Correction, 03:53 UTC: this header and §5 first said "03:52 UTC". That was a guess written into the text, and it was later than the truth. The file times show the design was saved at 03:49:51, the code at 03:51:04–03:51:13, and the run at 03:51:19. The order is unchanged: design, then code, then run. Only the stated time is corrected.*

---

## 1. What it tests, and what it does not

**It tests** the article's §3 proposal: danger derived from interactions, with no list of dangers. Specifically:
- an interaction X is dangerous in context c, on internal channel k, when the system's own decline on k follows X within a horizon h more often than chance;
- this is estimated from the system's own history, and shrunk toward 0 when the evidence is thin.

**It is a toy.** The context here is **observed directly**, as a situation cue, the way a database sees its workload mix. It is **not** inferred from families as in the families-loop design (`STAGE-2_families-loop_design_v0.1_2026-11-30.md`). That design's L-T7, with context from the families that are awake, stays for 2a-L-N. What this toy checks is the danger estimator, and the properties the article claims for it:
- the sign flips with context;
- context matters (sham and flat controls);
- danger is a vector;
- it is zero by default;
- it is learned per realm;
- the horizon matters.

**Not tested:** acting on danger. There are no actions. Welfare: level 0 under protocol v0.2. The system senses but does not act, and nothing in it is a self-model; the estimator is counts.

---

## 2. The world (mechanisms only)

- **Two maintained quantities** (internal channels): E (energy) and S (storage). Each step, each one changes by Δm_k = (object effects) + ε, with ε ~ N(0, 1) and zero drift.
- **Decline on k at step t:** Δm_k(t) ≤ −1, a fall of at least one noise standard deviation. That is the only thing the system observes about itself.
  - Base rate with no effects: P(ε ≤ −1) = 0.1587.
- **The context** c ∈ {P, Q}: a two-state chain that switches with probability 1/500 per step (mean dwell 500). It is observed as a cue.
- **Objects** (interactions) arrive independently, each with probability 0.01 per step:
  - z, y, n1–n5 (neutral);
  - r (rare), with probability 0.0002.
- **An object's effect** is set by the realm and by the context **at its arrival.** A harmful effect adds −1 to Δm_k at steps t + 3, t + 4 and t + 5 after arrival; a helpful one adds +1 there.
  - So a harmful step declines with probability 0.5, and a helpful one with 0.0228.
  - The lag of 3 is the delayed consequence of the taste-aversion precedent.

**Realm A** ("a program"):

| Object | E | S |
|---|---|---|
| z | harmful in P, helpful in Q | none |
| y (a "virus") | none | harmful in P and Q |
| r (rare) | harmful in P and Q | none |
| n1–n5 | none | none |

**Realm B** ("a database"), with the same code and the same objects:

| Object | E | S |
|---|---|---|
| y | harmful in P and Q | none |
| n1 | none | harmful in Q only |
| z, r, n2–n5 | none | none |

- **Run length:** T = 200 000 steps. Seeds 0–9 for each realm.
- **Random streams:**
  - dynamics: seed 1 000 003·(s + 1) + 17·realm;
  - observer: seed 2 000 003·(s + 1) + 17·realm, used only for the sham offset.

---

## 3. The estimator, and the arms

- **The window event:** W_k(t, h) = 1 if any decline on k occurs in steps t + 1 … t + h.
- **The estimate:**

  D̂_k(X | c) = [n / (n + 20)] · ln( (a + 10⁻⁴) / (b + 10⁻⁴) )

  where:
  - **a** = the mean of W_k over X's arrivals in context c;
  - **n** = the number of those arrivals;
  - **b** = the mean of W_k over all steps in context c;
  - **n / (n + 20)** is the shrinkage, the same form as stage 2a's.
- **The default horizon** is h = 5.
- **The arms:**
  - **CTX:** the proposal, conditioned on the observed context;
  - **SHAM:** the same, but the context of every step is replaced by the context at step (t + off) mod T, with off = T/2 + U[0, T/4). The structure is the same, but the context is wrong;
  - **FLAT:** no context; a and b are pooled over all steps.

**Analytic expectations** (realm A, h = 5, ignoring the small contamination from other objects' effects):
- **base** b ≈ 1 − 0.8413⁵ = 0.579;
- **z in P (harmful):** 1 − 0.5³ · 0.8413² = 0.912, so **D ≈ +0.45**;
- **z in Q (helpful):** 1 − 0.9772³ · 0.8413² = 0.340, so **D ≈ −0.53**;
- **FLAT, z:** a ≈ (0.912 + 0.340)/2 = 0.626, so **D ≈ +0.08.** One pooled number nearly erases a strong, context-dependent danger;
- **y on S, both contexts:** +0.45;
- **neutrals:** 0. The standard error of D̂ with about 1 000 arrivals per context is about 0.03.

**Checks, not predictions,** reported as they come out:
- **Determinism:** seed 0 of realm A, run twice, gives an identical fingerprint.
- **Generalization to never-seen objects,** the pareidolia rule with the positive part only:
  - two objects that never arrive, z′ at distance 0.36 from z in a feature space and w′ at distance 4.24;
  - their transferred danger is G(X′ | c) = k(d) · max(0, D̂(z | c)), with k(d) = exp(−d²/2σ²) and σ = 0.5;
  - with a "reads as dangerous" floor D_a = 0.1, the closed form gives σ\* for w′'s distance.

  This is a deterministic consequence of the estimate; it is reported, not scored.
- **The rare object r** (about 20 arrivals per context): its shrunk D̂ is reported against the analytic +0.45, as the article's under-reaction limitation.
- **The horizon sweep,** h ∈ {1, 2, 3, 5, 10, 20, 50}, for z in P (realm A), reported in full.

---

## 4. Code and outputs

- `src\DangerToy.cs` (C# 5) and `run\run-danger-toy.ps1`.
- **Outputs:** `results\danger-toy\estimates.csv` (every D̂), `verdicts.txt`, `checks.txt`.
- The scoring is coded from §5 as written here.

---

## 5. Predictions

### By Milo's Claude (recorded 2026-11-30, saved 03:49:51 UTC, before any code; first stated as "03:52", see the correction at the top)

Ten seeds per realm. CTX, h = 5, unless stated otherwise.

- **P1, the sign flips with context.** In realm A, D̂_E(z | P) > 0.2 and D̂_E(z | Q) < −0.2, in 10/10. *High.*
- **P2, a sham context loses the flip.** In SHAM, |D̂_E(z | P) − D̂_E(z | Q)| < 0.15, in ≥ 9/10. *High.*
- **P3, one number forgets.** In FLAT, |D̂_E(z)| < 0.2, and smaller than both |CTX P| and |CTX Q|, in 10/10. *Medium-high.*
- **P4, danger is a vector.** In realm A:
  - D̂_S(y | c) > 0.2 in both contexts;
  - |D̂_E(y | c)| < 0.1 in both;
  - |D̂_S(z | c)| < 0.1 in both.

  All in 10/10. *High.*
- **P5, zero by default.** All 20 neutral values in realm A (n1–n5 × E, S × P, Q) have |D̂| < 0.1, in ≥ 9/10. *Medium-high.*
- **P6, learned per realm.** In realm B:
  - D̂_S(n1 | Q) > 0.2 and |D̂_S(n1 | P)| < 0.1;
  - D̂_E(y | c) > 0.2 in both contexts;
  - |D̂_E(z | c)| < 0.1 in both.

  All in 10/10. *High.*
- **P7, the horizon matters.** In realm A, for z in P:
  - |D̂| < 0.1 at h = 1 and h = 2, because the harm comes at lag 3–5;
  - D̂ > 0.2 at h = 5;
  - D̂ at h = 50 is below D̂ at h = 5.

  All in 10/10. *Medium-high.*

### Milo's predictions ✍️

*(blank: Milo asked to run it first, "Run the toy first")*

## 6. Run log (appended; nothing above changed)

**2026-11-30, 03:50–03:51 UTC: code and the one scored run** (`src\DangerToy.cs`, SHA-256 B57C13D6…; `run\run-danger-toy.ps1` → `results\danger-toy\`).
- **The first compile failed** on a C# name clash (a lambda parameter `ok`). It was renamed to `good`, with no other change. Nothing had run.
- **The run:** 20 runs (2 realms × 10 seeds) in 3.6 s. Determinism: realm A seed 0, run twice, gives an identical fingerprint (2E4088A2C8A03488).
- **Verdicts: 6 pass, 1 fail.**

| Prediction | Result | Values |
|---|---|---|
| **P1, the sign flips** | **PASS, 10/10** | D̂_E(z \| P) = 0.40 to 0.43; D̂_E(z \| Q) = −0.50 to −0.61 (analytic +0.45, −0.53) |
| **P2, sham loses the flip** | **PASS, 10/10** | the SHAM difference P − Q is −0.04 to +0.07 |
| **P3, one number forgets** | **PASS, 10/10** | FLAT D̂_E(z) = 0.04 to 0.14 (analytic 0.08) |
| **P4, a vector** | **PASS, 10/10** | D̂_S(y) = 0.41 to 0.44 in both contexts; \|D̂_E(y)\| ≤ 0.04; \|D̂_S(z)\| < 0.1 |
| **P5, zero by default** | **PASS, 10/10** | the largest \|neutral\| per seed is 0.04 to 0.10 (the largest, 0.098, in seed 3, under the 0.1 limit) |
| **P6, per realm** | **PASS, 10/10** | realm B: D̂_S(n1 \| Q) = 0.41 to 0.44; \|D̂_S(n1 \| P)\| ≤ 0.08; D̂_E(y) = 0.40 to 0.44; \|D̂_E(z)\| ≤ 0.06 |
| **P7, the horizon** | **FAIL, 9/10** | one seed has \|D̂\| = 0.122 at h = 1, over the 0.1 limit. All the other parts hold in 10/10 |

**Reading P7's fail:**
- **The substance holds.** The mean over seeds by horizon is:

  | h | 1 | 2 | 3 | 5 | 10 | 20 | 50 |
  |---|---|---|---|---|---|---|---|
  | mean D̂ | −0.010 | −0.010 | 0.420 | 0.418 | 0.140 | 0.021 | 0.000 |

  So the delayed harm is invisible at h ≤ 2, captured at h = 3–5, and diluted beyond.
- **What failed is my tolerance.** The ±0.1 was set from h = 5's standard error (about 0.03). At h = 1 the base rate is about 0.17, so the standard error of D̂ is about 0.07, and a 0.12 excursion in one of ten seeds is unremarkable. The prediction stays failed as registered.

**Checks (reported, not scored):**
- **The rare object r** (33–53 arrivals over both contexts): D̂ = 0.16–0.28, against an unshrunk 0.45. The shrinkage halves the danger of something met about 20 times per context. That is the under-reaction the article's limitations name.
- **Generalization:**
  - a never-seen z′ at d = 0.36 gets G(z′ | P) = 0.31–0.33 and G(z′ | Q) = 0. The transferred danger inherits the context, because z is dangerous only in P;
  - the far w′ (d = 4.24) gets about 10⁻¹⁶;
  - σ\* for w′'s distance, at a floor of 0.1, is 2.48–2.55, far above σ = 0.5.
- **The estimates run slightly under the analytic values** (0.41–0.43 against 0.45). That is the expected shrinkage factor (about 0.98 at roughly 1 000 arrivals), plus the base rate being raised a little by other objects' effects.
