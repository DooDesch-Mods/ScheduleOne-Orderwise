# Everything for one test game: the checks, then a clean state and the clip. For session.ps1:
#   session.ps1 -Build <worktree> -Check <worktree>\tests\check.ps1 -Full
# Output lands in tests/out/ (shots and clip).
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path
$slot = $env:S1_SLOT
if (-not $slot) { Write-Host 'S1_SLOT is not set; start this through session.ps1 -Check'; exit 1 }
$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force "$out\shots", "$out\clip" | Out-Null

python -I "$PSScriptRoot\orderwise_test.py" $slot --shots "$out\shots"
$tests = $LASTEXITCODE

python -I "$root\Workspace\tools\bridge\s1.py" --slot $slot run "orderwise reset"
Start-Sleep -Seconds 6
pwsh -NoProfile -File "$PSScriptRoot\clip.ps1" -Slot $slot -Out "$out\clip"
$clip = $LASTEXITCODE

Write-Host "===== checks exit $tests, clip exit $clip"
exit [Math]::Max($tests, $clip)
