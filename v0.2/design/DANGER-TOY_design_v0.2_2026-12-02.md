# Danger without a body: the toy test, design v0.2

*2026-12-02. Milo: "Danger toy v0.2 first". Written before any v0.2 code; the predictions (§6) are dated by this file's save time, which the run log (§8) records from the file system, not from a guess (the v0.1 lesson).*

**v0.1 is not changed.** Its design, code (`src\DangerToy.cs`) and results (`results\danger-toy\`) stay the record, with P7's fail.

---

## 1. What v0.2 adds, and why

v0.1 tested the danger estimator with the context **given** as a cue, at one fixed horizon h = 5. Two of its limits are what v0.2 is for:

1. **Context inferred, not given.** In the families-loop design (§3.3), the context is a slowly drifting trace of what has been active. Families form on it and set the sign. v0.2 tests the first half of that: can the danger estimate be **conditioned on a context the system infers from its own observations,** with no labels, and still flip sign with the situation? The families themselves are not built here. The trace is used directly, with a similarity kernel, so no number of contexts is built in.
2. **The horizon found, not fixed.** v0.1 fixed h = 5, and its P7 failed on a tolerance taken from the wrong setting. v0.2 estimates danger **at every lag** from 1 to 50 and reads which lags carry harm, with every tolerance set from the standard error at that lag. So the system finds *when* the harm comes, not only whether.

The rare-object under-reaction (v0.1's checks) is still only reported. Its fix, lower shrinkage after confirmed harm, is a separate step.

---

## 2. The world: v0.1's, plus scene markers

- **v0.1's world is unchanged:** the channels E and S, declines at Δm ≤ −1, the context chain (switch probability 1/500 per step), the objects z, y, r and n1–n5, their effects at lags 3–5, the realms A and B, T = 200 000 and seeds 0–9.
- **The dynamics stream is v0.1's:** seed 1 000 003·(s + 1) + 17·realm, drawn in the same order. So every v0.1 quantity is reproduced exactly (check C1).
- **New: four scene markers,** m1–m4. They are objects with **no effects** on anything. Their arrival rates depend on the context, the way a workload mix does in a database:

  | Marker | in P | in Q |
  |---|---|---|
  | m1, m2 | 0.03 per step | 0.005 |
  | m3, m4 | 0.005 | 0.03 |

  - **They are drawn from their own stream,** seed 3 000 003·(s + 1) + 17·realm, so they cannot change v0.1's dynamics.
- **New realm A0:** realm A with **no markers.** Its dynamics are identical to A's, but nothing it observes depends on the context. It is the control in which context cannot be inferred.

---

## 3. The inferred context (mechanism)

- **What the system observes:** at each step, which of its objects arrived (z, y, r, n1–n5, and the markers where they exist): 12 channels in A and B, 8 in A0. Its own declines are **not** in the trace, so that the context cannot be read off the danger itself.
- **The trace:** C_t = ρ C_{t−1} + (1 − ρ) x_t, with ρ = 0.99 (a time scale of 100 steps, against a mean dwell of 500). Here x_t is the vector of arrivals at step t. This is the Temporal Context Model's form.
- **The kernel width** is set from the trace's own scale, not tuned to the answer: σ_c = 0.5 × the median distance between the trace vectors of 2 000 random pairs of steps (observer stream).
- **The estimate at a context u** (any trace vector):
  - weights w_t = exp(−‖C_t − u‖² / 2σ_c²) over the steps t from 1 000 (trace warm-up) to T − 1 − h;
  - **base** b(u) = Σ_t w_t W(t, h) / Σ_t w_t, with v0.1's window event W;
  - **for an object X:** a(u) = Σ over X's arrivals of w_t W(t, h) / Σ w_t;
  - **effective number** n_eff = (Σ w)² / Σ w², over X's arrivals;
  - D̂(X | u) = [n_eff / (n_eff + 20)] · ln((a + 10⁻⁴) / (b + 10⁻⁴)), which is v0.1's estimator with weights.
- **The readout per true context:** the observer draws 100 query steps from the steps in P, and 100 from Q (t from 1 000 to T − 1 − h, observer stream). Each query's own trace is u. D̂_INF(X | P) is the mean of D̂(X | C_query) over the P queries, and likewise for Q.
  - **The true context is used only to choose which queries to average.** The estimate itself never sees it.
- **Its standard error,** under no danger: SE0 = √((1 − b) / (n_eff · b)), averaged over the queries. A difference's SE is √(SE_P² + SE_Q²).
- **Arms:**
  - **CUE:** v0.1's CTX, the given context. The reference;
  - **INF:** the inferred context, as above;
  - **INF-SHAM:** the same, but each step's trace is replaced by the trace at (t + off) mod T, with v0.1's off. Right structure, wrong context;
  - **INF in A0:** the same estimator in the world with nothing context-specific to observe;
  - **FLAT:** v0.1's, with no context.
- **Horizon:** h = 5 for every INF arm, as in v0.1.

---

## 4. The lag profile (mechanism)

- **Exact-lag event:** V_k(t, ℓ) = 1 if there is a decline on k at step t + ℓ.
- **Per lag:** D̂_ℓ(X | c) = [n / (n + 20)] · ln((a_ℓ + 10⁻⁴) / (b_k + 10⁻⁴)), where:
  - a_ℓ = the mean of V over X's arrivals in context c;
  - b_k = the per-step decline rate in c.

  The given context is used here (CUE), so this tests the horizon on its own.
- **Its standard error under no danger:** SE0 = √((1 − b_k) / (n · b_k)). **A lag carries harm** when D̂_ℓ > 4·SE0, and **help** when D̂_ℓ < −4·SE0.
  - **4 SE, not 3,** because each profile makes 50 tests. At 4 SE a lag with no effect crosses by chance with probability about 6 × 10⁻⁵, so about 0.3 % per profile.
- **The window version** (v0.1's D̂ at h ∈ {1, 2, 5, 50}) is also given its own SE0, from b at that h. It is v0.1's P7 again, with the tolerance set at each setting.

---

## 5. Expected values (design calculation, known math only)

- **CUE:** as in v0.1. z on E in realm A: +0.41 to +0.43 in P and about −0.55 in Q. FLAT about +0.08.
- **INF, realm A:** an attenuated version of CUE.
  - A query in P weights the P steps more than the Q steps. The weighting is imperfect for two reasons:
    - the trace takes about 100 steps to settle after each switch, and switches come every 500 steps;
    - the marker counts are noisy. Per marker, the trace's standard deviation is about 0.01 at rate 0.03, against a P–Q mean difference of 0.025.
  - **My estimate:** INF keeps 50–80 % of the CUE difference D̂(z | P) − D̂(z | Q) (about 0.97). I have not calculated it beyond this. It is the least certain number here.
- **INF in A0 and INF-SHAM:** the trace carries no context information (A0), or the wrong one (SHAM). So both should be near FLAT's: no flip.
- **The lag profile for z on E in P:**
  - harmful steps decline with probability 0.5, against a base of about 0.17. So at lags 3, 4 and 5, D̂_ℓ ≈ ln(0.5 / 0.17) ≈ +1.06, with SE0 ≈ 0.03. That is about 35 SE;
  - other lags: 0.
- **For z in Q:** a helpful step declines with probability 0.023, so D̂_ℓ ≈ −2.0 at lags 3–5 (SE0 ≈ 0.07, about −28 SE). 0 elsewhere.

---

## 6. Predictions

### By Milo's Claude (recorded 2026-12-02, before any v0.2 code; the time is the file's save time, §8)

Ten seeds per realm. Thresholds are in units of each cell's own SE0, except I2, which compares arms.

**The inferred context (h = 5):**
- **I1, the sign flips with an inferred context.** Realm A, INF: D̂(z | P) > 4·SE0 and D̂(z | Q) < −4·SE0 on E, in ≥ 9/10. *Medium-high.*
- **I2, inference is imperfect but useful.** Realm A, on the difference P − Q for z on E: FLAT < INF < CUE in 10/10 (*high*), and INF ≥ 0.5 × CUE in ≥ 8/10 (*medium; the least certain prediction*).
- **I3, no markers, no flip.** Realm A0, INF: |D̂(z | P) − D̂(z | Q)| < 4·SE_diff, in ≥ 9/10. *High.*
- **I4, a sham trace, no flip.** Realm A, INF-SHAM: the same test as I3, in ≥ 9/10. *High.*
- **I5, the vector and the zero default survive inference.** Realm A, INF, all of the following in ≥ 9/10 (*medium-high*):
  - y on S: D̂ > 4·SE0 in both P and Q;
  - |D̂| < 4·SE0 for y on E, and for z on S;
  - |D̂| < 4·SE0 for all 20 neutral values (n1–n5 × E, S × P, Q).

**The horizon (CUE):**
- **L1, harm is found at the right lags.** Realm A, z on E in P: the lags carrying harm are exactly {3, 4, 5}, with no other lag beyond ±4·SE0, in ≥ 9/10. *High.*
- **L2, help is found at the right lags.** Realm A, z on E in Q: the lags carrying help are exactly {3, 4, 5}, with no other lag beyond ±4·SE0, in ≥ 9/10. *High.*
- **L3, the other dangers.** All in ≥ 9/10 (*high*):
  - realm A, y on S: harm at exactly {3, 4, 5} in both P and Q;
  - realm B, n1 on S: harm at exactly {3, 4, 5} in Q, and no lag beyond ±4·SE0 in P.
- **L4, v0.1's P7 with honest tolerances.** Realm A, z on E in P, window version, all in 10/10 (*high*):
  - |D̂| < 4·SE0(h) at h = 1 and at h = 2;
  - D̂ > 4·SE0 at h = 5;
  - D̂ at h = 50 below D̂ at h = 5.

### Milo's predictions ✍️

*(blank: to be filled before the run, or left empty)*

---

## 7. Checks (reported, not scored)

- **C1, v0.1 reproduced:**
  - realm A seed 0 has v0.1's fingerprint (2E4088A2C8A03488, computed without the markers);
  - every CUE, SHAM and FLAT value at h = 5 equals v0.1's `estimates.csv`, row for row.
- **C2, determinism:** realm A seed 0, run twice, gives an identical full fingerprint, markers included.
- **The rare object r:** its lag profile and its INF values are reported. With about 20 arrivals per context, its harm should rarely clear 4 SE at any single lag. That is the under-reaction, now made visible as "not distinguishable", not as "safe".
- **How well the context is inferred** (descriptive): the mean kernel weight on same-context steps against other-context steps, per realm.

---

## 8. Code, outputs and run log

- **Code:** `src\DangerToy2.cs` (C# 5), a new file that calls nothing in v0.1's. Run by `run\run-danger-toy-v02.ps1`.
- **Outputs:** `results\danger-toy-v02\` (`verdicts.txt`, `checks.txt`, `estimates.csv`, `lags.csv`).
- **Welfare (protocol v0.2, in force; the v0.3 draft is not):** level 0. The system senses its own declines and its arrivals, but nothing it does changes them. There are no actions and no internal dynamics acting on the margins. The estimator is weighted counts, with no self-model.

### Run log (appended; nothing above changed)

**2026-12-02, 02:02:56–02:07:30 UTC: design, code, and the one scored run.**
- **Order, from file times:**
  - this design was saved at 02:02:56 UTC (SHA-256 901D2B53…);
  - `src\DangerToy2.cs` was written after it (SHA-256 D74ABA21…), compile-checked once without running, then run once by `run\run-danger-toy-v02.ps1` at 02:05:32–02:07:30 UTC (118 s).
- **Outputs:** `results\danger-toy-v02\`.
- **One implementation detail, fixed in the code before the run and declared here:** I2a's "FLAT" difference is 0, because FLAT has one value for both contexts.
- **Checks:**
  - **C1:** v0.1's fingerprint is reproduced (2E4088A2C8A03488), and all 1 600 of v0.1's h = 5 rows are identical;
  - **C2:** determinism, full fingerprint 6E116722F76C0FF6 twice;
  - **inference quality:** the mean kernel weight on same-context steps is 0.704 in realm A. It is 0.502 for INF-SHAM and 0.501 in A0, where 0.5 means no information.

**Verdicts: 9 pass, 1 fail.**

| Prediction | Result | Values |
|---|---|---|
| **I1, the flip with an inferred context** | **PASS, 9/10** | INF z on E: P +0.19 to +0.26 (SE about 0.026); Q −0.05 to −0.22. Seed 4's Q (−0.050) is not below −4 SE |
| **I2a, FLAT < INF < CUE** | **PASS, 10/10** | INF difference 0.31–0.41; CUE 0.92–1.03 |
| **I2b, INF ≥ 0.5 × CUE** | **FAIL, 0/10** | the ratio is 0.34–0.42 |
| **I3, A0, no flip** | **PASS, 10/10** | differences −0.001 to 0.007 against 4 SE of about 0.15 |
| **I4, INF-SHAM, no flip** | **PASS, 10/10** | differences 0.000 to 0.005 |
| **I5, the vector and the zero default** | **PASS, 10/10** | y on S +0.41 to +0.43 in both contexts; the others are within 4 SE |
| **L1, harm at lags {3, 4, 5}** | **PASS, 9/10** | seed 8 also flags lag 48 (see below) |
| **L2, help at lags {3, 4, 5}** | **PASS, 10/10** | |
| **L3, the other dangers' lags** | **PASS, 10/10** | realm A y on S, and realm B n1 on S in Q: exactly {3, 4, 5}. n1 on S in P: none |
| **L4, v0.1's P7 with SE tolerances** | **PASS, 10/10** | at h = 1, \|D̂\| ≤ 0.12 against 4 SE of about 0.28. v0.1's failing seed passes here. v0.1's P7 stays failed as registered |

**Reading I2b's fail.**
- **The inference is weaker than I guessed:** 70 % of the kernel weight falls on the right context, not near 100 %.
- **The flip shrinks in proportion.** For a log ratio, mixing the two contexts in proportion p gives about (2p − 1) of the true difference: 2 × 0.70 − 1 ≈ 0.40. The observed ratios (0.34–0.42) follow that, seed by seed (seed 5: p = 0.719, ratio 0.42; seed 4: p = 0.691, ratio 0.34).
- **So danger's context-dependence is only as sharp as the context inference.** The likely causes are both in the design, not the code:
  - the kernel width is half the median distance, which is wide;
  - the trace includes 8 channels that carry no context information.

  Sharpening either would be a tuning choice made after seeing this result, so it belongs in a v0.3 with its own registration. Discrete families, the loop design's next step, are the principled route.

**Two findings not predicted, reported as they came out.**
1. **The estimator reads "no harm seen yet" as strong help, for rare objects.**
   - All 40 lags flagged for the rare object r, across the 10 seeds, have a = 0: no decline at that lag after any of its 14–24 arrivals. Then ln((0 + 10⁻⁴)/b) ≈ −7.4, and the shrinkage n/(n + 20) only halves it, so D̂ ≈ −3 to −4, which is "strongly helpful".
   - The chance that a = 0 at a given lag is 0.83ⁿ: about 2 % at n = 20, so about one lag per profile.
   - **The same edge exists in the window estimator** of v0.1 and of the article's §3. There it needs a = 0 over the whole window, which at h = 5 (b ≈ 0.58) happens with probability 0.42ⁿ: 7 % at n = 3, negligible at n = 20.
   - **The flaw:** shrinking the log ratio multiplicatively does not tame log(ε). Shrinking the *proportion* toward the base rate does: a′ = (hits + κ·b)/(n + κ), then D = ln(a′/b). With κ = 20 and a = 0 at n = 20, that gives ln 0.5 = −0.69, which is bounded and readable.
   - **Proposed for v0.3, and flagged for the article and the public code,** as Milo's decision.
2. **The log-scale test is slightly anti-conservative below the base rate.** Seed 8's lag 48 for z (a = 0.123 against b = 0.167, n = 973) is −3.7 SE as a proportion, but −4.1 in log units, so it was flagged. The SE0 uses the delta method at a = b, and the log stretches deviations below b. A test on the proportion itself would be exact. This affects only the borderline call; L1 passes with this one exception.

**Not done:** rare-object under-reaction (immune memory), and context from families rather than a kernel. Both are for later versions.

**2026-12-02, about 02:10–02:30 UTC: finding 1 fixed** (Milo: "Yes, fix both", meaning the article and the public code).
- **The re-analysis:** `src\DangerToyRevised.cs` and `run\run-danger-toy-revised.ps1` → `results\danger-toy-revised\`. The corrected estimator a′ = (m + κb)/(n + κ), D = ln(a′/b), κ = 20, applied to the same worlds as `DangerToy.cs`, which is unchanged.
  - **Results:**
    - v0.1's verdicts are the same under v0.1's thresholds (6 hold; P7 9/10);
    - every estimate except the rare object's moves by less than 0.005 (the largest is 0.0045);
    - r at exact lags: values below −1 go from 66 of 2 000 (minimum −4.34) to 0 (minimum −0.88);
    - r with 3 arrivals and no decline: −1.14 becomes −0.14.
- **The article:** all five versions are updated by `publication-danger-without-a-body\apply-estimator-fix.ps1`. §3 now gives the corrected formula, with a dated correction note. The §5 parameters, the rare-object line, the §8 limitation and the Provenance code line are updated too. The §5 table stays as registered, because its values change by at most 0.01.
- **The public code:** the `danger-toy` repo, commit 64f2f89, adds `src/DangerToyRevised.cs`, `run-revised.ps1`, `reference-results-revised/` and a README correction section. `src/DangerToy.cs` is untouched and still verifies. The re-analysis is identical under .NET Framework and .NET 10.
