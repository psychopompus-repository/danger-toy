// Program.cs - command-line entry point for DangerToy.cs (added 2026-11-30 for the public release; DangerToy.cs is unchanged).
// Writes verdicts.txt, checks.txt and estimates.csv to the folder given as the first argument (default: results).
// The last line of verdicts.txt and checks.txt is a run stamp (time, duration, source hash); verify.ps1 ignores it.
using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

public static class Program
{
    public static int Main(string[] args)
    {
        string outDir = args.Length > 0 ? args[0] : "results";
        Directory.CreateDirectory(outDir);
        var t0 = DateTime.UtcNow;
        string est, chk;
        string v = DangerToy.RunAll(out est, out chk);
        string srcHash = "unknown";
        string src = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "DangerToy.cs");
        if (!File.Exists(src)) src = Path.Combine("src", "DangerToy.cs");
        if (File.Exists(src)) using (var sha = SHA256.Create()) srcHash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(src))).Replace("-", "");
        string stamp = "Run at " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm 'UTC'") + " in " + Math.Round((DateTime.UtcNow - t0).TotalSeconds, 1) + " s; source SHA-256 " + srcHash;
        var enc = new UTF8Encoding(false);
        File.WriteAllText(Path.Combine(outDir, "verdicts.txt"), v + stamp + "\n", enc);
        File.WriteAllText(Path.Combine(outDir, "checks.txt"), chk + stamp + "\n", enc);
        File.WriteAllText(Path.Combine(outDir, "estimates.csv"), est, enc);
        Console.Write(v); Console.Write(chk); Console.WriteLine(stamp);
        return 0;
    }
}
