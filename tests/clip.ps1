# A short clip of the block: normal list, bundling, a filled line, a new deal, unfolding and folding.
# Needs a freshly loaded save in a slot started with session.ps1 -Full and the Debug DLL.
param(
    [Parameter(Mandatory)] [string]$Slot,
    [Parameter(Mandatory)] [string]$Out
)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..").Path

pwsh -NoProfile -File "$root\Workspace\tools\film\window-size.ps1" -Slot $Slot -Width 1920 -Height 1080
python -I "$root\Workspace\tools\film\film.py" --slot $Slot --out $Out --name orderwise --seconds 19 `
    --pre "settime 700" --pre "orderwise set language en" --pre "orderwise set threshold 4" --pre "orderwise set sounds on" --pre "orderwise deals 3" `
    --at 2.5 "orderwise deals 4" `
    --at 6 "orderwise give 0" `
    --at 9.5 "orderwise deals 1" `
    --at 13 "orderwise key" `
    --at 16 "orderwise key"
$code = $LASTEXITCODE
# The English setting is for the recording only.
python -I "$root\Workspace\tools\bridge\s1.py" --slot $Slot run "orderwise set language auto"
exit $code
