# verify.ps1 - compares a run's outputs with the published reference results, ignoring the run-stamp line.
# Usage:  powershell -NoProfile -ExecutionPolicy Bypass -File verify.ps1 [runDir]      (default .\results)
# Also checks that src\DangerToy.cs is the exact file that produced the published results.
# Lines that differ only in the printed last digit (an exact tie such as 0.578125 -> 0.57813 or 0.57812, which .NET Framework and
# .NET Core round differently) or in the sign of a printed zero ("-0.000" against "0.000") are reported as formatting-only.
param([string]$RunDir = "")
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$run = if ($RunDir) { $RunDir } else { Join-Path $here "results" }
$ref = Join-Path $here "reference-results"
$expected = "B57C13D6F7E0C7B845926F53564515267A72ECE05A7791DBC434026395C211B1"
$h = (Get-FileHash (Join-Path $here "src\DangerToy.cs") -Algorithm SHA256).Hash
"DangerToy.cs SHA-256 {0} -> {1}" -f $h, $(if ($h -eq $expected) { "matches the published run" } else { "DIFFERS from the published run" })
$IC = [Globalization.CultureInfo]::InvariantCulture
function Test-SameUpToFormat([string]$x, [string]$y) {
  $tx = $x -split '([\s,|\[\]]+)'; $ty = $y -split '([\s,|\[\]]+)'
  if ($tx.Count -ne $ty.Count) { return $false }
  for ($i = 0; $i -lt $tx.Count; $i++) {
    if ($tx[$i] -eq $ty[$i]) { continue }
    $a = 0.0; $b = 0.0
    if (-not ([double]::TryParse($tx[$i], [Globalization.NumberStyles]::Float, $IC, [ref]$a) -and [double]::TryParse($ty[$i], [Globalization.NumberStyles]::Float, $IC, [ref]$b))) { return $false }
    $dec = 0; if ($tx[$i] -match '\.(\d+)') { $dec = $Matches[1].Length }
    if ([math]::Abs($a - $b) -gt 1.0001 * [math]::Pow(10, -$dec)) { return $false }
  }
  return $true
}
$bad = 0
foreach ($f in "verdicts.txt", "checks.txt", "estimates.csv") {
  $a = @([IO.File]::ReadAllLines((Join-Path $run $f)) | Where-Object { $_ -notlike "Run at *" })
  $b = @([IO.File]::ReadAllLines((Join-Path $ref $f)) | Where-Object { $_ -notlike "Run at *" })
  if ($a.Count -ne $b.Count) { $bad++; "{0}: {1} lines against {2} in the reference" -f $f, $a.Count, $b.Count; continue }
  $real = 0; $fmt = 0
  for ($i = 0; $i -lt $a.Count; $i++) {
    if ($a[$i] -ceq $b[$i]) { continue }
    if (Test-SameUpToFormat $a[$i] $b[$i]) { $fmt++ } else { $real++; if ($real -le 5) { "   run: " + $a[$i]; "   ref: " + $b[$i] } }
  }
  if ($real) { $bad++; "{0}: {1} lines differ in value" -f $f, $real }
  elseif ($fmt) { "{0}: same values as the reference; {1} line(s) differ only in the printed last digit or the sign of zero" -f $f, $fmt }
  else { "{0}: identical to the reference ({1} lines)" -f $f, $a.Count }
}
if ($bad) { "RESULT: differences found"; exit 1 } else { "RESULT: reproduces the published results" }
