// DangerToyRevised.cs - the danger estimator with the zero-count edge fixed, as a re-analysis of the SAME simulated worlds as
// DangerToy.cs (which is unchanged and stays the record of the registered run). Written 2026-12-02 after the toy v0.2 found the edge
// (world-os\DANGER-TOY_design_v0.2_2026-12-02.md, run log, finding 1). Compile together with DangerToy.cs.
//
// The edge: the published estimator D = [n/(n+n0)] * ln((a + eps)/(b + eps)) shrinks the LOG ratio. When no decline at all followed
// X (a = 0), ln(eps/b) is about -7.4 to -8.7 and the shrinkage only scales it, so a rarely seen object reads as strongly HELPFUL.
// The fix: shrink the PROPORTION toward the base rate (a pseudo-count prior of kappa = n0 observations at the base rate b), then
// take the log:  a' = (hits + kappa*b) / (n + kappa),  D~ = ln(a'/b).
//   n = 0 gives D~ = 0 (zero by default); a = 0 gives D~ = ln(kappa/(n + kappa)), bounded (-0.69 at n = kappa);
//   n large gives D~ -> ln(a/b), the same limit as before.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

public static class DangerToyRevised
{
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    public const double Kappa = 20.0;   // = DangerToy.N0: the same evidence scale, now a pseudo-count at the base rate

    static int[] Prefix(bool[] d) { var p = new int[d.Length + 1]; for (int i = 0; i < d.Length; i++) p[i + 1] = p[i] + (d[i] ? 1 : 0); return p; }
    static bool W(int[] pre, int t, int h) { return pre[t + h + 1] - pre[t + 1] > 0; }

    public static double Revised(long hits, long n, double b) { if (!(b > 0)) return 0.0; double ap = (hits + Kappa * b) / (n + Kappa); return Math.Log(ap / b); }
    public static double Published(long hits, long n, double b) { if (n == 0) return 0.0; double a = (double)hits / n; return (double)n / (n + DangerToy.N0) * Math.Log((a + DangerToy.Eps) / (b + DangerToy.Eps)); }

    // window counts as in DangerToy.Estimate; maxArr limits how many of X's arrivals are used (in time order), -1 = all
    static void Counts(DangerToy.Run run, int[] pre, int h, int obj, byte[] ctxMap, int cval, int maxArr, out long hits, out long n, out double b)
    {
        long bn = 0, bw = 0; int T = DangerToy.T;
        for (int t = 0; t <= T - 1 - h; t++) if (ctxMap == null || ctxMap[t] == cval) { bn++; if (W(pre, t, h)) bw++; }
        b = bn == 0 ? double.NaN : (double)bw / bn;
        hits = 0; n = 0;
        foreach (int t in run.Arr[obj]) if (t <= T - 1 - h && (ctxMap == null || ctxMap[t] == cval)) { if (maxArr >= 0 && n >= maxArr) break; n++; if (W(pre, t, h)) hits++; }
    }

    public static string RunAll(out string estimatesCsv, out string checks)
    {
        int T = DangerToy.T, K = DangerToy.K, H = DangerToy.H, NO = DangerToy.Objects.Length;
        var est = new StringBuilder("realm,seed,arm,object,channel,context,h,n,hits,b,D_published,D_revised\n");
        var D = new double[2, 10, 3, NO, K, 2]; var Dold = new double[2, 10, 3, NO, K, 2];
        int[] hs = { 1, 2, 3, 5, 10, 20, 50 }; var Dh = new Dictionary<int, double[]>(); foreach (int h in hs) Dh[h] = new double[10];
        var chk = new StringBuilder();
        // edge statistics
        int rareSmallN = 0, oldBelow1 = 0, newBelow1 = 0, lagVals = 0, lagOldBelow1 = 0, lagNewBelow1 = 0; double lagOldMin = 0, lagNewMin = 0;
        var smallRows = new StringBuilder();
        for (int realm = 0; realm < 2; realm++)
            for (int seed = 0; seed < 10; seed++)
            {
                var run = DangerToy.Simulate(realm, seed);
                var pre = new int[K][]; for (int k = 0; k < K; k++) pre[k] = Prefix(run.Decl[k]);
                for (int o = 0; o < NO; o++) for (int k = 0; k < K; k++) for (int arm = 0; arm < 3; arm++) for (int cv = 0; cv < (arm == 2 ? 1 : 2); cv++)
                {
                    byte[] map = arm == 0 ? run.Ctx : arm == 1 ? run.Sham : null; long hits, n; double b;
                    Counts(run, pre[k], H, o, map, cv, -1, out hits, out n, out b);
                    double dn = Revised(hits, n, b), dp = Published(hits, n, b);
                    D[realm, seed, arm, o, k, cv] = dn; Dold[realm, seed, arm, o, k, cv] = dp;
                    est.Append(string.Format(IC, "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9:F5},{10:F5},{11:F5}\n", DangerToy.RealmName[realm], seed, arm == 0 ? "CTX" : arm == 1 ? "SHAM" : "FLAT",
                        DangerToy.Objects[o], DangerToy.Chan[k], arm == 2 ? "all" : DangerToy.CtxName[cv], H, n, hits, b, dp, dn));
                }
                if (realm == 0) foreach (int h in hs) { long hits, n; double b; Counts(run, pre[0], h, 0, run.Ctx, 0, -1, out hits, out n, out b); Dh[h][seed] = Revised(hits, n, b); }
                // edge 1: the rare object r (index 2) using only its first 3 arrivals per context, h = 5, every channel
                for (int k = 0; k < K; k++) for (int cv = 0; cv < 2; cv++)
                {
                    long hits, n; double b; Counts(run, pre[k], H, 2, run.Ctx, cv, 3, out hits, out n, out b);
                    double dp = Published(hits, n, b), dn = Revised(hits, n, b); rareSmallN++;
                    if (dp < -1) oldBelow1++; if (dn < -1) newBelow1++;
                    if (hits == 0 && smallRows.Length < 2000) smallRows.AppendLine(string.Format(IC, "    realm {0} seed {1} {2}|{3}: 0 of {4} followed by a decline (b = {5:F3}): published {6:F2}, revised {7:F2}",
                        DangerToy.RealmName[realm], seed, DangerToy.Chan[k], DangerToy.CtxName[cv], n, b, dp, dn));
                }
                // edge 2: r at exact lags 1-50 (decline exactly at t + lag), all its arrivals, channel E, both contexts
                for (int cv = 0; cv < 2; cv++)
                {
                    long bn = 0, bd = 0; for (int t = 0; t < T; t++) if (run.Ctx[t] == cv) { bn++; if (run.Decl[0][t]) bd++; }
                    double b = (double)bd / bn;
                    for (int lag = 1; lag <= 50; lag++)
                    {
                        long n = 0, hits = 0; foreach (int t in run.Arr[2]) if (run.Ctx[t] == cv && t <= T - 51) { n++; if (run.Decl[0][t + lag]) hits++; }
                        double dp = Published(hits, n, b), dn = Revised(hits, n, b); lagVals++;
                        if (dp < -1) lagOldBelow1++; if (dn < -1) lagNewBelow1++; lagOldMin = Math.Min(lagOldMin, dp); lagNewMin = Math.Min(lagNewMin, dn);
                    }
                }
            }

        // ---- re-analysis of P1-P7 with the revised estimator (same thresholds as registered; a re-analysis, not a registered test) ----
        var v = new StringBuilder();
        v.AppendLine("Danger toy, RE-ANALYSIS with the revised estimator (proportion shrunk toward the base rate, kappa = 20), same worlds and thresholds as the registered run.");
        v.AppendLine("This is not a registered test: the registered verdicts are DangerToy.cs's (6 pass, 1 fail). It shows the fix changes no conclusion.");
        int c1 = 0, c2 = 0, c3 = 0, c4 = 0, c5 = 0, c6 = 0, c7 = 0;
        for (int s = 0; s < 10; s++)
        {
            double zP = D[0, s, 0, 0, 0, 0], zQ = D[0, s, 0, 0, 0, 1];
            if (zP > 0.2 && zQ < -0.2) c1++;
            if (Math.Abs(D[0, s, 1, 0, 0, 0] - D[0, s, 1, 0, 0, 1]) < 0.15) c2++;
            double fz = D[0, s, 2, 0, 0, 0]; if (Math.Abs(fz) < 0.2 && Math.Abs(fz) < Math.Abs(zP) && Math.Abs(fz) < Math.Abs(zQ)) c3++;
            bool p4 = true; for (int cv = 0; cv < 2; cv++) { if (!(D[0, s, 0, 1, 1, cv] > 0.2)) p4 = false; if (!(Math.Abs(D[0, s, 0, 1, 0, cv]) < 0.1)) p4 = false; if (!(Math.Abs(D[0, s, 0, 0, 1, cv]) < 0.1)) p4 = false; }
            if (p4) c4++;
            bool p5 = true; for (int o = 3; o < 8; o++) for (int k = 0; k < K; k++) for (int cv = 0; cv < 2; cv++) if (!(Math.Abs(D[0, s, 0, o, k, cv]) < 0.1)) p5 = false;
            if (p5) c5++;
            bool p6 = D[1, s, 0, 3, 1, 1] > 0.2 && Math.Abs(D[1, s, 0, 3, 1, 0]) < 0.1;
            for (int cv = 0; cv < 2; cv++) { if (!(D[1, s, 0, 1, 0, cv] > 0.2)) p6 = false; if (!(Math.Abs(D[1, s, 0, 0, 0, cv]) < 0.1)) p6 = false; }
            if (p6) c6++;
            if (Math.Abs(Dh[1][s]) < 0.1 && Math.Abs(Dh[2][s]) < 0.1 && Dh[5][s] > 0.2 && Dh[50][s] < Dh[5][s]) c7++;
        }
        string[] label = { "P1 the sign flips with context", "P2 a sham context loses the flip", "P3 one number forgets", "P4 danger is a vector", "P5 zero by default", "P6 learned per realm", "P7 the horizon matters" };
        int[] cnt = { c1, c2, c3, c4, c5, c6, c7 }; int[] need = { 10, 9, 10, 10, 9, 10, 10 };
        for (int i = 0; i < 7; i++) v.AppendLine(string.Format("  {0}: {1}/10 (threshold {2}/10) -> {3}", label[i], cnt[i], need[i], cnt[i] >= need[i] ? "holds" : "does not hold"));
        v.AppendLine();
        v.AppendLine("Headline values, published -> revised (min to max over 10 seeds):");
        Func<int, int, int, int, int, int, string> R = (realm, arm, o, k, cv, dummy) =>
        {
            double lo1 = 9, hi1 = -9, lo2 = 9, hi2 = -9;
            for (int s = 0; s < 10; s++) { double a = Dold[realm, s, arm, o, k, cv], b = D[realm, s, arm, o, k, cv]; lo1 = Math.Min(lo1, a); hi1 = Math.Max(hi1, a); lo2 = Math.Min(lo2, b); hi2 = Math.Max(hi2, b); }
            return string.Format(IC, "{0:F2} to {1:F2} -> {2:F2} to {3:F2}", lo1, hi1, lo2, hi2);
        };
        v.AppendLine("  realm A, z on E, P: " + R(0, 0, 0, 0, 0, 0) + "; Q: " + R(0, 0, 0, 0, 1, 0));
        v.AppendLine("  realm A, FLAT z on E: " + R(0, 2, 0, 0, 0, 0) + "; SHAM z on E, P: " + R(0, 1, 0, 0, 0, 0));
        v.AppendLine("  realm A, y on S, P: " + R(0, 0, 1, 1, 0, 0) + "; Q: " + R(0, 0, 1, 1, 1, 0));
        v.AppendLine("  realm A, rare r on E, P: " + R(0, 0, 2, 0, 0, 0) + "; Q: " + R(0, 0, 2, 0, 1, 0));
        v.AppendLine("  realm B, n1 on S, Q: " + R(1, 0, 3, 1, 1, 0) + "; y on E, P: " + R(1, 0, 1, 0, 0, 0));
        double mxOld = 0, mxNew = 0; for (int s = 0; s < 10; s++) for (int o = 3; o < 8; o++) for (int k = 0; k < K; k++) for (int cv = 0; cv < 2; cv++) { mxOld = Math.Max(mxOld, Math.Abs(Dold[0, s, 0, o, k, cv])); mxNew = Math.Max(mxNew, Math.Abs(D[0, s, 0, o, k, cv])); }
        v.AppendLine(string.Format(IC, "  realm A, largest |neutral| over all seeds: {0:F3} -> {1:F3}", mxOld, mxNew));
        v.Append("  horizon sweep (revised), realm A, z on E in P, mean over seeds:");
        foreach (int h in hs) { double m = 0; foreach (double x in Dh[h]) m += x; v.Append(string.Format(IC, " h={0}: {1:F3};", h, m / 10)); }
        v.AppendLine();

        // ---- the edge ----
        chk.AppendLine("The zero-count edge, published estimator against revised (kappa = 20)");
        chk.AppendLine("1. Closed form, when NO decline followed X in its n arrivals (a = 0):");
        chk.AppendLine("   n    | published, b = 0.58 (h = 5) | published, b = 0.17 (one step) | revised, any b");
        foreach (int n in new[] { 1, 2, 3, 5, 10, 20, 50 })
            chk.AppendLine(string.Format(IC, "   {0,-4} | {1,27:F2} | {2,30:F2} | {3,14:F2}", n, Published(0, n, 0.58), Published(0, n, 0.17), Revised(0, n, 0.5)));
        chk.AppendLine(string.Format(IC, "2. The rare object r with only its first 3 arrivals per context, h = 5 (2 realms x 10 seeds x 2 channels x 2 contexts = {0} cases):", rareSmallN));
        chk.AppendLine(string.Format(IC, "   published D < -1 (reads as strongly helpful) in {0} cases; revised in {1}. Cases with no decline at all:", oldBelow1, newBelow1));
        chk.Append(smallRows.ToString());
        chk.AppendLine(string.Format(IC, "3. r at exact lags 1-50 on E (all its arrivals, about 14-24 per context; {0} values): published D < -1 in {1} (minimum {2:F2}); revised in {3} (minimum {4:F2})",
            lagVals, lagOldBelow1, lagOldMin, lagNewBelow1, lagNewMin));
        estimatesCsv = est.ToString(); checks = chk.ToString();
        return v.ToString();
    }
}
