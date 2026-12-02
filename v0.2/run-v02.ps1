# run-v02.ps1 - toy v0.2 (the context inferred from a drifting trace, and the lag profile), as run on 2026-12-02.
# Usage:  powershell -NoProfile -ExecutionPolicy Bypass -File v0.2\run-v02.ps1 [outDir]      (about 2 minutes)
# Output (default v0.2\results): verdicts.txt, checks.txt, estimates.csv, lags.csv, v01-compat.csv; then compares them with
# v0.2\reference-results\ (ignoring the run-stamp lines). Check C1 compares v0.2's h = 5 rows with v0.1's reference-results.
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $here "src\DangerToy2.cs"
$out = if ($OutDir) { $OutDir } else { Join-Path $here "results" }
New-Item -ItemType Directory -Force $out | Out-Null
$cp = New-Object System.CodeDom.Compiler.CompilerParameters
$cp.CompilerOptions = "/optimize+"; [void]$cp.ReferencedAssemblies.Add("System.dll"); [void]$cp.ReferencedAssemblies.Add("System.Core.dll"); $cp.GenerateInMemory = $true
Add-Type -Path $src -CompilerParameters $cp
$enc = New-Object Text.UTF8Encoding($false)
$t0 = Get-Date
$est = $null; $lags = $null; $compat = $null; $chk = $null
$v = [DangerToy2]::RunAll([ref]$est, [ref]$lags, [ref]$compat, [ref]$chk)
$v01 = @([IO.File]::ReadAllText((Join-Path (Split-Path -Parent $here) "reference-results\estimates.csv")).Replace("`r`n", "`n").Split("`n") | Select-Object -Skip 1 | Where-Object { $_ -ne "" -and $_.Split(",")[6] -eq "5" })
$v02 = @($compat.Replace("`r`n", "`n").Split("`n") | Where-Object { $_ -ne "" })
$nSame = 0; for ($i = 0; $i -lt [math]::Min($v01.Count, $v02.Count); $i++) { if ($v01[$i] -eq $v02[$i]) { $nSame++ } }
$c1 = "C1 v0.1's h = 5 rows: $nSame of $($v01.Count) identical (v0.2 produced $($v02.Count)) -> " + $(if ($nSame -eq $v01.Count -and $v02.Count -eq $v01.Count) { "identical" } else { "DIFFERENT" })
$stamp = "Run at " + (Get-Date).ToUniversalTime().ToString("yyyy-MM-dd HH:mm:ss 'UTC'") + " in " + [math]::Round(((Get-Date) - $t0).TotalSeconds, 1) + " s; source SHA-256 " + (Get-FileHash $src -Algorithm SHA256).Hash
[IO.File]::WriteAllText((Join-Path $out "verdicts.txt"), $v + $stamp + "`n", $enc)
[IO.File]::WriteAllText((Join-Path $out "checks.txt"), $chk + $c1 + "`n" + $stamp + "`n", $enc)
[IO.File]::WriteAllText((Join-Path $out "estimates.csv"), $est, $enc)
[IO.File]::WriteAllText((Join-Path $out "lags.csv"), $lags, $enc)
[IO.File]::WriteAllText((Join-Path $out "v01-compat.csv"), $compat, $enc)
$v.Split("`n")[0..12] -join "`n"
$c1
# compare with the published reference, ignoring stamp lines
$bad = 0
foreach ($f in "verdicts.txt", "checks.txt", "estimates.csv", "lags.csv", "v01-compat.csv") {
  $a = @([IO.File]::ReadAllLines((Join-Path $out $f)) | Where-Object { $_ -notlike "Run at *" })
  $b = @([IO.File]::ReadAllLines((Join-Path $here "reference-results\$f")) | Where-Object { $_ -notlike "Run at *" })
  $d = 0; for ($i = 0; $i -lt [math]::Max($a.Count, $b.Count); $i++) { if ($i -ge $a.Count -or $i -ge $b.Count -or $a[$i] -cne $b[$i]) { $d++ } }
  if ($d) { $bad++; "{0}: {1} lines differ from the reference" -f $f, $d } else { "{0}: identical to the reference ({1} lines)" -f $f, $a.Count }
}
if ($bad) { "RESULT: differences found"; exit 1 } else { "RESULT: reproduces the published v0.2 results" }
