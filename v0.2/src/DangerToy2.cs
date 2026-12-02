// DangerToy2.cs - "danger without a body", the toy test v0.2 (design: world-os\DANGER-TOY_design_v0.2_2026-12-02.md, saved
// 02:02:56 UTC before this code). Adds to v0.1 (src\DangerToy.cs, untouched): (1) the context INFERRED from a drifting trace of
// the system's own observations (scene markers, a similarity kernel, no labels, no number of contexts), and (2) the LAG PROFILE:
// danger at every lag 1-50, each tested against its own standard error. v0.1's dynamics stream is reproduced exactly.
// Plain C# 5, no packages. Run: world-os\run\run-danger-toy-v02.ps1
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

public static class DangerToy2
{
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    public const int T = 200000, K = 2, Lag0 = 3, Lag1 = 5, H = 5, N0 = 20, MaxLag = 50, Warm = 1000, NQ = 100, NPairs = 2000;
    public const double PObj = 0.01, PRare = 0.0002, PSwitch = 1.0 / 500, Eps = 1e-4, Rho = 0.99, SeK = 4.0;
    // objects 0-7 are v0.1's; 8-11 are the scene markers m1-m4 (no effects)
    public static readonly string[] Objects = { "z", "y", "r", "n1", "n2", "n3", "n4", "n5", "m1", "m2", "m3", "m4" };
    public const int NDanger = 8;
    public static readonly double[,] MarkRate = { { 0.03, 0.005 }, { 0.03, 0.005 }, { 0.005, 0.03 }, { 0.005, 0.03 } };   // [marker, ctx]
    public static readonly string[] Chan = { "E", "S" };
    public static readonly string[] CtxName = { "P", "Q" };
    public static readonly string[] RealmName = { "A", "B", "A0" };   // A0 = realm A's dynamics with no markers

    public static int[,,] Effects(int realm)
    {
        var e = new int[NDanger, 2, K];
        if (realm == 0 || realm == 2) { e[0, 0, 0] = -1; e[0, 1, 0] = +1; e[1, 0, 1] = -1; e[1, 1, 1] = -1; e[2, 0, 0] = -1; e[2, 1, 0] = -1; }
        else { e[1, 0, 0] = -1; e[1, 1, 0] = -1; e[3, 1, 1] = -1; }
        return e;
    }

    public class Run
    {
        public int Realm, Seed, D; public byte[] Ctx; public bool[][] Decl; public List<int>[] Arr; public byte[] Sham; public int Off;
        public float[] Trace;            // T x D, the observed-arrival trace (markers included where they exist)
        public string FpV01, FpFull;
    }

    static double Gauss(Random r) { double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble(); return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2); }

    public static Run Simulate(int realm, int seed)
    {
        int sr = realm == 2 ? 0 : realm;                         // A0 uses realm A's streams
        bool marks = realm != 2;
        var R = new Random(1000003 * (seed + 1) + 17 * sr);      // v0.1's dynamics stream, same draws in the same order
        var Obs = new Random(2000003 * (seed + 1) + 17 * sr);    // v0.1's observer stream (sham offset first, as in v0.1)
        var Rm = new Random(3000003 * (seed + 1) + 17 * sr);     // the markers' own stream
        var eff = Effects(realm);
        int nObj = marks ? Objects.Length : NDanger;
        var run = new Run { Realm = realm, Seed = seed, D = nObj, Ctx = new byte[T], Decl = new bool[K][], Arr = new List<int>[Objects.Length] };
        for (int k = 0; k < K; k++) run.Decl[k] = new bool[T];
        for (int o = 0; o < Objects.Length; o++) run.Arr[o] = new List<int>();
        var pend = new double[K, T + Lag1 + 1];
        int c = 0;
        for (int t = 0; t < T; t++)
        {
            if (t > 0 && R.NextDouble() < PSwitch) c ^= 1;
            run.Ctx[t] = (byte)c;
            for (int o = 0; o < NDanger; o++)
            {
                double p = o == 2 ? PRare : PObj;
                if (R.NextDouble() < p)
                {
                    run.Arr[o].Add(t);
                    for (int k = 0; k < K; k++) { int s = eff[o, c, k]; if (s != 0) for (int lag = Lag0; lag <= Lag1; lag++) pend[k, t + lag] += s; }
                }
            }
            for (int k = 0; k < K; k++) run.Decl[k][t] = pend[k, t] + Gauss(R) <= -1.0;
            if (marks) for (int m = 0; m < 4; m++) if (Rm.NextDouble() < MarkRate[m, c]) run.Arr[NDanger + m].Add(t);
        }
        run.Off = T / 2 + Obs.Next(T / 4);
        run.Sham = new byte[T]; for (int t = 0; t < T; t++) run.Sham[t] = run.Ctx[(t + run.Off) % T];
        // the trace C_t = rho C_{t-1} + (1 - rho) x_t over the observed objects
        int D = nObj; run.Trace = new float[(long)T * D];
        var x = new double[D]; var cur = new double[D];
        var next = new int[D]; for (int o = 0; o < D; o++) next[o] = 0;
        for (int t = 0; t < T; t++)
        {
            for (int o = 0; o < D; o++) { x[o] = 0; var l = run.Arr[o]; while (next[o] < l.Count && l[next[o]] == t) { x[o] += 1; next[o]++; } }
            for (int o = 0; o < D; o++) { cur[o] = Rho * cur[o] + (1 - Rho) * x[o]; run.Trace[(long)t * D + o] = (float)cur[o]; }
        }
        unchecked
        {
            long h = 1469598103934665603L;                      // v0.1's fingerprint, exactly (objects 0-7 only)
            for (int t = 0; t < T; t++) { h ^= run.Ctx[t] | (run.Decl[0][t] ? 2 : 0) | (run.Decl[1][t] ? 4 : 0); h *= 1099511628211L; }
            for (int o = 0; o < NDanger; o++) foreach (int t in run.Arr[o]) { h ^= t; h *= 1099511628211L; }
            run.FpV01 = h.ToString("X16");
            for (int o = NDanger; o < Objects.Length; o++) foreach (int t in run.Arr[o]) { h ^= t; h *= 1099511628211L; }
            run.FpFull = h.ToString("X16");
        }
        return run;
    }

    static int[] Prefix(bool[] d) { var p = new int[d.Length + 1]; for (int i = 0; i < d.Length; i++) p[i + 1] = p[i] + (d[i] ? 1 : 0); return p; }
    static bool W(int[] pre, int t, int h) { return pre[t + h + 1] - pre[t + 1] > 0; }

    // v0.1's estimator, unchanged (CUE / SHAM / FLAT); used for check C1 and the window version of L4
    public static double Estimate(Run run, int[] pre, int h, int obj, byte[] ctxMap, int cval, out int n, out double a, out double b)
    {
        long bn = 0, bw = 0;
        for (int t = 0; t <= T - 1 - h; t++) if (ctxMap == null || ctxMap[t] == cval) { bn++; if (W(pre, t, h)) bw++; }
        b = bn == 0 ? double.NaN : (double)bw / bn;
        long an = 0, aw = 0;
        foreach (int t in run.Arr[obj]) if (t <= T - 1 - h && (ctxMap == null || ctxMap[t] == cval)) { an++; if (W(pre, t, h)) aw++; }
        n = (int)an; a = an == 0 ? double.NaN : (double)aw / an;
        if (an == 0) return 0.0;
        return (double)an / (an + N0) * Math.Log((a + Eps) / (b + Eps));
    }

    // ---- the inferred context (design section 3) ----
    static double Dist2(float[] tr, int D, long i, long j) { double s = 0; for (int o = 0; o < D; o++) { double d = tr[i * D + o] - tr[j * D + o]; s += d * d; } return s; }
    public class Inf { public double[,,] Dm, Se, Neff; public double SameW; public double SigmaC; }   // [obj, chan, ctx]
    // shift = 0: INF; shift = run.Off: INF-SHAM (every step's trace replaced by the trace at (t + off) mod T)
    public static Inf InferredContext(Run run, int[][] pre, Random Obs, int shift)
    {
        int D = run.D; float[] tr = run.Trace;
        // the kernel width from the trace's own scale: 0.5 x median pair distance over NPairs random pairs (observer stream)
        var ds = new double[NPairs];
        for (int i = 0; i < NPairs; i++) { int p = Warm + Obs.Next(T - Warm), q = Warm + Obs.Next(T - Warm); ds[i] = Math.Sqrt(Dist2(tr, D, p, q)); }
        Array.Sort(ds); double sigma = 0.5 * 0.5 * (ds[NPairs / 2 - 1] + ds[NPairs / 2]);
        double inv2s2 = 1.0 / (2 * sigma * sigma);
        // queries: NQ per true context, drawn from steps Warm..T-1-H whose true context matches (observer stream)
        var qs = new List<int>[2]; qs[0] = new List<int>(); qs[1] = new List<int>();
        while (qs[0].Count < NQ || qs[1].Count < NQ) { int t = Warm + Obs.Next(T - H - Warm); int cv = run.Ctx[t]; if (qs[cv].Count < NQ) qs[cv].Add(t); }
        int tEnd = T - 1 - H; int nSteps = tEnd - Warm + 1;
        var w = new double[nSteps];
        var res = new Inf { Dm = new double[NDanger, K, 2], Se = new double[NDanger, K, 2], Neff = new double[NDanger, K, 2], SigmaC = sigma };
        double sameW = 0;
        for (int cv = 0; cv < 2; cv++)
            foreach (int q in qs[cv])
            {
                long uq = (q + shift) % T;
                double sw = 0, swSame = 0; var bw = new double[K];
                for (int t = Warm; t <= tEnd; t++)
                {
                    long tt = (t + shift) % T;
                    double wt = Math.Exp(-Dist2(tr, D, tt, uq) * inv2s2); w[t - Warm] = wt; sw += wt;
                    if (run.Ctx[t] == cv) swSame += wt;
                    for (int k = 0; k < K; k++) if (W(pre[k], t, H)) bw[k] += wt;
                }
                sameW += swSame / sw;
                for (int o = 0; o < NDanger; o++)
                {
                    double sa = 0, sa2 = 0; var aw = new double[K];
                    foreach (int t in run.Arr[o]) if (t >= Warm && t <= tEnd) { double wt = w[t - Warm]; sa += wt; sa2 += wt * wt; for (int k = 0; k < K; k++) if (W(pre[k], t, H)) aw[k] += wt; }
                    double neff = sa2 > 0 ? sa * sa / sa2 : 0;
                    for (int k = 0; k < K; k++)
                    {
                        double b = bw[k] / sw, a = sa > 0 ? aw[k] / sa : double.NaN;
                        double d = sa > 0 ? neff / (neff + N0) * Math.Log((a + Eps) / (b + Eps)) : 0.0;
                        double se = neff > 0 ? Math.Sqrt((1 - b) / (neff * b)) : double.PositiveInfinity;
                        res.Dm[o, k, cv] += d / NQ; res.Se[o, k, cv] += se / NQ; res.Neff[o, k, cv] += neff / NQ;
                    }
                }
            }
        res.SameW = sameW / (2 * NQ);
        return res;
    }

    // ---- the lag profile (design section 4), given context ----
    public class Lag { public double[] Dl = new double[MaxLag + 1], Se = new double[MaxLag + 1], A = new double[MaxLag + 1]; public int N; public double B; }
    public static Lag LagProfile(Run run, int obj, int k, int cv)
    {
        var L = new Lag(); long bn = 0, bd = 0;
        for (int t = 0; t < T; t++) if (run.Ctx[t] == cv) { bn++; if (run.Decl[k][t]) bd++; }
        L.B = (double)bd / bn;
        var cnt = new long[MaxLag + 1]; int n = 0;
        foreach (int t in run.Arr[obj]) if (run.Ctx[t] == cv && t <= T - 1 - MaxLag) { n++; for (int l = 1; l <= MaxLag; l++) if (run.Decl[k][t + l]) cnt[l]++; }
        L.N = n;
        for (int l = 1; l <= MaxLag; l++)
        {
            L.A[l] = n == 0 ? double.NaN : (double)cnt[l] / n;
            L.Dl[l] = n == 0 ? 0.0 : (double)n / (n + N0) * Math.Log((L.A[l] + Eps) / (L.B + Eps));
            L.Se[l] = n == 0 ? double.PositiveInfinity : Math.Sqrt((1 - L.B) / (n * L.B));
        }
        return L;
    }
    // the set of lags beyond +-SeK SE; sign +1 = harm, -1 = help
    static string LagSet(Lag L, out bool allPos, out bool allNeg)
    {
        var s = new List<string>(); allPos = true; allNeg = true;
        for (int l = 1; l <= MaxLag; l++) if (Math.Abs(L.Dl[l]) > SeK * L.Se[l]) { s.Add(l.ToString(IC)); if (L.Dl[l] < 0) allPos = false; else allNeg = false; }
        return "{" + string.Join(",", s.ToArray()) + "}";
    }

    public static string RunAll(out string estimatesCsv, out string lagsCsv, out string v01compat, out string checks)
    {
        var est = new StringBuilder("realm,seed,arm,object,channel,context,D,SE0,n_eff\n");
        var lagc = new StringBuilder("realm,seed,object,channel,context,lag,n,a,b,D,SE0\n");
        var compat = new StringBuilder();
        var chk = new StringBuilder("Danger toy v0.2 checks (reported, not scored)\n");
        int i1 = 0, i2a = 0, i2b = 0, i3 = 0, i4 = 0, i5 = 0, l1 = 0, l2 = 0, l3 = 0, l4 = 0;
        var per = new StringBuilder();
        var hsW = new[] { 1, 2, 5, 50 };
        string fpA0first = null, fpFullA0 = null; double sameA = 0, sameA0 = 0, sameSh = 0;
        for (int realm = 0; realm < 3; realm++)
            for (int seed = 0; seed < 10; seed++)
            {
                var run = Simulate(realm, seed);
                if (realm == 0 && seed == 0) { fpA0first = run.FpV01; fpFullA0 = run.FpFull; }
                var pre = new int[K][]; for (int k = 0; k < K; k++) pre[k] = Prefix(run.Decl[k]);
                // C1: v0.1's h = 5 rows (realms A and B only), in v0.1's order and format
                double[,,] cue = new double[NDanger, K, 2]; double[,] flat = new double[NDanger, K];
                for (int o = 0; o < NDanger; o++)
                    for (int k = 0; k < K; k++)
                        for (int arm = 0; arm < 3; arm++)
                            for (int cv = 0; cv < (arm == 2 ? 1 : 2); cv++)
                            {
                                int n; double a, b; byte[] map = arm == 0 ? run.Ctx : arm == 1 ? run.Sham : null;
                                double d = Estimate(run, pre[k], H, o, map, cv, out n, out a, out b);
                                if (arm == 0) cue[o, k, cv] = d; if (arm == 2) flat[o, k] = d;
                                if (realm < 2) compat.Append(string.Format(IC, "{0},{1},{2},{3},{4},{5},{6},{7},{8:F5},{9:F5},{10:F5}\n", RealmName[realm], seed,
                                    arm == 0 ? "CTX" : arm == 1 ? "SHAM" : "FLAT", Objects[o], Chan[k], arm == 2 ? "all" : CtxName[cv], H, n, a, b, d));
                            }
                // the observer stream: re-create it and skip v0.1's sham draw, then the inference draws
                var Obs = new Random(2000003 * (seed + 1) + 17 * (realm == 2 ? 0 : realm)); Obs.Next(T / 4);
                Inf inf = null, sham = null;
                if (realm == 0 || realm == 2)
                {
                    inf = InferredContext(run, pre, Obs, 0);
                    if (realm == 0) sham = InferredContext(run, pre, Obs, run.Off);
                    foreach (var pair in new[] { new KeyValuePair<string, Inf>("INF", inf), new KeyValuePair<string, Inf>("INF-SHAM", sham) })
                    {
                        if (pair.Value == null) continue;
                        for (int o = 0; o < NDanger; o++) for (int k = 0; k < K; k++) for (int cv = 0; cv < 2; cv++)
                            est.Append(string.Format(IC, "{0},{1},{2},{3},{4},{5},{6:F5},{7:F5},{8:F1}\n", RealmName[realm], seed, pair.Key, Objects[o], Chan[k], CtxName[cv],
                                pair.Value.Dm[o, k, cv], pair.Value.Se[o, k, cv], pair.Value.Neff[o, k, cv]));
                    }
                    if (realm == 0) { sameA += inf.SameW / 10; sameSh += sham.SameW / 10; } else sameA0 += inf.SameW / 10;
                }
                for (int o = 0; o < NDanger; o++) for (int k = 0; k < K; k++) for (int cv = 0; cv < 2; cv++)
                        est.Append(string.Format(IC, "{0},{1},CUE,{2},{3},{4},{5:F5},,\n", RealmName[realm], seed, Objects[o], Chan[k], CtxName[cv], cue[o, k, cv]));

                // ---- scoring (design section 6, as written there) ----
                if (realm == 0)
                {
                    double dP = inf.Dm[0, 0, 0], dQ = inf.Dm[0, 0, 1], sP = inf.Se[0, 0, 0], sQ = inf.Se[0, 0, 1];
                    if (dP > SeK * sP && dQ < -SeK * sQ) i1++;
                    double dInf = dP - dQ, dCue = cue[0, 0, 0] - cue[0, 0, 1], dFlat = 0.0;     // FLAT has one value for both contexts: its difference is 0
                    if (dFlat < dInf && dInf < dCue) i2a++;
                    if (dInf >= 0.5 * dCue) i2b++;
                    double shD = sham.Dm[0, 0, 0] - sham.Dm[0, 0, 1], shS = Math.Sqrt(sham.Se[0, 0, 0] * sham.Se[0, 0, 0] + sham.Se[0, 0, 1] * sham.Se[0, 0, 1]);
                    if (Math.Abs(shD) < SeK * shS) i4++;
                    bool p5 = true;
                    for (int cv = 0; cv < 2; cv++)
                    {
                        if (!(inf.Dm[1, 1, cv] > SeK * inf.Se[1, 1, cv])) p5 = false;
                        if (!(Math.Abs(inf.Dm[1, 0, cv]) < SeK * inf.Se[1, 0, cv])) p5 = false;
                        if (!(Math.Abs(inf.Dm[0, 1, cv]) < SeK * inf.Se[0, 1, cv])) p5 = false;
                        for (int o = 3; o < 8; o++) for (int k = 0; k < K; k++) if (!(Math.Abs(inf.Dm[o, k, cv]) < SeK * inf.Se[o, k, cv])) p5 = false;
                    }
                    if (p5) i5++;
                    per.AppendLine(string.Format(IC, "  A seed {0}: INF z_E P {1:F3} (SE {2:F3}), Q {3:F3} (SE {4:F3}); diff INF {5:F3}, CUE {6:F3} (ratio {7:F2}); SHAM diff {8:F3} (4SE {9:F3}); INF y_S P {10:F3} Q {11:F3}; sigma_c {12:F4}; weight on same context {13:F3}",
                        seed, dP, sP, dQ, sQ, dInf, dCue, dInf / dCue, shD, SeK * shS, inf.Dm[1, 1, 0], inf.Dm[1, 1, 1], inf.SigmaC, inf.SameW));
                }
                if (realm == 2)
                {
                    double d = inf.Dm[0, 0, 0] - inf.Dm[0, 0, 1], s = Math.Sqrt(inf.Se[0, 0, 0] * inf.Se[0, 0, 0] + inf.Se[0, 0, 1] * inf.Se[0, 0, 1]);
                    if (Math.Abs(d) < SeK * s) i3++;
                    per.AppendLine(string.Format(IC, "  A0 seed {0}: INF z_E P {1:F3}, Q {2:F3}; diff {3:F3} (4SE {4:F3}); weight on same context {5:F3}", seed, inf.Dm[0, 0, 0], inf.Dm[0, 0, 1], d, SeK * s, inf.SameW));
                }
                // lag profiles: realm A (z E P/Q, y S P/Q, r E P/Q) and realm B (n1 S P/Q, y E P/Q)
                if (realm < 2)
                {
                    var want = realm == 0 ? new[] { new[] { 0, 0 }, new[] { 1, 1 }, new[] { 2, 0 } } : new[] { new[] { 3, 1 }, new[] { 1, 0 } };
                    var sets = new Dictionary<string, string>(); var pos = new Dictionary<string, bool>(); var neg = new Dictionary<string, bool>();
                    foreach (var ow in want)
                        for (int cv = 0; cv < 2; cv++)
                        {
                            var L = LagProfile(run, ow[0], ow[1], cv);
                            for (int l = 1; l <= MaxLag; l++)
                                lagc.Append(string.Format(IC, "{0},{1},{2},{3},{4},{5},{6},{7:F5},{8:F5},{9:F5},{10:F5}\n", RealmName[realm], seed, Objects[ow[0]], Chan[ow[1]], CtxName[cv], l, L.N, L.A[l], L.B, L.Dl[l], L.Se[l]));
                            bool ap, an; string key = Objects[ow[0]] + Chan[ow[1]] + CtxName[cv];
                            sets[key] = LagSet(L, out ap, out an); pos[key] = ap; neg[key] = an;
                        }
                    if (realm == 0)
                    {
                        if (sets["zEP"] == "{3,4,5}" && pos["zEP"]) l1++;
                        if (sets["zEQ"] == "{3,4,5}" && neg["zEQ"]) l2++;
                        // L3 needs realm B too: count it per seed once both realms are known (stored below)
                        l3A[seed] = sets["ySP"] == "{3,4,5}" && pos["ySP"] && sets["ySQ"] == "{3,4,5}" && pos["ySQ"];
                        // L4, the window version
                        var dh = new double[hsW.Length]; var se = new double[hsW.Length];
                        for (int j = 0; j < hsW.Length; j++)
                        {
                            int n; double a, b; dh[j] = Estimate(run, pre[0], hsW[j], 0, run.Ctx, 0, out n, out a, out b);
                            se[j] = Math.Sqrt((1 - b) / (n * b));
                        }
                        if (Math.Abs(dh[0]) < SeK * se[0] && Math.Abs(dh[1]) < SeK * se[1] && dh[2] > SeK * se[2] && dh[3] < dh[2]) l4++;
                        per.AppendLine(string.Format(IC, "  A seed {0}: lags beyond 4SE: zEP {1}, zEQ {2}, ySP {3}, ySQ {4}, rEP {5}, rEQ {6}; window D (4SE) h=1 {7:F3} ({8:F3}), h=2 {9:F3} ({10:F3}), h=5 {11:F3} ({12:F3}), h=50 {13:F3}",
                            seed, sets["zEP"], sets["zEQ"], sets["ySP"], sets["ySQ"], sets["rEP"], sets["rEQ"], dh[0], SeK * se[0], dh[1], SeK * se[1], dh[2], SeK * se[2], dh[3]));
                    }
                    else
                    {
                        l3B[seed] = sets["n1SQ"] == "{3,4,5}" && pos["n1SQ"] && sets["n1SP"] == "{}";
                        per.AppendLine(string.Format(IC, "  B seed {0}: lags beyond 4SE: n1SQ {1}, n1SP {2}, yEP {3}, yEQ {4}", seed, sets["n1SQ"], sets["n1SP"], sets["yEP"], sets["yEQ"]));
                    }
                }
            }
        for (int s = 0; s < 10; s++) if (l3A[s] && l3B[s]) l3++;
        // C2: determinism
        var again = Simulate(0, 0);
        chk.AppendLine(string.Format("C1 v0.1's fingerprint, realm A seed 0 (objects 0-7 only): {0} (v0.1: 2E4088A2C8A03488) -> {1}", fpA0first, fpA0first == "2E4088A2C8A03488" ? "identical" : "DIFFERENT"));
        chk.AppendLine("C1 v0.1's h = 5 rows: compared by the run script with results\\danger-toy\\estimates.csv");
        chk.AppendLine(string.Format("C2 determinism, realm A seed 0, full fingerprint (markers included): {0} / {1} -> {2}", fpFullA0, again.FpFull, fpFullA0 == again.FpFull ? "identical" : "DIFFERENT"));
        chk.AppendLine(string.Format(IC, "Inference quality: mean kernel weight on same-context steps (0.5 = no information): realm A INF {0:F3}, A INF-SHAM {1:F3}, A0 INF {2:F3}", sameA, sameSh, sameA0));

        var v = new StringBuilder();
        v.AppendLine("Danger toy v0.2 verdicts (design DANGER-TOY_design_v0.2 section 6), h = 5 for INF, lags 1-50 for L, 4 SE0 per cell, 10 seeds");
        var lab = new[] { "I1 the sign flips with an inferred context", "I2a FLAT < INF < CUE (difference P - Q, z on E)", "I2b INF >= 0.5 x CUE", "I3 A0 (no markers): no flip",
                          "I4 INF-SHAM: no flip", "I5 vector and zero default under inference", "L1 harm found at lags {3,4,5} (z E P)", "L2 help found at lags {3,4,5} (z E Q)",
                          "L3 the other dangers' lags (A y S; B n1 S)", "L4 v0.1's P7 with SE tolerances" };
        var cnt = new[] { i1, i2a, i2b, i3, i4, i5, l1, l2, l3, l4 }; var need = new[] { 9, 10, 8, 9, 9, 9, 9, 9, 9, 10 };
        int pass = 0;
        for (int j = 0; j < lab.Length; j++) { bool ok = cnt[j] >= need[j]; if (ok) pass++; v.AppendLine(string.Format("  {0}: {1}/10 (needs {2}{3}) -> {4}", lab[j], cnt[j], need[j] == 10 ? "" : ">= ", need[j] == 10 ? "10/10" : need[j] + "/10", ok ? "PASS" : "FAIL")); }
        v.AppendLine(string.Format("Totals: {0} pass, {1} fail.", pass, lab.Length - pass));
        v.AppendLine(); v.AppendLine("Per seed:"); v.Append(per.ToString());
        estimatesCsv = est.ToString(); lagsCsv = lagc.ToString(); v01compat = compat.ToString(); checks = chk.ToString();
        return v.ToString();
    }
    static bool[] l3A = new bool[10], l3B = new bool[10];
}
