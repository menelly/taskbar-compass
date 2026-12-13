param([string]$Destination = (Join-Path $PSScriptRoot '..'))
$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
& "$PSScriptRoot\Compile.ps1" -Output "$Destination\TaskbarCompassBar.exe"
Copy-Item -LiteralPath "$Destination\TaskbarCompassBar.exe" -Destination "$Destination\RestoreWindowsTaskbar.exe" -Force
Copy-Item -LiteralPath "$Destination\TaskbarCompassBar.exe" -Destination "$Destination\TaskbarCompass.exe" -Force
Copy-Item -LiteralPath "$PSScriptRoot\AppIcon.ico" -Destination "$Destination\TaskbarCompass.ico" -Force
