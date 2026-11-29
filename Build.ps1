$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Path (Join-Path $PSScriptRoot 'data') -Force | Out-Null
foreach ($dependency in @('Microsoft.Web.WebView2.Core.dll','Microsoft.Web.WebView2.WinForms.dll','WebView2Loader.dll')) {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $dependency))) { throw 'Missing dependencies. Run .\Setup-Dependencies.ps1 first.' }
}
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $framework 'WPF'
& (Join-Path $framework 'csc.exe') /nologo /target:exe "/out:$PSScriptRoot\data\IconAssets.exe" /reference:System.Drawing.dll "$PSScriptRoot\IconAssets.cs"
if ($LASTEXITCODE -ne 0) { throw 'Icon build failed' }
& "$PSScriptRoot\data\IconAssets.exe" "$PSScriptRoot"
& (Join-Path $framework 'csc.exe') /nologo /target:winexe /platform:x64 /optimize+ "/win32icon:$PSScriptRoot\Shijing.ico" "/win32manifest:$PSScriptRoot\app.manifest" "/out:$PSScriptRoot\Shijing.exe" /reference:System.dll /reference:System.Core.dll /reference:System.Net.Http.dll /reference:System.Web.Extensions.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xml.dll "/reference:$PSScriptRoot\Microsoft.Web.WebView2.Core.dll" "/reference:$PSScriptRoot\Microsoft.Web.WebView2.WinForms.dll" "/reference:$wpf\PresentationCore.dll" "/reference:$wpf\PresentationFramework.dll" "/reference:$wpf\WindowsBase.dll" "/reference:$framework\System.Xaml.dll" "$PSScriptRoot\DynamicWallpaper.cs" "$PSScriptRoot\Catalog.cs" "$PSScriptRoot\HeartButton.cs" "$PSScriptRoot\QuarkDirectory.cs" "$PSScriptRoot\Theme.cs" "$PSScriptRoot\ArtworkPreview.cs" "$PSScriptRoot\IdleUpdater.cs" "$PSScriptRoot\Workshop.cs" "$PSScriptRoot\WorkshopDownloads.cs" "$PSScriptRoot\Favorites.cs" "$PSScriptRoot\FavoriteSharing.cs" "$PSScriptRoot\WallpaperDownloads.cs" "$PSScriptRoot\MpkgImporter.cs" "$PSScriptRoot\QuarkBrowser.cs" "$PSScriptRoot\SceneSurface.cs" "$PSScriptRoot\RendererLifetime.cs" "$PSScriptRoot\WallpaperScreenSaver.cs" "$PSScriptRoot\LockScreenWallpaper.cs" "$PSScriptRoot\RandomWallpapers.cs"
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }


