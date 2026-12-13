$ErrorActionPreference='Stop'
$stage=Join-Path ([IO.Path]::GetTempPath()) ('TaskbarCompassTests-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $stage -Force | Out-Null
$source=[IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\Source\ReplacementBar.cs'))
$anchor='Shown+=delegate{Initialize();};'
if(-not $source.Contains($anchor)){throw 'Initialization isolation anchor missing'}
$source=$source.Replace($anchor,'')
$testSource=Join-Path $stage 'ClickSource.cs'
[IO.File]::WriteAllText($testSource,$source)
$exe=Join-Path $stage 'LauncherClickTests.exe'
& (Join-Path $PSScriptRoot '..\Source\Compile.ps1') -Output $exe -Main 'CompassBar.LauncherClickTests' -ReplacementSource $testSource -ExtraSources @((Join-Path $PSScriptRoot 'LauncherClickTests.cs'),(Join-Path $PSScriptRoot 'GroupIconTests.cs'))
$test=Start-Process -FilePath $exe -WindowStyle Hidden -Wait -PassThru
Get-Content (Join-Path $stage 'launcher-click-validation.txt')
if($test.ExitCode -ne 0){throw 'Click regression failed'}
