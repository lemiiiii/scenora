param([string]$InstallRoot=$PSScriptRoot)
$ErrorActionPreference='Stop'
$ProgressPreference='SilentlyContinue'
# Do not inherit incompatible PowerShell 7 module paths in Windows PowerShell 5.1.
$env:PSModulePath=(Join-Path $PSHOME 'Modules')+';'+(Join-Path $env:ProgramFiles 'WindowsPowerShell\Modules')
[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12
$scratch=Join-Path ([IO.Path]::GetTempPath()) ('Scenora-runtime-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratch | Out-Null
$runtime=Join-Path $InstallRoot 'runtime'
New-Item -ItemType Directory -Path $runtime -Force | Out-Null
$log=Join-Path $InstallRoot 'runtime-install.log'
function Log($message){Add-Content -LiteralPath $log -Value $message -Encoding UTF8}
function Download($url,$path,$sha){Invoke-WebRequest -UseBasicParsing -Uri $url -OutFile $path; $stream=[IO.File]::OpenRead($path);$hasher=[Security.Cryptography.SHA256]::Create();try{$actual=[BitConverter]::ToString($hasher.ComputeHash($stream)).Replace('-','')}finally{$stream.Dispose();$hasher.Dispose()};if($actual -ne $sha){throw 'Downloaded package checksum mismatch'}}
try {
    Log ('Preparing runtime '+(Get-Date -Format s))
    $mpvArchive=Join-Path $scratch 'mpv.7z'
    Download 'https://github.com/shinchiro/mpv-winbuild-cmake/releases/download/20261111/mpv-x86_64-v3-20261111-git-bcde6b93cc.7z' $mpvArchive '804E18A59DC556C00DACAC17E2AA4E6ED9AEDD6DD985783B22B62EFABAAB141E'
    $mpvFolder=Join-Path $scratch 'mpv'
    New-Item -ItemType Directory -Path $mpvFolder | Out-Null
    $tar=Join-Path $env:WINDIR 'System32\tar.exe'
    if(-not (Test-Path -LiteralPath $tar)){throw 'Windows tar.exe is required. Update Windows 10/11 and try again.'}
    & $tar -xf $mpvArchive -C $mpvFolder
    if($LASTEXITCODE -ne 0 -or -not(Test-Path -LiteralPath (Join-Path $mpvFolder 'mpv.exe'))){throw 'mpv extraction failed'}
    Get-ChildItem -LiteralPath $mpvFolder | Copy-Item -Destination $runtime -Recurse -Force
    Log 'mpv ready'
    $depotArchive=Join-Path $scratch 'depot.zip'
    Download 'https://github.com/SteamRE/DepotDownloader/releases/download/DepotDownloader_3.4.0/DepotDownloader-windows-x64.zip' $depotArchive '41C9E9F0DF54B3AD02E67A11726756E5C73283BD7C2E1B04ACFA5AE4C2ED3767'
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $depotFolder=Join-Path $scratch 'depot'
    [IO.Compression.ZipFile]::ExtractToDirectory($depotArchive,$depotFolder)
    New-Item -ItemType Directory -Path (Join-Path $runtime 'depot') -Force | Out-Null
    Get-ChildItem -LiteralPath $depotFolder | Copy-Item -Destination (Join-Path $runtime 'depot') -Recurse -Force
    if(-not(Test-Path -LiteralPath (Join-Path $runtime 'depot\DepotDownloader.exe'))){throw 'Missing Steam downloader'}
    Log 'Steam downloader ready'
    function HasWebView {
        $keyPath='SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}'
        foreach($hive in @([Microsoft.Win32.RegistryHive]::LocalMachine,[Microsoft.Win32.RegistryHive]::CurrentUser)){
            foreach($view in @([Microsoft.Win32.RegistryView]::Registry32,[Microsoft.Win32.RegistryView]::Registry64)){
                $base=[Microsoft.Win32.RegistryKey]::OpenBaseKey($hive,$view)
                try{$key=$base.OpenSubKey($keyPath);if($null -ne $key){try{$version=[string]$key.GetValue('pv','');if($version -and $version -ne '0.0.0.0'){return $true}}finally{$key.Dispose()}}}finally{$base.Dispose()}
            }
        }
        return $false
    }
    $hasWebView=HasWebView
    if(-not $hasWebView){
        $bootstrapper=Join-Path $scratch 'MicrosoftEdgeWebview2Setup.exe'
        Invoke-WebRequest -UseBasicParsing -Uri 'https://go.microsoft.com/fwlink/p/?LinkId=2124703' -OutFile $bootstrapper
        $signature=Get-AuthenticodeSignature -LiteralPath $bootstrapper
        if($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch 'O=Microsoft Corporation'){throw 'WebView2 installer signature validation failed'}
        $setup=Start-Process -FilePath $bootstrapper -ArgumentList '/silent','/install' -Wait -PassThru -WindowStyle Hidden
        if($setup.ExitCode -ne 0){throw ('WebView2 installation failed: '+$setup.ExitCode)}
        if(-not (HasWebView)){throw 'WebView2 is still unavailable'}
    }
    New-Item -ItemType Directory -Path (Join-Path $InstallRoot 'data') -Force | Out-Null
    Log 'Runtime installation complete'
}catch{Log ('ERROR: '+$_.Exception.Message); Write-Error $_;exit 1}
finally{
    $full=[IO.Path]::GetFullPath($scratch)
    $tempRoot=[IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')+'\'
    if($full.StartsWith($tempRoot,[StringComparison]::OrdinalIgnoreCase) -and (Split-Path $full -Leaf) -like 'Scenora-runtime-*'){Remove-Item -LiteralPath $full -Recurse -Force}
}
