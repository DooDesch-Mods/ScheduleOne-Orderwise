# The same checks on the 0.4.8 beta copy (slot 7). Needs the Debug DLL. Waits for a free place, stages the slot,
# runs tests/orderwise_test.py against it and puts the slot back.
param(
    [int]$WaitMinutes = 90
)
$ErrorActionPreference = 'Stop'
$mod = (Resolve-Path "$PSScriptRoot\..").Path
$beta = Join-Path (Resolve-Path "$mod\..").Path 'Workspace\tools\beta048'
$dll = Join-Path $mod 'bin\Debug\net6.0\Orderwise.dll'
if (-not (Test-Path $dll)) { Write-Host "no DLL at $dll"; exit 1 }

$until = (Get-Date).AddMinutes($WaitMinutes)
# stage.ps1 does not count a reservation of slot 7 itself, so one held by another session is checked here.
$reserved = Join-Path (Resolve-Path "$mod\..").Path '.s1mcp\game-limit\mptest7'
while ($true) {
    while ((Test-Path $reserved) -and (Get-Date) -lt $until) { Start-Sleep -Seconds 30 }
    if (Test-Path $reserved) { Write-Host 'gave up: slot 7 stays reserved'; exit 4 }
    pwsh -NoProfile -File "$beta\stage.ps1" -Dlls $dll
    $staged = $LASTEXITCODE
    # 3: another session holds slot 7, 4: two test games already run.
    if ($staged -notin 3, 4) { break }
    if ((Get-Date) -ge $until) { Write-Host 'gave up waiting for slot 7'; exit $staged }
    Start-Sleep -Seconds 30
}

$code = 1
try {
    if ($staged -ne 0) { throw "stage.ps1 ended with exit code $staged" }
    python -I "$beta\s1beta.py" --load 5
    if ($LASTEXITCODE -ne 0) { throw 'the save did not load' }
    $out = Join-Path $PSScriptRoot 'out\shots048'
    New-Item -ItemType Directory -Force $out | Out-Null
    $env:ORDERWISE_S1 = "$beta\s1beta.py"
    python -I "$PSScriptRoot\orderwise_test.py" mptest7 --shots $out
    $code = $LASTEXITCODE
} finally {
    pwsh -NoProfile -File "$beta\stage.ps1" -Restore
}
exit $code
