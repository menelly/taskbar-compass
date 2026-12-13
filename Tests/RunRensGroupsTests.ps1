# Builds and runs the RensGroups checks. Opens NO windows: it is a console program that only calls
# the sorting, naming and saving code. Safe to run while someone is looking at the screen.
#   powershell -ExecutionPolicy Bypass -File Tests\RunRensGroupsTests.ps1
$ErrorActionPreference='Stop'
$stage=Join-Path ([IO.Path]::GetTempPath()) ('RensGroupsTests-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage -Force | Out-Null
$exe=Join-Path $stage 'RensGroupsTests.exe'
& (Join-Path $PSScriptRoot '..\Source\Compile.ps1') -Output $exe -Main 'CompassBar.RensGroupsTests' -Target 'exe' -ExtraSources @((Join-Path $PSScriptRoot 'RensGroupsTests.cs'))
& $exe
$code=$LASTEXITCODE
Write-Output "Test evidence: $stage"
if($code -ne 0){throw 'RensGroups checks failed'}
