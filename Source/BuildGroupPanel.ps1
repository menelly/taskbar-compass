# Builds TaskbarGroups.exe: app groups on the real Windows taskbar (Ren's branch).
# Same compiler and the same original source files as the bar; only the starting point differs.
#   powershell -ExecutionPolicy Bypass -File Source\BuildGroupPanel.ps1 -Destination .\dist-groups
param([string]$Destination = (Join-Path $PSScriptRoot '..\dist-groups'))
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
& "$PSScriptRoot\Compile.ps1" -Output "$Destination\TaskbarGroups.exe" -Main 'CompassBar.GroupPanel'
"built $Destination\TaskbarGroups.exe"
