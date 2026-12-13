param([string]$Destination=(Join-Path $PSScriptRoot 'release-output'))
$ErrorActionPreference='Stop'
$dist=Join-Path $PSScriptRoot 'dist'
& "$PSScriptRoot\Tests\RunCombinedTests.ps1"
& "$PSScriptRoot\Source\BuildReplacement.ps1" -Destination $dist
& "$PSScriptRoot\Source\BuildGroupPanel.ps1" -Destination $dist
$stage=Join-Path $PSScriptRoot ('work\release-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force "$stage\Verification",$Destination | Out-Null
foreach($name in @('TaskbarCompass.exe','RestoreWindowsTaskbar.exe','TaskbarGroups.exe','TaskbarCompass.ico')){Copy-Item -LiteralPath (Join-Path $dist $name) -Destination $stage}
Copy-Item "$PSScriptRoot\Source","$PSScriptRoot\Tests" $stage -Recurse
Copy-Item "$PSScriptRoot\README_RELEASE.md" "$stage\README.md"
Copy-Item "$PSScriptRoot\ACE_BRANCH_NOTES.md" "$stage\ACE_BRANCH_NOTES.md"
Copy-Item "$PSScriptRoot\RELEASE_NOTES.md","$PSScriptRoot\InstallTaskbarCompass.ps1" $stage
Copy-Item "$PSScriptRoot\work\tests\combined-validation.txt","$PSScriptRoot\work\tests\integration-validation.txt" "$stage\Verification"
$revision=if($env:GITHUB_SHA){$env:GITHUB_SHA}else{git -C $PSScriptRoot rev-parse HEAD}
@("Source revision: $revision",'Ace base: 7419e556e6a0c535f1961c6b1e3688994b15346a') | Set-Content "$stage\SOURCE_REVISION.txt" -Encoding utf8
$hashes=foreach($file in Get-ChildItem $stage -Recurse -File){$relative=$file.FullName.Substring($stage.Length+1).Replace('\','/');"$((Get-FileHash $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant())  $relative"}
$hashes | Set-Content "$stage\SHA256SUMS.txt" -Encoding utf8
$zip=Join-Path $Destination 'TaskbarCompass-v1.4.0-win-x64.zip'
Compress-Archive -Path "$stage\*" -DestinationPath $zip -Force
"$((Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant())  TaskbarCompass-v1.4.0-win-x64.zip" | Set-Content (Join-Path $Destination 'TaskbarCompass-v1.4.0-win-x64.zip.sha256') -Encoding ascii
Write-Output "Release package: $zip"
