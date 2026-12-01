# run-danger-toy.ps1 - runs the toy on Windows with nothing installed beyond Windows PowerShell (.NET Framework).
# This is how the published results were produced. Usage:  powershell -NoProfile -ExecutionPolicy Bypass -File run-danger-toy.ps1 [outDir]
# Output (default .\results): verdicts.txt, checks.txt, estimates.csv. Takes a few seconds.
param([string]$OutDir = "")
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$src = Join-Path $here "src\DangerToy.cs"
$out = if ($OutDir) { $OutDir } else { Join-Path $here "results" }
New-Item -ItemType Directory -Force $out | Out-Null
$cp = New-Object System.CodeDom.Compiler.CompilerParameters
$cp.CompilerOptions = "/optimize+"; [void]$cp.ReferencedAssemblies.Add("System.dll"); [void]$cp.ReferencedAssemblies.Add("System.Core.dll"); $cp.GenerateInMemory = $true
Add-Type -Path $src -CompilerParameters $cp
$enc = New-Object Text.UTF8Encoding($false)
$t0 = Get-Date
$est = $null; $chk = $null
$v = [DangerToy]::RunAll([ref]$est, [ref]$chk)
$stamp = "Run at " + (Get-Date).ToUniversalTime().ToString("yyyy-MM-dd HH:mm 'UTC'") + " in " + [math]::Round(((Get-Date) - $t0).TotalSeconds, 1) + " s; source SHA-256 " + (Get-FileHash $src -Algorithm SHA256).Hash
[IO.File]::WriteAllText((Join-Path $out "verdicts.txt"), $v + $stamp + "`n", $enc)
[IO.File]::WriteAllText((Join-Path $out "checks.txt"), $chk + $stamp + "`n", $enc)
[IO.File]::WriteAllText((Join-Path $out "estimates.csv"), $est, $enc)
$v; $chk; $stamp
