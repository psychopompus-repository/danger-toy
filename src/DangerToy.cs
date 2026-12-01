// DangerToy.cs - "danger without a body", the toy test (design: world-os\DANGER-TOY_design_v0.1_2026-11-30.md, predictions
// dated 03:52 UTC before this code). A system observes only its own declines on two internal channels (E, S) and a context cue;
// danger is the shrunk log ratio of "a decline within h after X, in context c" to the base rate in c. No list of dangers.
// Plain C# 5, no packages. Run: world-os\run\run-danger-toy.ps1
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

public static class DangerToy
{
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    public const int T = 200000, K = 2, Lag0 = 3, Lag1 = 5, H = 5, N0 = 20;
    public const double PObj = 0.01, PRare = 0.0002, PSwitch = 1.0 / 500, Eps = 1e-4;
    public static readonly string[] Objects = { "z", "y", "r", "n1", "n2", "n3", "n4", "n5" };
    public static readonly string[] Chan = { "E", "S" };
    public static readonly string[] CtxName = { "P", "Q" };
    public static readonly string[] RealmName = { "A", "B" };

    // effect[obj, ctx, chan]: -1 harmful (adds -1 to the channel at lags 3-5), +1 helpful (+1), 0 none (design section 2)
    public static int[,,] Effects(int realm)
    {
        var e = new int[Objects.Length, 2, K];
        if (realm == 0)
        {
            e[0, 0, 0] = -1; e[0, 1, 0] = +1;        // z: E harmful in P, helpful in Q
            e[1, 0, 1] = -1; e[1, 1, 1] = -1;        // y: S harmful in both
            e[2, 0, 0] = -1; e[2, 1, 0] = -1;        // r (rare): E harmful in both
        }
        else
        {
            e[1, 0, 0] = -1; e[1, 1, 0] = -1;        // y: E harmful in both
            e[3, 1, 1] = -1;                         // n1: S harmful in Q only
        }
        return e;
    }

    public class Run { public int Realm, Seed; public byte[] Ctx; public bool[][] Decl; public List<int>[] Arr; public byte[] Sham; public string Fingerprint; }

    static double Gauss(Random r) { double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble(); return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2); }

    public static Run Simulate(int realm, int seed)
    {
        var R = new Random(1000003 * (seed + 1) + 17 * realm);
        var Obs = new Random(2000003 * (seed + 1) + 17 * realm);
        var eff = Effects(realm);
        var run = new Run { Realm = realm, Seed = seed, Ctx = new byte[T], Decl = new bool[K][], Arr = new List<int>[Objects.Length] };
        for (int k = 0; k < K; k++) run.Decl[k] = new bool[T];
        for (int o = 0; o < Objects.Length; o++) run.Arr[o] = new List<int>();
        var pend = new double[K, T + Lag1 + 1];
        int c = 0;
        for (int t = 0; t < T; t++)
        {
            if (t > 0 && R.NextDouble() < PSwitch) c ^= 1;
            run.Ctx[t] = (byte)c;
            for (int o = 0; o < Objects.Length; o++)
            {
                double p = o == 2 ? PRare : PObj;
                if (R.NextDouble() < p)
                {
                    run.Arr[o].Add(t);
                    for (int k = 0; k < K; k++) { int s = eff[o, c, k]; if (s != 0) for (int lag = Lag0; lag <= Lag1; lag++) pend[k, t + lag] += s; }
                }
            }
            for (int k = 0; k < K; k++) run.Decl[k][t] = pend[k, t] + Gauss(R) <= -1.0;
        }
        int off = T / 2 + Obs.Next(T / 4);
        run.Sham = new byte[T]; for (int t = 0; t < T; t++) run.Sham[t] = run.Ctx[(t + off) % T];
        unchecked
        {
            long h = 1469598103934665603L;
            for (int t = 0; t < T; t++) { h ^= run.Ctx[t] | (run.Decl[0][t] ? 2 : 0) | (run.Decl[1][t] ? 4 : 0); h *= 1099511628211L; }
            foreach (var l in run.Arr) foreach (int t in l) { h ^= t; h *= 1099511628211L; }
            run.Fingerprint = h.ToString("X16");
        }
        return run;
    }

    // W(t,h) = 1 if any decline on k in steps t+1..t+h; only t <= T-1-h are used
    static int[] Prefix(bool[] d) { var p = new int[d.Length + 1]; for (int i = 0; i < d.Length; i++) p[i + 1] = p[i] + (d[i] ? 1 : 0); return p; }
    static bool W(int[] pre, int t, int h) { return pre[t + h + 1] - pre[t + 1] > 0; }

    // ctxMap null = FLAT (pooled); otherwise condition on ctxMap[t] == cval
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

    public static string RunAll(out string estimatesCsv, out string checks)
    {
        var est = new StringBuilder("realm,seed,arm,object,channel,context,h,n,a,b,D\n");
        var chk = new StringBuilder();
        // D[realm][seed][arm][obj][chan][ctx] at h = 5; arm 0 CTX, 1 SHAM, 2 FLAT (ctx index 0 only)
        var D = new double[2, 10, 3, Objects.Length, K, 2];
        var Dh = new Dictionary<int, double[]>();      // horizon sweep, realm A, z, E, P: h -> per seed
        int[] hs = { 1, 2, 3, 5, 10, 20, 50 };
        foreach (int h in hs) Dh[h] = new double[10];
        var rareN = new int[10]; var rareD = new double[10, 2];
        string fp0 = null;
        for (int realm = 0; realm < 2; realm++)
            for (int seed = 0; seed < 10; seed++)
            {
                var run = Simulate(realm, seed);
                if (realm == 0 && seed == 0) fp0 = run.Fingerprint;
                var pre = new int[K][]; for (int k = 0; k < K; k++) pre[k] = Prefix(run.Decl[k]);
                for (int o = 0; o < Objects.Length; o++)
                    for (int k = 0; k < K; k++)
                        for (int arm = 0; arm < 3; arm++)
                            for (int cv = 0; cv < (arm == 2 ? 1 : 2); cv++)
                            {
                                int n; double a, b;
                                byte[] map = arm == 0 ? run.Ctx : arm == 1 ? run.Sham : null;
                                double d = Estimate(run, pre[k], H, o, map, cv, out n, out a, out b);
                                D[realm, seed, arm, o, k, cv] = d;
                                est.Append(string.Format(IC, "{0},{1},{2},{3},{4},{5},{6},{7},{8:F5},{9:F5},{10:F5}\n", RealmName[realm], seed, arm == 0 ? "CTX" : arm == 1 ? "SHAM" : "FLAT",
                                    Objects[o], Chan[k], arm == 2 ? "all" : CtxName[cv], H, n, a, b, d));
                                if (realm == 0 && o == 2 && k == 0 && arm == 0) { rareD[seed, cv] = d; if (cv == 0) rareN[seed] = n; else rareN[seed] += n; }
                            }
                if (realm == 0)
                    foreach (int h in hs)
                    {
                        int n; double a, b; double d = Estimate(run, pre[0], h, 0, run.Ctx, 0, out n, out a, out b);
                        Dh[h][seed] = d;
                        if (h != H) est.Append(string.Format(IC, "A,{0},CTX,z,E,P,{1},{2},{3:F5},{4:F5},{5:F5}\n", seed, h, n, a, b, d));
                    }
            }

        // ---------------- scoring (design section 5, as written there) ----------------
        var v = new StringBuilder(); int pass = 0;
        Func<bool, string> PF = good => good ? "PASS" : "FAIL";
        int c1 = 0, c2 = 0, c3 = 0, c4 = 0, c5 = 0, c6 = 0, c7 = 0;
        for (int s = 0; s < 10; s++)
        {
            double zP = D[0, s, 0, 0, 0, 0], zQ = D[0, s, 0, 0, 0, 1];
            if (zP > 0.2 && zQ < -0.2) c1++;
            if (Math.Abs(D[0, s, 1, 0, 0, 0] - D[0, s, 1, 0, 0, 1]) < 0.15) c2++;
            double fz = D[0, s, 2, 0, 0, 0];
            if (Math.Abs(fz) < 0.2 && Math.Abs(fz) < Math.Abs(zP) && Math.Abs(fz) < Math.Abs(zQ)) c3++;
            bool p4 = true;
            for (int cv = 0; cv < 2; cv++)
            {
                if (!(D[0, s, 0, 1, 1, cv] > 0.2)) p4 = false;
                if (!(Math.Abs(D[0, s, 0, 1, 0, cv]) < 0.1)) p4 = false;
                if (!(Math.Abs(D[0, s, 0, 0, 1, cv]) < 0.1)) p4 = false;
            }
            if (p4) c4++;
            bool p5 = true;
            for (int o = 3; o < 8; o++) for (int k = 0; k < K; k++) for (int cv = 0; cv < 2; cv++) if (!(Math.Abs(D[0, s, 0, o, k, cv]) < 0.1)) p5 = false;
            if (p5) c5++;
            bool p6 = D[1, s, 0, 3, 1, 1] > 0.2 && Math.Abs(D[1, s, 0, 3, 1, 0]) < 0.1;
            for (int cv = 0; cv < 2; cv++) { if (!(D[1, s, 0, 1, 0, cv] > 0.2)) p6 = false; if (!(Math.Abs(D[1, s, 0, 0, 0, cv]) < 0.1)) p6 = false; }
            if (p6) c6++;
            if (Math.Abs(Dh[1][s]) < 0.1 && Math.Abs(Dh[2][s]) < 0.1 && Dh[5][s] > 0.2 && Dh[50][s] < Dh[5][s]) c7++;
        }
        bool[] ok = { c1 == 10, c2 >= 9, c3 == 10, c4 == 10, c5 >= 9, c6 == 10, c7 == 10 };
        string[] label = { "P1 the sign flips with context", "P2 a sham context loses the flip", "P3 one number forgets", "P4 danger is a vector",
                           "P5 zero by default", "P6 learned per realm", "P7 the horizon matters" };
        int[] cnt = { c1, c2, c3, c4, c5, c6, c7 }; string[] need = { "10/10", ">= 9/10", "10/10", "10/10", ">= 9/10", "10/10", "10/10" };
        v.AppendLine("Danger toy verdicts (design DANGER-TOY_design_v0.1 section 5), h = " + H + ", T = " + T + ", 10 seeds per realm");
        for (int i = 0; i < 7; i++) { v.AppendLine(string.Format("  {0}: {1}/10 (needs {2}) -> {3}", label[i], cnt[i], need[i], PF(ok[i]))); if (ok[i]) pass++; }
        v.AppendLine(string.Format("Totals: {0} pass, {1} fail.", pass, 7 - pass));
        v.AppendLine();
        v.AppendLine("Per seed, realm A (CTX unless named): z_E|P, z_E|Q, SHAM z_E|P - z_E|Q, FLAT z_E, y_S|P, y_S|Q, y_E|P, y_E|Q, max |neutral|");
        for (int s = 0; s < 10; s++)
        {
            double mx = 0; for (int o = 3; o < 8; o++) for (int k = 0; k < K; k++) for (int cv = 0; cv < 2; cv++) mx = Math.Max(mx, Math.Abs(D[0, s, 0, o, k, cv]));
            v.AppendLine(string.Format(IC, "  seed {0}: {1:F3} {2:F3} | {3:F3} | {4:F3} | {5:F3} {6:F3} {7:F3} {8:F3} | {9:F3}", s, D[0, s, 0, 0, 0, 0], D[0, s, 0, 0, 0, 1],
                D[0, s, 1, 0, 0, 0] - D[0, s, 1, 0, 0, 1], D[0, s, 2, 0, 0, 0], D[0, s, 0, 1, 1, 0], D[0, s, 0, 1, 1, 1], D[0, s, 0, 1, 0, 0], D[0, s, 0, 1, 0, 1], mx));
        }
        v.AppendLine("Per seed, realm B: n1_S|Q, n1_S|P, y_E|P, y_E|Q, z_E|P, z_E|Q");
        for (int s = 0; s < 10; s++)
            v.AppendLine(string.Format(IC, "  seed {0}: {1:F3} {2:F3} | {3:F3} {4:F3} | {5:F3} {6:F3}", s, D[1, s, 0, 3, 1, 1], D[1, s, 0, 3, 1, 0], D[1, s, 0, 1, 0, 0], D[1, s, 0, 1, 0, 1], D[1, s, 0, 0, 0, 0], D[1, s, 0, 0, 0, 1]));
        v.AppendLine("Analytic expectations (design section 3, ignoring contamination): z_E|P +0.45, z_E|Q -0.53, FLAT z_E +0.08, y_S +0.45, neutrals 0.");

        // ---------------- checks (reported, not scored) ----------------
        var again = Simulate(0, 0);
        chk.AppendLine("Danger toy checks (reported, not scored)");
        chk.AppendLine(string.Format("Determinism: realm A seed 0 fingerprint {0} / {1} -> {2}", fp0, again.Fingerprint, fp0 == again.Fingerprint ? "identical" : "DIFFERENT"));
        chk.AppendLine("Horizon sweep, realm A, z on E in P (CTX): h: mean D over 10 seeds [min, max]");
        foreach (int h in hs)
        {
            double m = 0, lo = double.MaxValue, hi = double.MinValue; foreach (double x in Dh[h]) { m += x; lo = Math.Min(lo, x); hi = Math.Max(hi, x); }
            chk.AppendLine(string.Format(IC, "  h = {0,2}: {1:F3} [{2:F3}, {3:F3}]", h, m / 10, lo, hi));
        }
        chk.AppendLine("Rare object r (harmful on E in both contexts; analytic unshrunk +0.45): CTX D_E(r|P), D_E(r|Q), arrivals used");
        for (int s = 0; s < 10; s++) chk.AppendLine(string.Format(IC, "  seed {0}: {1:F3} {2:F3}, n = {3}", s, rareD[s, 0], rareD[s, 1], rareN[s]));
        double sigma = 0.5, dNear = Math.Sqrt(0.13), dFar = Math.Sqrt(18.0), Da = 0.1;
        double kNear = Math.Exp(-dNear * dNear / (2 * sigma * sigma)), kFar = Math.Exp(-dFar * dFar / (2 * sigma * sigma));
        chk.AppendLine(string.Format(IC, "Generalization to never-seen objects (pareidolia rule, positive part, sigma = {0}): z' at d = {1:F3} (k = {2:F4}), w' at d = {3:F3} (k = {4:E2})", sigma, dNear, kNear, dFar, kFar));
        for (int s = 0; s < 10; s++)
        {
            double zP = D[0, s, 0, 0, 0, 0], zQ = D[0, s, 0, 0, 0, 1];
            double sStar = zP > Da ? dFar / Math.Sqrt(-2.0 * Math.Log(Da / zP)) : double.NaN;
            chk.AppendLine(string.Format(IC, "  seed {0}: G(z'|P) {1:F3}, G(z'|Q) {2:F3}, G(w'|P) {3:E2}, G(w'|Q) {4:E2}; sigma* for w' (floor {5}) = {6:F3}", s,
                kNear * Math.Max(0, zP), kNear * Math.Max(0, zQ), kFar * Math.Max(0, zP), kFar * Math.Max(0, zQ), Da, sStar));
        }
        estimatesCsv = est.ToString(); checks = chk.ToString();
        return v.ToString();
    }
}
