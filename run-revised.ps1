# run-revised.ps1 - the re-analysis with the corrected estimator (added 2026-12-02). Windows PowerShell only, nothing to install.
# Compiles src\DangerToy.cs (unchanged: the simulation and the published estimator) with src\DangerToyRevised.cs and re-analyses the
# same worlds. Usage:  powershell -NoProfile -ExecutionPolicy Bypass -File run-revised.ps1 [outDir]
# Output (default .\results-revised): revised-verdicts.txt, revised-checks.txt, revised-estimates.csv. Compare with reference-results-revised\.
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $here "src\DangerToy.cs"; $src2 = Join-Path $here "src\DangerToyRevised.cs"
$out = if ($OutDir) { $OutDir } else { Join-Path $here "results-revised" }
New-Item -ItemType Directory -Force $out | Out-Null
$cp = New-Object System.CodeDom.Compiler.CompilerParameters
$cp.CompilerOptions = "/optimize+"; [void]$cp.ReferencedAssemblies.Add("System.dll"); [void]$cp.ReferencedAssemblies.Add("System.Core.dll"); $cp.GenerateInMemory = $true
Add-Type -Path @($src, $src2) -CompilerParameters $cp
$enc = New-Object Text.UTF8Encoding($false)
$t0 = Get-Date
$est = $null; $chk = $null
$v = [DangerToyRevised]::RunAll([ref]$est, [ref]$chk)
$stamp = "Run at " + (Get-Date).ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'") + " in " + [math]::Round(((Get-Date) - $t0).TotalSeconds, 1) + " s; DangerToy.cs SHA-256 " + (Get-FileHash $src).Hash + ", DangerToyRevised.cs SHA-256 " + (Get-FileHash $src2).Hash
[IO.File]::WriteAllText((Join-Path $out "revised-verdicts.txt"), $v + $stamp + "`n", $enc)
[IO.File]::WriteAllText((Join-Path $out "revised-checks.txt"), $chk + $stamp + "`n", $enc)
[IO.File]::WriteAllText((Join-Path $out "revised-estimates.csv"), $est, $enc)
$v; $chk; $stamp
