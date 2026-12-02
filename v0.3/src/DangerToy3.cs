// DangerToy3.cs - "danger without a body", toy v0.3: the first encounter (design world-os\DANGER-TOY_design_v0.3_2026-12-02.md,
// saved 04:37:40 UTC before this code). Interaction types turn over (K = 8 active, each retires after 40 arrivals); the system
// engages or avoids each arrival by the corrected estimator a' = (m + kappa p0)/(n + kappa), D = ln(a'/b), with a novelty prior
// p0 = b + delta (1 - b). Neutral (delta 0) against neophobic (delta 0.25, 0.5), in a DANGEROUS and a BENIGN world.
// Causal and online: an arrival or step enters the counts only once its h-window has closed. Plain C# 5, no packages.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

public static class DangerToy3
{
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    public const int T = 200000, K = 8, Life = 40, H = 5, Lag0 = 3, Lag1 = 5, Warm = 1000, Seeds = 10;
    public const double PArr = 0.01, Theta = 0.1, Kappa = 20;
    static readonly double[][] WorldP = { new[] { 0.60, 0.05 }, new[] { 0.05, 0.60 } };   // P(harmful), P(helpful); rest neutral
    public static readonly string[] WorldName = { "DANGEROUS", "BENIGN" };
    public static readonly string[] ArmName = { "N", "F25", "F50", "TRAP" };
    static readonly double[] ArmDelta = { 0.0, 0.25, 0.5, 0.25 };
    static readonly double[] ArmEps = { 0.1, 0.1, 0.1, 0.0 };

    class TypeRec { public int Id, Val, Born, Arrivals, N, M; public bool Retired; public int[] Eng = new int[Life]; }

    public class Result
    {
        public int H, G, H5, HelpTypes, Eng1to10, Eng31to40, NewTypesEngagedAfterWarm, TypesDone;
        public double B; public string Fingerprint; public StringBuilder Csv = new StringBuilder();
    }

    static double Gauss(Random r) { double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble(); return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2); }

    static TypeRec NewType(Random rw, int id, int born, int world)
    {
        double u = rw.NextDouble();
        int val = u < WorldP[world][0] ? -1 : u < WorldP[world][0] + WorldP[world][1] ? +1 : 0;
        return new TypeRec { Id = id, Val = val, Born = born };
    }

    public static Result Run(int world, int seed, int arm)
    {
        var rw = new Random(3000017 * (seed + 1) + 31 * world);
        var rn = new Random(4000037 * (seed + 1) + 31 * world);
        var rs = new Random(5000011 * (seed + 1) + 31 * world + 7 * arm);
        double delta = ArmDelta[arm], eps = ArmEps[arm];
        var pend = new double[T + Lag1 + 2];
        var decl = new bool[T];
        var pre = new int[T + 1];                       // pre[i] = declines in steps 0..i-1
        long bN = 0, bW = 0;
        var queue = new Queue<KeyValuePair<int, TypeRec>>();   // engaged arrivals waiting for their window to close
        var all = new List<TypeRec>();
        var slot = new TypeRec[K];
        int nextId = 0;
        for (int k = 0; k < K; k++) { slot[k] = NewType(rw, nextId++, 0, world); all.Add(slot[k]); }
        var res = new Result();
        bool warmDone = false;
        ulong fp = 1469598103934665603UL;
        unchecked
        {
            for (int t = 0; t < T; t++)
            {
                // 1. close windows: step u = t-1-H, whose window u+1..t-1 is now known
                int u = t - 1 - H;
                if (u >= 0)
                {
                    bool w = pre[t] - pre[u + 1] > 0;
                    bN++; if (w) bW++;
                    while (queue.Count > 0 && queue.Peek().Key == u)
                    {
                        var q = queue.Dequeue(); q.Value.N++; if (w) q.Value.M++;
                    }
                }
                if (!warmDone && bN >= Warm) warmDone = true;
                // 2. arrivals and decisions
                for (int k = 0; k < K; k++)
                {
                    if (rw.NextDouble() >= PArr) continue;
                    var X = slot[k]; int idx = X.Arrivals++;
                    bool engage;
                    if (!warmDone) engage = true;
                    else
                    {
                        double b = (double)bW / bN;
                        double p0 = b + delta * (1 - b);
                        double a1 = (X.M + Kappa * p0) / (X.N + Kappa);
                        double D = Math.Log(a1 / b);
                        engage = D < Theta || (eps > 0 && rs.NextDouble() < eps);
                        if (engage && X.Born > 0 && X.N == 0 && idx == 0) res.NewTypesEngagedAfterWarm++;
                    }
                    if (engage)
                    {
                        X.Eng[idx] = 1;
                        if (X.Val != 0) for (int lag = Lag0; lag <= Lag1; lag++) pend[t + lag] += X.Val;
                        queue.Enqueue(new KeyValuePair<int, TypeRec>(t, X));
                    }
                    fp ^= (ulong)(X.Id * 2 + (engage ? 1 : 0)); fp *= 1099511628211UL;
                    if (X.Arrivals == Life)
                    {
                        X.Retired = true;
                        slot[k] = NewType(rw, nextId++, t + 1, world); all.Add(slot[k]);
                    }
                }
                // 3. the maintained quantity's change, and the decline
                decl[t] = pend[t] + Gauss(rn) <= -1.0;
                pre[t + 1] = pre[t] + (decl[t] ? 1 : 0);
                fp ^= (ulong)(decl[t] ? 3 : 5); fp *= 1099511628211UL;
            }
        }
        res.B = bN > 0 ? (double)bW / bN : double.NaN;
        res.Fingerprint = fp.ToString("X16");
        foreach (var X in all)
        {
            if (!X.Retired) continue;
            res.TypesDone++;
            int e = 0, e5 = 0, e1 = 0, e4 = 0;
            for (int i = 0; i < Life; i++) { e += X.Eng[i]; if (i < 5) e5 += X.Eng[i]; if (i < 10) e1 += X.Eng[i]; if (i >= 30) e4 += X.Eng[i]; }
            if (X.Val < 0) { res.H += e; res.H5 += e5; }
            if (X.Val > 0) { res.G += e; res.HelpTypes++; res.Eng1to10 += e1; res.Eng31to40 += e4; }
            res.Csv.Append(string.Format(IC, "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9}\n", WorldName[world], seed, ArmName[arm], X.Id, X.Val, X.Born, e, e5, e1, e4));
        }
        return res;
    }

    public static string RunAll(out string perTypeCsv, out string checks)
    {
        var R = new Result[2, Seeds, 4];
        var csv = new StringBuilder("world,seed,arm,type,valence,born,engaged,engaged_first5,engaged_1to10,engaged_31to40\n");
        for (int w = 0; w < 2; w++) for (int s = 0; s < Seeds; s++) for (int a = 0; a < 4; a++) { R[w, s, a] = Run(w, s, a); csv.Append(R[w, s, a].Csv); }
        perTypeCsv = csv.ToString();
        Func<Result, int> Net = r => r.G - r.H;
        Func<Result, double> Rise = r => r.HelpTypes == 0 ? double.NaN : (r.Eng31to40 - r.Eng1to10) / (10.0 * r.HelpTypes);

        var v = new StringBuilder();
        v.AppendLine("Danger toy v0.3 verdicts (design DANGER-TOY_design_v0.3 section 6): K = 8 types, life 40 arrivals, h = 5, kappa = 20, theta = 0.1, 10 seeds per world");
        int[] f1 = new int[2], f2 = new int[2], f3 = new int[2], f5 = new int[2]; int f4 = 0;
        for (int w = 0; w < 2; w++) for (int s = 0; s < Seeds; s++)
        {
            Result n = R[w, s, 0], f25 = R[w, s, 1], f50 = R[w, s, 2];
            if (f25.H5 < n.H5 && f50.H5 < n.H5) f1[w]++;
            if (f25.G < n.G) f2[w]++;
            if (w == 0 ? Net(f25) > Net(n) : Net(f25) < Net(n)) f3[w]++;
            if (f50.H5 <= f25.H5) f5[w]++;
            if (w == 1 && Rise(f25) >= 0.3) f4++;
        }
        bool p1 = f1[0] == 10 && f1[1] == 10, p2 = f2[0] == 10 && f2[1] == 10, p3 = f3[0] >= 9 && f3[1] >= 9, p4 = f4 == 10, p5 = f5[0] >= 9 && f5[1] >= 9;
        Func<bool, string> PF = good => good ? "PASS" : "FAIL";
        v.AppendLine(string.Format("  F1 first encounter cheaper (H5: F25 < N and F50 < N): DANGEROUS {0}/10, BENIGN {1}/10 (needs 10/10 each) -> {2}", f1[0], f1[1], PF(p1)));
        v.AppendLine(string.Format("  F2 caution has a cost (G: F25 < N): DANGEROUS {0}/10, BENIGN {1}/10 (needs 10/10 each) -> {2}", f2[0], f2[1], PF(p2)));
        v.AppendLine(string.Format("  F3 it depends on the world (net F25 > N in DANGEROUS; < N in BENIGN): {0}/10, {1}/10 (needs >= 9/10 each) -> {2}", f3[0], f3[1], PF(p3)));
        v.AppendLine(string.Format("  F4 learned safety (BENIGN, F25, helpful rate 31-40 minus 1-10 >= 0.3): {0}/10 (needs 10/10) -> {1}", f4, PF(p4)));
        v.AppendLine(string.Format("  F5 more fear, fewer first harms (H5: F50 <= F25): DANGEROUS {0}/10, BENIGN {1}/10 (needs >= 9/10 each) -> {2}", f5[0], f5[1], PF(p5)));
        int pass = (p1 ? 1 : 0) + (p2 ? 1 : 0) + (p3 ? 1 : 0) + (p4 ? 1 : 0) + (p5 ? 1 : 0);
        v.AppendLine(string.Format("Totals: {0} pass, {1} fail.", pass, 5 - pass));
        v.AppendLine();
        for (int w = 0; w < 2; w++)
        {
            v.AppendLine(WorldName[w] + " per seed: arm H G net H5 rise(helpful 31-40 minus 1-10) b types");
            for (int s = 0; s < Seeds; s++)
            {
                var line = new StringBuilder("  seed " + s + ":");
                for (int a = 0; a < 4; a++)
                {
                    var r = R[w, s, a];
                    line.Append(string.Format(IC, " | {0} {1} {2} {3} {4} {5:F2} {6:F3} {7}", ArmName[a], r.H, r.G, Net(r), r.H5, Rise(r), r.B, r.TypesDone));
                }
                v.AppendLine(line.ToString());
            }
        }

        var c = new StringBuilder("Danger toy v0.3 checks (reported, not scored)\n");
        var again = Run(0, 0, 0);
        c.AppendLine(string.Format("Determinism: DANGEROUS seed 0 arm N fingerprint {0} / {1} -> {2}", R[0, 0, 0].Fingerprint, again.Fingerprint, again.Fingerprint == R[0, 0, 0].Fingerprint ? "identical" : "DIFFERENT"));
        for (int w = 0; w < 2; w++)
        {
            int maxNew = 0, sumH = 0, sumG = 0;
            for (int s = 0; s < Seeds; s++) { maxNew = Math.Max(maxNew, R[w, s, 3].NewTypesEngagedAfterWarm); sumH += R[w, s, 3].H; sumG += R[w, s, 3].G; }
            c.AppendLine(string.Format("Avoidance trap ({0}, TRAP: delta 0.25, no sampling): new types engaged on first arrival after warm-up, max over seeds = {1}; total H {2}, G {3} over 10 seeds (warm-up engagements included)", WorldName[w], maxNew, sumH, sumG));
        }
        for (int w = 0; w < 2; w++)
        {
            var sb = new StringBuilder("Base rate b, " + WorldName[w] + " (mean over seeds):");
            for (int a = 0; a < 4; a++) { double m = 0; for (int s = 0; s < Seeds; s++) m += R[w, s, a].B; sb.Append(string.Format(IC, " {0} {1:F3}", ArmName[a], m / Seeds)); }
            c.AppendLine(sb.ToString());
        }
        for (int w = 0; w < 2; w++)
        {
            var sb = new StringBuilder("Means over seeds, " + WorldName[w] + ": arm H G net H5");
            for (int a = 0; a < 4; a++)
            {
                double h = 0, g = 0, h5 = 0; for (int s = 0; s < Seeds; s++) { h += R[w, s, a].H; g += R[w, s, a].G; h5 += R[w, s, a].H5; }
                sb.Append(string.Format(IC, " | {0} {1:F0} {2:F0} {3:F0} {4:F0}", ArmName[a], h / Seeds, g / Seeds, (g - h) / Seeds, h5 / Seeds));
            }
            c.AppendLine(sb.ToString());
        }
        checks = c.ToString();
        return v.ToString();
    }
}
