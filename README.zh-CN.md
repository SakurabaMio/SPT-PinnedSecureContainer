# Pinned Secure Container

[English](README.md) | 简体中文

在《逃离图什卡》的仓库、藏身处与战局内背包 **GEAR（装备）** 页面中，让安全箱（`SecuredContainer`）固定在容器视口底部。当列表滚动到能完整显示安全箱时，安全箱回到原位跟随滚动。

| SPT | EFT 构建号 | 项目目录 | 安装包 |
| --- | --- | --- | --- |
| 5.0.0 | 48982 | [SPT5.0.0](SPT5.0.0) | `PinnedSecureContainer-2.0.0-SPT5.0.0.zip` |
| 4.1.6 | 40743 | [SPT4.1.6](SPT4.1.6) | `PinnedSecureContainer-1.1.1-SPT4.1.6.zip` |

## 主要特性

- **原位无缝衔接**：平时在安全箱原位保留同等高度占位，吸底期间不改变滚动条总高度；当向下滚动至安全箱原位底部刚好完全进入视口时，无缝切换回原位显示。
- **全宽覆盖 + 快捷图钉开关**：底板铺满整个容器视口宽度（完整覆盖安全箱左右两侧空隙），并在安全箱右上角提供**图钉快捷按钮**，一键切换吸底开关（与 F12 配置实时同步）。
- **背景样式** 可选毛玻璃（`Frosted`）或纯色（`Solid`），支持调整顶部延伸高度或关闭背景。
- **精准作用域**：仅在仓库 / 藏身处 / 战局内背包的 `GEAR` 页面（`InventoryScreen`）生效，不影响装备预设界面及其他页面；切换至 `HEALTH` / `OVERALL` / `TASKS` 等标签页时自动隐藏恢复。
- **F12 三语配置**：支持 `English` / `中文` / `Русский` 实时切换（默认英文），提供启用开关、吸底背景开关与样式、不透明度、顶部延伸与底部偏移，以及图钉按钮缩放与 X/Y 位置偏移调节。

## SPT 5.0.0 · v2.0.0 背景设置

在 F12 的「外观」中分别设置毛玻璃和纯色的 RGBA 或 HEX 颜色。纯色的 A 值直接控制不透明度。毛玻璃的 A 值与底色不透明度相乘，建议将 A 设为 100%，用滑条调整底色。升级时会沿用已有的底色不透明度。

- 默认的 `Realtime` 会模糊安全箱背后滚动的物品。模糊强度默认 50%，顶部羽化默认 24 px。降低底色不透明度可以透出更多物品轮廓。
- `Lightweight` 沿用渐变遮罩，适合优先考虑帧率的玩家。实时着色器加载失败时会自动使用这一模式。
- 实时模糊每帧复制一次画面，只在底板区域采样。安全箱回到原位、关闭背景、选择纯色或轻量模式、强度为零或底色完全不透明时会跳过画面复制。

## 安装方法

1. 关闭游戏。
2. 将对应 SPT 版本的 ZIP 解压到游戏根目录，插件路径为 `BepInEx\plugins\PinnedSecureContainer.dll`。要沿用旧设置，可将旧客户端的 `BepInEx\config\com.mio.spt.pinnedsecurecontainer.cfg` 复制到新客户端的相同位置。
3. 启动游戏后按 `F12` 即可在 **Pinned Secure Container** 分类中调整各项参数，或直接点击安全箱右上角图钉按钮快捷开关。

## 构建方法

进入对应版本的项目目录，用 PowerShell 7 运行下方脚本。SPT 5.0.0 需要 .NET 10 SDK 和首次启动客户端生成的 interop 程序集。SPT 4.1.6 使用 Windows 自带的 .NET Framework 编译器和游戏的 Managed 程序集。

```powershell
.\build.ps1
.\package.ps1
```

两个脚本都支持用 `-GamePath` 指定游戏根目录。各版本的 DLL 输出到各自的 `artifacts\bin`，打包脚本会重新编译并将 ZIP 输出到 `artifacts\dist`。

SPT 5.0.0 的 DLL 内嵌了预编译的着色器资源包。修改 `shader/Backdrop.shader` 后，先使用 Unity 6000.5.7f1 运行 `.\shader\build.ps1`，再打包插件。

## 开源协议

[MIT](LICENSE)
