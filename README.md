<p align="center"><img src="Shijing-icon.png" width="96" alt="拾景图标"></p>
<h1 align="center">拾景 · Scenora</h1>
<p align="center">面向 Wallpaper Engine 壁纸生态，以低系统资源占用为目标的 Windows 轻量壁纸工具。</p>

**Scenora（拾景）** 的名字融合 Scene（景象）与 Aurora（极光），寓意拾取风景，让桌面流动生光。

项目借鉴 Wallpaper Engine 的动态桌面体验，支持图片、原画视频与部分 MPKG 场景，以按需启动、闲置释放和减少重复加载来控制系统资源占用。它使用非官方兼容渲染器，并非基于 Wallpaper Engine 官方源码或官方引擎构建，也不是其官方精简版本。目前尚未进行与 Wallpaper Engine 的同条件性能对比，实际资源占用取决于壁纸内容、分辨率和硬件。

拾景使用 C# / WinForms 构建，视频和图片由 mpv 显示，MPKG 场景由 WebView2 中的开源 WebGL 渲染器处理。播放本地图片、视频无需 Steam；Wallpaper Engine 创意工坊内容仍需按其官方规则获取。

> 当前是持续迭代的 Windows 原型，支持**主显示器**，图库固定为 **`E:\ShijingWallpapers`**。运行前需要可写的 E 盘。第三方网盘接口和场景效果的兼容性不作保证。

## 功能

- **统一图库**：图片、视频和 MPKG 共用列表、轮播、喜欢与删除操作；手动刷新及自动扫描本地文件。
- **保持原文件画质**：视频不转码，不生成低画质副本；居中铺满屏幕，比例不同时裁剪边缘。
- **轮播与收藏**：默认每 6 小时切换，可设置随机顺序、只看喜欢；喜欢列表含缩略图，支持取消喜欢；已清理的文件可按记录的来源目录和文件编号重新下载。
- **夸克目录浏览**：直接读取文件列表，支持文件夹导航、搜索、图片/封面预览和下载队列。关闭目录面板不取消下载。
- **MPKG 自动识别**：下载视频包后提取内嵌视频，场景包保留原包交给兼容渲染器；不需单独导入按钮。
- **创意工坊探索**：搜索或粘贴作品链接，查看封面，排队下载视频原文件并自动入库；支持 Steam 手机扫码，关闭探索窗口后继续下载。
- **桌面与托盘**：保留桌面图标；最小化进入任务栏，关闭窗口收起到托盘，托盘菜单才真正退出。
- **资源管理**：视频播放器按需启动；切到场景后保留 30 秒供快速切回，再释放闲置视频进程。退出时清理子播放器。
- **可复制信息**：下载状态、目录及选中文件路径可选中复制；失焦清除选区。

## 支持的格式

| 类型 | 格式 | 说明 |
| --- | --- | --- |
| 动态视频 | MP4、M4V、WMV、WebM、MKV | 静音循环，保留原文件分辨率和帧率 |
| 静态图片 | JPG、JPEG、PNG、BMP、WebP、GIF、TIF、TIFF | GIF 等按首帧静态显示 |
| MPKG 视频包 | PKGM0012～0019 文件表布局 | 提取配置指定的视频或 `wallpaper.mp4`，不重新编码 |
| MPKG 场景包 | 部分 Wallpaper Engine 场景 | 非官方兼容引擎，默认静音、30 FPS；复杂特效可能不完整 |

场景首次加载需要解析素材、编译着色器和上传纹理，可能比切换视频慢。新画面准备好后才替换旧壁纸。没有可渲染内容的包会报错，不用静态预览图冒充动态场景。

## 下载安装

在 [GitHub Releases](https://github.com/lemiiiii/scenora/releases/latest) 下载 `Scenora-0.1.0-windows-x64-setup.exe`（首次发布为预览版时，请到 [全部 Releases](https://github.com/lemiiiii/scenora/releases) 查找）。

安装包为**联网安装包**：包含拾景程序和场景渲染器；安装时从原项目官方发行渠道下载 mpv、DepotDownloader，并校验 SHA-256。缺少 WebView2 时会获取微软官方签名的安装程序。需要 Windows 10 1809 / Windows 11 x64、.NET Framework 4.8、可写的 E 盘和支持 x86-64-v3 / AVX2 的 CPU。

安装前从托盘退出旧版本。默认安装到当前用户的 `%LOCALAPPDATA%\Programs\Scenora`，可选择创建桌面快捷方式及开机自启。卸载入口在 Windows“已安装的应用”中；卸载保留 `E:\ShijingWallpapers` 里的个人壁纸、喜欢记录与登录配置。

也可下载 `portable.zip`，完整解压后双击 `Prepare.cmd` 联网准备依赖，再运行 `Shijing.exe`。不要直接在压缩包里运行。安装或依赖下载失败时，查看程序目录的 `runtime-install.log`，检查网络后重试。

发布包尚未代码签名，可使用 Release 附带的 `SHA256SUMS.txt` 核对文件。它是预览版，仍受下面的格式、网盘权限和单显示器限制约束。

## 从源码运行

### 环境

- Windows 10 / 11，64 位；桌面嵌入主要在 Windows 11 上验证。
- .NET Framework 4.8（使用系统自带的 Framework C# 编译器）。
- [Microsoft Edge WebView2 Evergreen Runtime](https://developer.microsoft.com/microsoft-edge/webview2/)。
- [7-Zip](https://www.7-zip.org/)，用于解压 mpv 依赖。
- 可写的 E 盘。

依赖安装脚本固定了 WebView2 SDK 和 mpv 版本，并校验下载包 SHA-256。当前 mpv 包为 **x86-64-v3**，需要兼容该指令集的 CPU；旧 CPU 可自行提供兼容的 Windows x64 mpv 至 `runtime/mpv.exe`。

```powershell
git clone https://github.com/lemiiiii/scenora.git
cd scenora
.\Setup-Dependencies.ps1
.\Setup-Workshop.ps1  # 安装创意工坊下载组件
.\Build.ps1
.\Shijing.exe
```

如 PowerShell 的执行策略阻止脚本，请按自己的系统策略允许运行已审阅的本地脚本。不要关闭系统安全防护。

编译完成后也可双击 `Start.cmd`。源码仓库不包含 `Shijing.exe`、播放器二进制、个人壁纸、浏览器登录配置或运行数据；预编译安装包位于 Releases。

## 使用

1. 把本地图片或视频放入 `E:\ShijingWallpapers\videos`，点击“刷新列表”。软件也会定期扫描，跳过正在写入的文件。
2. 双击列表中的壁纸应用到主屏幕；点击“下一张”手动切换。
3. 在右上角齿轮中设置轮播间隔、随机顺序、只看喜欢及闲置更新。
4. 点击爱心收藏；“喜欢列表”中可再次使用、取消喜欢，或点击“重新下载”恢复已清理文件。夸克按原目录和文件编号进入下载队列，工坊按作品编号下载；不再打开来源网页。缺失来源或分享失效时会提示原因，下载完成后刷新为“使用壁纸”，相同原文件保留喜欢状态。
5. 点击“每日更新目录”浏览配置的夸克分享源，选中文件后点击“下载壁纸”。可同时继续浏览或操作主面板。

安装包可注册当前用户的开机自启项 `ShijingWallpaper`。可在安装时取消勾选，或在 Windows 启动应用中禁用；移动安装目录后应重新安装以更新路径。

### 夸克登录与下载

目录顶部的“登录夸克”打开官方登录页面，扫码或手机号登录后关闭即可。登录仅保存在拾景的独立 WebView2 配置中，不导出 Cookie，也不自动读取其他浏览器或客户端的登录信息。

有些图片/视频可以通过公开分享直接下载；部分 MPKG 需要登录。**登录成功不代表所有文件都能通过网页接口下载**：文件大小、分享权限及账号状态仍由夸克控制。大小限制不会通过重复登录解除，应按官方客户端提供的方式处理。软件不会自动把失败归结为未登录，也不会在下载失败时强制弹出登录页。

目前分享标识、每日更新目录等是预设来源，主要位于 `QuarkDirectory.cs`、`QuarkBrowser.cs` 等模块，尚无通用来源配置面板。预设来源可能失效，程序不保证长期提供任何壁纸内容。

### 每日更新与删除规则

**闲置更新默认开启，可在设置中关闭。** 软件运行且键鼠闲置 10 分钟后检查每日更新，选择最近的 5 个未下载过的视频；按来源和内容哈希去重。恢复使用电脑会暂停这一路下载，闲置后继续。

新批次全部下载并验证成功后，加入 5 个新视频，随后**永久删除 5 个旧动态视频**：优先未喜欢的，再按加入时间排序；未喜欢的不足 5 个时会轮到已喜欢的视频。静态图片和 MPKG 场景包不在每日旧视频清理范围。旧视频不足 5 个则只删除已有数量；不足 5 个合格的新视频则本次不替换。

这不是库存上限，图库数量不限。喜欢记录和已有缩略图保留，但收藏并不保证原文件永不被每日更新清理。

“删除壁纸”也会**直接删除文件，不经过回收站**。删除正在显示的壁纸前，会先切换并等待新画面就绪；切换失败时保留原文件。只有最后一张被删除时才恢复系统背景。

### 创意工坊

“探索”支持搜索视频作品，也可在搜索框粘贴作品链接或编号。选中作品后点击“下载壁纸”，任务进入独立队列；可继续浏览、操作主面板或关闭探索窗口。完成后原视频自动加入图库，不转码。

提供公开原文件地址的作品使用 HTTPS 下载；其余通过独立的 [SteamRE/DepotDownloader](https://github.com/SteamRE/DepotDownloader) 3.4.0 从 Steam 获取文件。运行 `Setup-Workshop.ps1` 安装固定版本的 Windows x64 自包含组件，并校验 SHA-256；它无需安装 Steam 客户端，仅下载期间启动。

默认勾选“Steam 扫码下载”：打开“下载进度”，使用 **Steam 手机应用**扫描其中单独显示的黑白二维码图片。二维码更新时会替换旧图，兼容下载器的 UTF-8 与 Windows 本地编码输出。当前每项需要登录的任务独立扫码，不保存密码或持久登录令牌；关闭进度窗口不会取消下载，重新点击“下载进度”可继续查看。取消勾选则尝试匿名下载，**不代表所有作品支持匿名获取**。账号需具有相应内容的访问权限；扫码成功也不保证下载成功。没有内置共享账号或第三方下载站。

“下载进度”显示下载器原始信息，可取消全部工坊任务。真正退出拾景会停止下载、清理当前任务临时文件，不支持退出后续传。临时数据位于 `E:\ShijingWallpapers\steam-downloads`，成功后只将视频原文件导入图库，删除任务剩余文件。

首版仅处理视频作品，保留“在 Steam 中获取”和“导入已下载”作为备用途径。不将场景 `.pkg`、网页或交互作品转换成 MP4；拾景已有 MPKG 兼容渲染能力与此下载入口的支持范围不同。

### 喜欢列表分享码

在“喜欢列表”点击“分享列表”，复制完整的 `SCENORA1.` 分享码发给对方；对方打开“导入分享码”，粘贴后点击“预览列表”，确认名称后选择“添加并下载”。记录会加入喜欢，缺失的壁纸进入后台下载队列，本地已有的文件不会重复下载，重复导入也不会重复添加。

分享码直接包含压缩后的列表信息，不依赖额外的分享服务器，也不是几位数字的短码。包含静态图片、动态视频和 MPKG 的名称、内容标识及支持的公开来源；不会包含登录令牌、浏览器配置或本地文件路径。只有本地文件而没有下载来源的记录会跳过，并显示跳过数量。每个分享码最多包含 200 项，这不影响图库容量。

分享的是下载来源，不是壁纸文件本身。当前支持拾景预设夸克分享中的文件及 Steam 工坊视频；接收者仍需要来源可用及相应下载权限，Steam 可能要求本人扫码。失败的项目会保留在喜欢列表，可点击“重新下载”重试。分享码仅提供信息传递，不代表对素材的授权。

## 数据位置

| 位置 | 用途 |
| --- | --- |
| `E:\ShijingWallpapers\videos` | 壁纸原文件及 MPKG |
| `E:\ShijingWallpapers\catalog.json` | 图库、喜欢、来源与去重记录 |
| `E:\ShijingWallpapers\thumbnails` | 喜欢列表缩略图，不能替代原文件 |
| `E:\ShijingWallpapers\quark-profile` | 夸克独立登录配置，不应分享 |
| `E:\ShijingWallpapers\scene-profile` | 场景渲染器独立配置 |
| 程序目录下 `data/` | 本机设置、日志及构建临时文件，已被 Git 忽略 |

从托盘真正退出时停止未完成的手动下载；目前不支持退出后的断点续传。不要把上述个人数据加入仓库。

## 开发与验证

| 文件 | 职责 |
| --- | --- |
| `DynamicWallpaper.cs` | 主窗口、轮播与桌面播放器 |
| `Catalog.cs` / `IdleUpdater.cs` | 图库、去重与每日批次替换 |
| `QuarkDirectory.cs` / `QuarkBrowser.cs` | 分享目录、预览地址与网页登录下载 |
| `WallpaperDownloads.cs` / `WorkshopDownloads.cs` | 夸克及工坊独立后台下载队列、Steam 扫码进度 |
| `MpkgImporter.cs` / `SceneSurface.cs` | 包识别及场景渲染窗口 |
| `Favorites.cs` / `Theme.cs` | 收藏缩略图、界面和可选择文本 |
| `RendererLifetime.cs` | Windows Job Object 子进程清理 |
| `runtime/scene/` | 原样保留的第三方 WebGL 渲染器源码与许可证 |

```powershell
# 不联网的图库规则验证：使用独立临时目录，不修改个人图库
.\BuildCheck.ps1 CatalogTests
.\CatalogTests.exe

# 需要 mpv；验证宿主异常退出后不残留播放器
.\BuildCheck.ps1 RendererLifetimeChecks
.\RendererLifetimeChecks.exe

# 独立模拟下载器验证队列、原文件导入、失败和取消清理
.\BuildCheck.ps1 WorkshopDownloadTests
.\WorkshopDownloadTests.exe

# 分享码校验、去重及本地文件保护
.\BuildCheck.ps1 FavoriteSharingTests
.\FavoriteSharingTests.exe
```

`NavigationChecks`、`PreviewChecks` 需要网络和可用的预设分享。桌面合成、图标层级和显示器适配还需要在真实 Windows 桌面上人工验证，不能仅凭编译成功判定。

## 当前限制

- 仅主屏幕，尚未提供多显示器管理及存储位置设置。
- WebGL 场景渲染器不是 Wallpaper Engine 官方引擎；不能保证复杂粒子、脚本、音频响应或交互效果完整一致。
- 无完整壁纸编辑器、通用场景转换器或自动更新功能；新版本需手动下载安装。
- 内存占用与分辨率、纹理和视频编码有关。优化减少闲置进程及重复工作，不通过强制清空工作集、降低原画或降视频帧率伪装低占用。

## 第三方组件与壁纸内容

详见 [THIRD_PARTY.md](THIRD_PARTY.md)。场景渲染器及其许可证、第三方声明随源码保留；mpv 和 WebView2 SDK 从各自发行渠道获取。项目自有代码暂未单独指定开源许可证，第三方代码仍遵循原许可证。

本仓库不分发个人下载的壁纸，也不提供 Wallpaper Engine 官方引擎。请使用自己拥有或获得授权的素材，遵守素材作者与来源平台的使用条件。

## 构建发行包

准备 SDK 依赖并安装 Inno Setup 7 后，在 Windows PowerShell 中执行：

```powershell
.\packaging\Build-Release.ps1 -Version 0.1.0 -Compiler 'C:\path\to\Inno Setup 7\ISCC.exe'
```

脚本在独立临时目录编译，只复制明确列出的程序、SDK、渲染器源码和许可证，生成 `release/` 下的安装包、便携包和 SHA-256 校验清单。播放器及 Steam 下载器由终端用户在安装时从上游下载，未重新打包分发。
