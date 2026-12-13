param([Parameter(Mandatory=$true)][string]$Output,[string]$Main='CompassBar.Program',[string]$Target='winexe',[string[]]$ExtraSources=@(),[string]$ReplacementSource='')
$ErrorActionPreference='Stop'
$framework=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf=Join-Path $framework 'WPF'
$integration=Get-ChildItem "$env:WINDIR\Microsoft.NET\assembly\GAC_MSIL\WindowsFormsIntegration" -Filter '*.dll' -Recurse | Select-Object -First 1 -ExpandProperty FullName
$sources=@(Get-ChildItem $PSScriptRoot -Filter '*.cs' | Where-Object {!$ReplacementSource -or $_.Name -ne 'ReplacementBar.cs'} | ForEach-Object FullName)
if($ReplacementSource){$sources+=$ReplacementSource}
$sources+=$ExtraSources
New-Item -ItemType Directory -Force ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($Output))) | Out-Null
& "$framework\csc.exe" /nologo "/target:$Target" /platform:x64 /optimize+ "/main:$Main" "/win32icon:$PSScriptRoot\AppIcon.ico" "/win32manifest:$PSScriptRoot\app.manifest" "/out:$Output" /reference:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Web.Extensions.dll,System.Xaml.dll "/reference:$wpf\PresentationCore.dll" "/reference:$wpf\PresentationFramework.dll" "/reference:$wpf\WindowsBase.dll" "/reference:$integration" @sources
if($LASTEXITCODE){throw 'Compilation failed.'}
