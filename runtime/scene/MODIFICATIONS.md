# MODIFICATIONS（对本目录内 GPL-3.0-or-later 代码的修改声明）

  - **修改日期**：2026-11-05（接入版本 v2：壁纸最小化 / 去调试 UI / cover / 根层场景）
本文件是本目录（`renderer/`，即被内置进插件的渲染器副本）的修改声明。

- **上游项目**：wallpaper-engine-web-loader（we-scene-demo）
- **修改性质**：为"被 DSH 插件以内置方式托管并通过 iframe + postMessage 调用"所做的**增量**改动；
  未改变渲染器既有的渲染语义（`applyUserProperties` / 可见性收口 / `propsPanelModel` 的跳过规则等）。
  - **修改日期**：2026-11-05（接入版本 v2：壁纸最小化 / 去调试 UI / cover / 根层场景）
- **修改文件与内容**：
  | 文件 | 修改 |
  |---|---|
  | `demo.html` | 新增只接收父页/自身来源的 postMessage op：`mpw-props-describe` / `mpw-props-reset` / `mpw-layers-list` / `mpw-layers-set` / `mpw-ui-set`；`?noui=1` / `?propscompat=legacy` 回退口；`embed=1` 默认进入 noui；壁纸模式 canvas 强制 cover 全屏；删除顶栏/日志/属性/效果面板等静态调试 UI；无面板时仍保留 `__mpwPropsApplyHost` |
  | `web/diag-flags.json` | 保留上游诊断旗标清单；不再随嵌入副本生成 |
  | `tests/**`、`docs/**`、`server/**`、`reports/**`、`archive/**`、`packages/**`、`tools/**`、`demo/**`、`web/**`（diag-flags.json 除外） | **已从嵌入副本删除**：开发/测试/发布面，不属于壁纸插件运行依赖 |
    | `elysia/demo-elysia.js`、`elysia/we-renderer/**`（puppet/math 除外） | **已从嵌入副本删除**：`?mode=elysia` CPU 测试台，壁纸默认路径不加载 |
  | `core/**` | **未修改**（逐字节与上游一致） |
- **许可**：本目录仍然整体适用 **GPL-3.0-or-later**（全文见 `LICENSE`），第三方组件见 `THIRD-PARTY.md`。
- **源码可得性**：本目录即完整源码；如需上游未修改版本，见上游项目仓库。

---

- **修改日期**：2026-11-07（Z3 注释口径清理）
- **修改文件与内容**：
  | 文件 | 修改 |
  |---|---|
  | 2026-11-07 | 注释清理（仅注释；无功能/语义改动）：`demo.html` 注释里的对话痕迹标记词改写为需求陈述，技术事实（数字/日期/标识符/引用内容）逐字保留；`core/**` 未修改（逐字节与上游一致） |

---

- **修改日期**：2026-11-07（Z6 错误日志取证配合）
- **修改文件与内容**：
  | 文件 | 修改 |
  |---|---|
  | 2026-11-07 | 错误日志取证（无渲染语义改动）：`logf` 增加有界环形缓冲（≤20 行 × ≤200 字符）并暴露 `__mpwBootLogTail`；`capObj()` 追加准静态 `debug` 字段（ctxAcquire/caps/liveStart/liveRes/bootError/resTier/bootLogTail，<2KB 超限截断；逐帧易变的 frameNo 不入 capObj——capPush 按内容去重，frameNo 经 mpw-health 消息带出） |
  | `core/**` | **未修改**（逐字节与上游一致） |

## 2026-12-01 — Scenora scene visibility fixes

- `scenora-clean.js`: artwork names describing a baked-in watermark (有水印 / 无水印) no longer cause the entire artwork image to be removed. Independent text and watermark objects remain filtered.
- `bundle.js`, `we-scene-bundle.js`, `core/we-scene-bundle.js`: time-of-day selection and reassertion retain every layer matching the selected condition. A single property can drive separate sky, building and character branches; selecting one object previously hid the other branches.
- Regression checks: `SceneOverlayTests.cjs`, `SceneTimeTests.mjs`, and real MPKG playback/switching checks. Original packages are not modified.

## 2026-12-01 — Scenora scene safety and original-effects mode

- `scenora-clean.js`: preserve large/unknown-size artwork and artwork-bearing ancestor groups. Remove independent text objects; a text object parenting artwork becomes a transform-only container. Only small, explicitly named image overlays are eligible for name-based removal. Original package bytes are unchanged.
- `scenora-health.js` (new) and `demo.html`: expose a load-time structural check against a compact list of original major image layers and loaded textures; no brightness threshold, screen captures or extra continuous rendering. This is a conservative diagnostic heuristic, not proof of visual fidelity.
- `demo.html`: original-effects mode bypasses Scenora cleaning, extra time-variant selection and UI/background-effect suppression. Host waits for healthy content before reveal, stores bounded local diagnostics and retains the prior scene on failure.
- Tests live in `SceneHealthTests.cjs`, `SceneOverlayTests.cjs`, `SceneTimeTests.mjs`, `SceneThumbnailTests.cs`, `SceneSwitchTests.cs`, `SceneRecoveryTests.cs` and `SceneSafetyTests.cs`; `SceneRegression.ps1` runs the portable cases and optionally local package checks.
## 2026-12-01 — Scenora MPKG preview gaps

- `scenora-clean.js`: explicitly named audio-bar utility solid/composition layers are removable widgets, not protected artwork images. Unnamed solids and artwork-bearing parents remain intact.
- `demo.html`, `bundle.js`, `we-scene-bundle.js`, `core/we-scene-bundle.js`: fullscreen positioning fallback is restricted to root layers with authored origin scripts. Static background fragments retain their authored placement, preventing uncovered clear-color strips. Original-effects mode disables this fallback.
- Added regressions for utility backplates and authored background positions; verified the local MPKG titled `4` through actual rendering and regenerated its thumbnail.
