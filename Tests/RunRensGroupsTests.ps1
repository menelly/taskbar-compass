# Builds and runs the RensGroups checks. Opens NO windows: it is a console program that only calls
# the sorting, naming and saving code. Safe to run while someone is looking at the screen.
#   powershell -ExecutionPolicy Bypass -File Tests\RunRensGroupsTests.ps1
$ErrorActionPreference='Stop'
$stage=Join-Path ([IO.Path]::GetTempPath()) ('RensGroupsTests-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage -Force | Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$exe=Join-Path $stage 'RensGroupsTests.exe'
& $compiler /nologo /target:exe /platform:x64 /main:CompassBar.RensGroupsTests "/out:$exe" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll (Join-Path $PSScriptRoot '..\Source\ReplacementBar.cs') (Join-Path $PSScriptRoot '..\Source\PetShop.cs') (Join-Path $PSScriptRoot '..\Source\RensGroups.cs') (Join-Path $PSScriptRoot '..\Source\GroupPanel.cs') (Join-Path $PSScriptRoot 'RensGroupsTests.cs')
if($LASTEXITCODE -ne 0){throw 'RensGroups test compilation failed'}
& $exe
$code=$LASTEXITCODE
Remove-Item -Recurse -Force $stage -ErrorAction SilentlyContinue
if($code -ne 0){throw 'RensGroups checks failed'}
