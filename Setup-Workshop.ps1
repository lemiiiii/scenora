$ErrorActionPreference = 'Stop'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$scratch = Join-Path ([IO.Path]::GetTempPath()) ('Scenora-workshop-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
try {
    $archive = Join-Path $scratch 'depot.zip'
    Invoke-WebRequest -UseBasicParsing 'https://github.com/SteamRE/DepotDownloader/releases/download/DepotDownloader_3.4.0/DepotDownloader-windows-x64.zip' -OutFile $archive
    if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne '41C9E9F0DF54B3AD02E67A11726756E5C73283BD7C2E1B04ACFA5AE4C2ED3767') { throw 'DepotDownloader SHA-256 mismatch' }
    $unpacked = Join-Path $scratch 'unpacked'
    Expand-Archive -LiteralPath $archive -DestinationPath $unpacked
    if (-not (Test-Path -LiteralPath (Join-Path $unpacked 'DepotDownloader.exe'))) { throw 'Missing DepotDownloader.exe' }
    $destination = Join-Path $PSScriptRoot 'runtime\depot'
    New-Item -ItemType Directory -Path $destination -Force | Out-Null
    Get-ChildItem -LiteralPath $unpacked | Copy-Item -Destination $destination -Recurse -Force
    Write-Host 'Workshop downloader ready.'
} finally {
    $full = [IO.Path]::GetFullPath($scratch)
    $tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    if ($full.StartsWith($tempRoot,[StringComparison]::OrdinalIgnoreCase) -and (Split-Path $full -Leaf) -like 'Scenora-workshop-*') { Remove-Item -LiteralPath $full -Recurse -Force }
}
