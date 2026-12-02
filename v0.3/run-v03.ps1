# run-v03.ps1 - toy v0.3 (the first encounter: a novelty prior, engage or avoid), as run on 2026-12-02.
# Usage:  powershell -NoProfile -ExecutionPolicy Bypass -File v0.3\run-v03.ps1 [outDir]      (a few seconds)
# Output (default v0.3\results): verdicts.txt, checks.txt, per-type.csv; then compares them with v0.3\reference-results\
# (ignoring the run-stamp lines).
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $here "src\DangerToy3.cs"
$out = if ($OutDir) { $OutDir } else { Join-Path $here "results" }
New-Item -ItemType Directory -Force $out | Out-Null
$cp = New-Object System.CodeDom.Compiler.CompilerParameters
$cp.CompilerOptions = "/optimize+"; [void]$cp.ReferencedAssemblies.Add("System.dll"); [void]$cp.ReferencedAssemblies.Add("System.Core.dll"); $cp.GenerateInMemory = $true
Add-Type -Path $src -CompilerParameters $cp
$enc = New-Object Text.UTF8Encoding($false)
$t0 = Get-Date
$csv = $null; $chk = $null
$v = [DangerToy3]::RunAll([ref]$csv, [ref]$chk)
$stamp = "Run at " + (Get-Date).ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'") + " in " + [math]::Round(((Get-Date) - $t0).TotalSeconds, 1) + " s; source SHA-256 " + (Get-FileHash $src -Algorithm SHA256).Hash
[IO.File]::WriteAllText((Join-Path $out "verdicts.txt"), $v + $stamp + "`n", $enc)
[IO.File]::WriteAllText((Join-Path $out "checks.txt"), $chk + $stamp + "`n", $enc)
[IO.File]::WriteAllText((Join-Path $out "per-type.csv"), $csv, $enc)
$v.Split("`n")[0..7] -join "`n"
$bad = 0
foreach ($f in "verdicts.txt", "checks.txt", "per-type.csv") {
  $a = @([IO.File]::ReadAllLines((Join-Path $out $f)) | Where-Object { $_ -notlike "Run at *" })
  $b = @([IO.File]::ReadAllLines((Join-Path $here "reference-results\$f")) | Where-Object { $_ -notlike "Run at *" })
  $d = 0; for ($i = 0; $i -lt [math]::Max($a.Count, $b.Count); $i++) { if ($i -ge $a.Count -or $i -ge $b.Count -or $a[$i] -cne $b[$i]) { $d++ } }
  if ($d) { $bad++; "{0}: {1} lines differ from the reference" -f $f, $d } else { "{0}: identical to the reference ({1} lines)" -f $f, $a.Count }
}
if ($bad) { "RESULT: differences found"; exit 1 } else { "RESULT: reproduces the published v0.3 results" }
