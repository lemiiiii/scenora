param([Parameter(Mandatory=$true)][ValidateSet('ExplorerTabTests','QuarkAuthTests','SceneSafetyTests','SceneRecoveryTests','SceneSwitchTests','PackageCoverTests','MpkgVersionTests','SceneThumbnailTests','QuarkPackageTests','ScrollbarTests','DesktopPlacementTests','UiAppearanceTests','CatalogTests','RendererLifetimeChecks','NavigationChecks','PreviewChecks','UnlikeChecks','WorkshopDownloadTests','FavoriteSharingTests','SourceLibraryTests','RandomWallpaperTests','LockScreenTests')][string]$Name)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
$fw='C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$sources=@('DynamicWallpaper.cs','Catalog.cs','HeartButton.cs','QuarkDirectory.cs','Theme.cs','ArtworkPreview.cs','IdleUpdater.cs','Workshop.cs','WorkshopDownloads.cs','Favorites.cs','FavoriteSharing.cs','WallpaperDownloads.cs','MpkgImporter.cs','QuarkBrowser.cs','SceneSurface.cs','RendererLifetime.cs','WallpaperScreenSaver.cs','LockScreenWallpaper.cs','RandomWallpapers.cs',"$Name.cs")
& "$fw\csc.exe" /nologo /target:exe /platform:x64 "/main:$Name" "/out:$Name.exe" /reference:System.dll /reference:System.Core.dll /reference:System.Management.dll /reference:System.Net.Http.dll /reference:System.Web.Extensions.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:Microsoft.Web.WebView2.Core.dll /reference:Microsoft.Web.WebView2.WinForms.dll "/reference:$fw\WPF\PresentationCore.dll" "/reference:$fw\WPF\PresentationFramework.dll" "/reference:$fw\WPF\WindowsBase.dll" $sources
if($LASTEXITCODE -ne 0){throw 'Test compile failed'}

} finally { Pop-Location }
