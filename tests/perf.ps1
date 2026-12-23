# Frame cost under load with Snitch. For session.ps1:
#   session.ps1 -Build <worktree> -Mods Snitch -Check <worktree>\tests\perf.ps1 -Full
$ErrorActionPreference = 'Stop'
if (-not $env:S1_SLOT) { Write-Host 'S1_SLOT is not set; start this through session.ps1 -Check'; exit 1 }
python -I "$PSScriptRoot\perf.py" $env:S1_SLOT
exit $LASTEXITCODE
