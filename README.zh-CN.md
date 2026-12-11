# Pinned Secure Container 1.1.1 (SPT 4.1.6)

[English](README.md) | 简体中文

在《逃离图什卡》SPT 4.1.6（EFT build 40743）的仓库、藏身处与战局内背包 **GEAR（装备）** 页面中，让安全箱（`SecuredContainer`）始终吸底固定在容器视口底部；当向下滚动列表直到安全箱原位底部完全进入视口时，无缝回到原位跟随滚动。

## 主要特性

- **原位无缝衔接**：平时在安全箱原位保留同等高度占位，吸底期间不改变滚动条总高度；当向下滚动至安全箱原位底部刚好完全进入视口时，无缝切换回原位显示。
- **全宽覆盖 + 快捷图钉开关**：底板铺满整个容器视口宽度（完整覆盖安全箱左右两侧空隙），并在安全箱右上角提供**图钉快捷按钮**，一键切换吸底开关（与 F12 配置实时同步）。
- **模糊毛玻璃背景样式**：默认采用 `Frosted` 模糊磨砂样式，通过顶部渐变羽化与 `RectMask2D` 柔化遮罩平滑淡出背后滚动的背心与背包格子，透出游戏原版背景模糊；也支持切换回 `Solid` 纯色不透明背景、完全关闭背景，或调整顶部延伸高度。
- **精准作用域**：仅在仓库 / 藏身处 / 战局内背包的 `GEAR` 页面（`InventoryScreen`）生效，不影响装备预设界面及其他页面；切换至 `HEALTH` / `OVERALL` / `TASKS` 等标签页时自动隐藏恢复。
- **F12 三语配置**：支持 `English` / `中文` / `Русский` 实时切换（默认英文），提供启用开关、吸底背景开关与样式、不透明度、顶部延伸与底部偏移，以及图钉按钮缩放与 X/Y 位置偏移调节。

## 安装方法

1. 关闭游戏。
2. 将 `PinnedSecureContainer.dll` 复制到游戏目录 `BepInEx\plugins\PinnedSecureContainer.dll`（或直接解压 `PinnedSecureContainer-1.1.1.zip` 到游戏根目录）。
3. 启动游戏后按 `F12` 即可在 **Pinned Secure Container** 分类中调整各项参数，或直接点击安全箱右上角图钉按钮快捷开关。

## 构建方法

在 PowerShell 中运行：

```powershell
.\build.ps1
```

编译产物位于 `artifacts\bin\PinnedSecureContainer.dll`，运行 `.\package.ps1` 会生成 `artifacts\dist\PinnedSecureContainer-1.1.1.zip`。

## 开源协议

[MIT](LICENSE)
