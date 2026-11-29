# Builds TaskbarGroups.exe: app groups on the real Windows taskbar (Ren's branch).
# Same compiler and the same original source files as the bar; only the starting point differs.
#   powershell -ExecutionPolicy Bypass -File Source\BuildGroupPanel.ps1 -Destination .\dist-groups
param([string]$Destination = (Join-Path $PSScriptRoot '..\dist-groups'))
$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force -Path $Destination | Out-Null
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /main:CompassBar.GroupPanel "/win32icon:$PSScriptRoot\AppIcon.ico" "/win32manifest:$PSScriptRoot\app.manifest" "/out:$Destination\TaskbarGroups.exe" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll "$PSScriptRoot\ReplacementBar.cs" "$PSScriptRoot\PetShop.cs" "$PSScriptRoot\RensGroups.cs" "$PSScriptRoot\GroupPanel.cs"
if ($LASTEXITCODE -ne 0) { throw 'Compilation failed.' }
"built $Destination\TaskbarGroups.exe"
