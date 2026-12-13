$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot -Parent
$stage=Join-Path $root 'work\tests'
New-Item -ItemType Directory -Force $stage | Out-Null
$extra=@(Get-ChildItem $PSScriptRoot -Filter '*.cs' | ForEach-Object FullName)
& "$root\Source\Compile.ps1" -Output "$stage\CombinedTests.exe" -Main 'CompassBar.CombinedTests' -Target 'exe' -ExtraSources $extra
& "$stage\CombinedTests.exe"
if($LASTEXITCODE){throw 'Combined regression checks failed.'}
