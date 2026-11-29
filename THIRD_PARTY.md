# Third-party components

## WEwebLoader / dsh-mpkg-wallpaper renderer

- Upstream: https://github.com/XHR666/dsh-mpkg-wallpaper
- Pinned commit: `67a7d226a1318d9c952aa7bc78e1ab5bf4c78610`
- Directory: `runtime/scene/`
- License: GPL-3.0-or-later; see `runtime/scene/LICENSE`.
- Original provenance and dependencies: `PROVENANCE.md`, `MODIFICATIONS.md`, `THIRD-PARTY.md` in that directory.
- Scenora hosts this browser renderer in an isolated local WebView2 profile. Upstream statements describing the DSH host refer to that upstream project, not Scenora.
- Local packaging adds byte-for-byte root aliases of `core/*.mjs`, `core/*.js`, and `bundle.js` for static URL resolution. Source algorithms are unchanged. Original synthetic samples are included; personal wallpapers are not.

## mpv

- Project: https://mpv.io/
- Windows builds: https://github.com/shinchiro/mpv-winbuild-cmake
- Pinned archive and SHA-256: `runtime/source.json`.
- Not committed as a binary. The dependency installer obtains the original archive; preserve its license and documentation when redistributing a build.
- mpv builds contain components with their own licenses; see the original distribution and https://github.com/mpv-player/mpv/blob/master/Copyright.

## Microsoft WebView2

- NuGet package: `Microsoft.Web.WebView2`, version `1.0.2903.40`.
- Package source: https://www.nuget.org/packages/Microsoft.Web.WebView2/1.0.2903.40
- SDK license: `runtime/webview2-LICENSE.txt`.
- SDK DLLs are restored by `Setup-Dependencies.ps1`, not committed. The separately installed Evergreen Runtime is supplied by Microsoft.

## Scenora (拾景) code

No separate license grant is currently specified for the original Scenora host code. Public repository visibility does not replace an explicit license. All third-party notices and license obligations remain applicable.

## SteamRE DepotDownloader

- Project and source: https://github.com/SteamRE/DepotDownloader
- Release: `DepotDownloader_3.4.0`, Windows x64 self-contained build.
- License: GNU GPL v2; its upstream LICENSE is retained by `Setup-Workshop.ps1` in `runtime/depot/`.
- Invoked as a separate command-line process for Steam Workshop downloads. No source from the third-party downloader GUI projects or shared Steam account credentials is embedded.
- Executable is not committed. The installer pins the official release archive and SHA-256. For redistribution, preserve upstream notices and comply with its license, including corresponding-source requirements.
