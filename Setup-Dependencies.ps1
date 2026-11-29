$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$sevenZip = Get-Command 7z.exe -ErrorAction SilentlyContinue
$sevenZipPath = if ($sevenZip) { $sevenZip.Source } else { Join-Path $env:ProgramFiles '7-Zip\7z.exe' }
if (-not (Test-Path -LiteralPath $sevenZipPath)) { throw 'Install 7-Zip before running this script: https://www.7-zip.org/' }
$scratch = Join-Path ([IO.Path]::GetTempPath()) ('Shijing-dependencies-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
function Get-VerifiedPackage($Url, $Destination, $Sha256) {
    Invoke-WebRequest -UseBasicParsing -Uri $Url -OutFile $Destination
    if ((Get-FileHash -LiteralPath $Destination -Algorithm SHA256).Hash -ne $Sha256) { throw "SHA-256 mismatch: $Destination" }
}
try {
    $sdk = Join-Path $scratch 'webview2.zip'
    Get-VerifiedPackage 'https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/1.0.2903.40/microsoft.web.webview2.1.0.2903.40.nupkg' $sdk 'EF128016DD1E51C59178C827ED5B8AA3322C57AFA8675D930F8109505542AD74'
    $sdkDir = Join-Path $scratch 'sdk'
    Expand-Archive -LiteralPath $sdk -DestinationPath $sdkDir
    $runtime = Join-Path $PSScriptRoot 'runtime'
    New-Item -ItemType Directory -Path $runtime -Force | Out-Null
    $source = Get-Content -LiteralPath (Join-Path $runtime 'source.json') -Raw | ConvertFrom-Json
    $archive = Join-Path $scratch 'mpv.7z'
    Get-VerifiedPackage $source.browser_download_url $archive ($source.digest -replace '^sha256:', '')
    $mpvDir = Join-Path $scratch 'mpv'
    & $sevenZipPath x $archive "-o$mpvDir" -y | Out-Null
    if ($LASTEXITCODE -ne 0 -or -not (Test-Path (Join-Path $mpvDir 'mpv.exe'))) { throw 'mpv extraction failed' }
    Copy-Item -LiteralPath (Join-Path $sdkDir 'lib\net462\Microsoft.Web.WebView2.Core.dll') -Destination $PSScriptRoot -Force
    Copy-Item -LiteralPath (Join-Path $sdkDir 'lib\net462\Microsoft.Web.WebView2.WinForms.dll') -Destination $PSScriptRoot -Force
    Copy-Item -LiteralPath (Join-Path $sdkDir 'runtimes\win-x64\native\WebView2Loader.dll') -Destination $PSScriptRoot -Force
    Copy-Item -LiteralPath (Join-Path $sdkDir 'LICENSE.txt') -Destination (Join-Path $runtime 'webview2-LICENSE.txt') -Force
    Get-ChildItem -LiteralPath $mpvDir | Copy-Item -Destination $runtime -Recurse -Force
    Write-Host 'Dependencies ready. Run .\Build.ps1 next.'
} finally {
    $resolvedScratch = [IO.Path]::GetFullPath($scratch)
    $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    if ($resolvedScratch.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase) -and (Split-Path $resolvedScratch -Leaf) -like 'Shijing-dependencies-*') {
        Remove-Item -LiteralPath $resolvedScratch -Recurse -Force
    }
}
