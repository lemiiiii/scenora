param([string]$Version='0.1.0',[string]$Compiler=(Join-Path $env:LOCALAPPDATA 'ScenoraBuildTools\InnoSetup\ISCC.exe'))
$ErrorActionPreference='Stop'
if($Version -notmatch '^\d+\.\d+\.\d+$'){throw 'Version must be major.minor.patch'}
if(-not(Test-Path -LiteralPath $Compiler)){throw 'Install Inno Setup 7 and pass -Compiler path\to\ISCC.exe'}
$root=Split-Path $PSScriptRoot
$stage=Join-Path ([IO.Path]::GetTempPath()) ('Scenora-release-'+[Guid]::NewGuid().ToString('N'))
$source=Join-Path $stage 'source'
$payload=Join-Path $stage 'Scenora'
$output=Join-Path $root 'release'
New-Item -ItemType Directory -Path $source,$payload,$output -Force | Out-Null
Push-Location $root
try {
    # Build from the publication file list, never from personal data or downloaded wallpapers.
    $files=git ls-files
    if($LASTEXITCODE -ne 0){throw 'git file inventory failed'}
    foreach($file in $files){$destination=Join-Path $source $file;New-Item -ItemType Directory -Path (Split-Path $destination) -Force | Out-Null;Copy-Item -LiteralPath (Join-Path $root $file) -Destination $destination}
    foreach($name in @('Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll')){Copy-Item -LiteralPath (Join-Path $root $name) -Destination $source}
    & (Join-Path $source 'Build.ps1')
    foreach($name in @('Shijing.exe','Shijing.ico','Shijing-icon.png','Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll','README.md','THIRD_PARTY.md','Start.cmd')){Copy-Item -LiteralPath (Join-Path $source $name) -Destination $payload}
    foreach($file in $files | Where-Object {$_ -like 'runtime/scene/*' -or $_ -in @('runtime/source.json','runtime/webview2-LICENSE.txt')}){$destination=Join-Path $payload $file;New-Item -ItemType Directory -Path (Split-Path $destination) -Force | Out-Null;Copy-Item -LiteralPath (Join-Path $root $file) -Destination $destination}
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'InstallRuntime.ps1') -Destination $payload
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Prepare.cmd') -Destination $payload
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'InstallInfo.txt') -Destination (Join-Path $payload 'INSTALL.txt')
    & $Compiler "/DAppVersion=$Version" "/DPayloadDir=$payload" "/DOutputDir=$output" (Join-Path $PSScriptRoot 'Scenora.iss')
    if($LASTEXITCODE -ne 0){throw 'Installer compilation failed'}
    $portable=Join-Path $output "Scenora-$Version-windows-x64-portable.zip"
    Compress-Archive -LiteralPath $payload -DestinationPath $portable -Force
    $assets=@((Join-Path $output "Scenora-$Version-windows-x64-setup.exe"),$portable)
    $checksums=foreach($asset in $assets){(Get-FileHash -LiteralPath $asset -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+(Split-Path $asset -Leaf)}
    [IO.File]::WriteAllLines((Join-Path $output 'SHA256SUMS.txt'),$checksums,[Text.UTF8Encoding]::new($false))
    Write-Output "Release assets: $output"
    Write-Output "Isolated payload: $payload"
} finally {Pop-Location}
