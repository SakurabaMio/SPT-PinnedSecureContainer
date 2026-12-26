# Pinned Secure Container

English | [简体中文](README.zh-CN.md)

A client-side mod for *Escape from Tushonka* that keeps your Secure Container (`SecuredContainer`) pinned to the bottom of the **GEAR** containers viewport while scrolling. It returns to its original position as soon as the entire slot fits in view.

| SPT | EFT build | Project | Installation archive |
| --- | --- | --- | --- |
| 5.0.0 | 48982 | [SPT5.0.0](SPT5.0.0) | `PinnedSecureContainer-2.0.0-SPT5.0.0.zip` |
| 4.1.6 | 40743 | [SPT4.1.6](SPT4.1.6) | `PinnedSecureContainer-1.1.1-SPT4.1.6.zip` |

## Features

- **Seamless Snap-Back (Option A)**: Keeps an equal-height placeholder in the original layout slot while docked so the scrollbar length and scroll position never jump. Once the original slot's bottom edge enters above the viewport's bottom edge, the Secure Container smoothly returns to its original position.
- **Full-Width Dock Backdrop & Quick Pin Toggle**: The docked backdrop spans the full width of the containers viewport (covering left and right margins cleanly) and includes a **pushpin toggle button** in the top-right corner of the Secure Container row, synced live with the F12 setting.
- **Backdrop styles** include `Frosted` and `Solid`. Adjust the top extension or switch the backdrop off in F12.
- **Scoped to Inventory GEAR Tab**: Active only on the **GEAR** tab of `InventoryScreen` (Main Menu / Stash / Hideout / In-Raid Inventory), leaving Equipment Presets, Scav Transfer, and other tabs (`HEALTH`, `OVERALL`, `TASKS`, etc.) untouched.
- **Trilingual F12 Configuration**: Live `English` / `中文` / `Русский` language switcher inside the F12 Configuration Manager (English by default), with controls for Enable, Backdrop toggle & style (`Frosted` / `Solid`), Opacity, Top Extension, Bottom Offset, and Pin Button scale & X/Y position.

## SPT 5.0.0 · v2.0.0 backdrop settings

Under Appearance in F12, set separate RGBA or HEX colors for each style. Alpha controls solid fill opacity directly. Glass tint alpha multiplies the opacity slider. Leave alpha at 100% to use the slider alone. Upgrades retain your previous opacity setting.

- The default `Realtime` mode blurs inventory items behind the pouch. Blur strength defaults to 50% and top feathering to 24 px. Lower tint opacity to reveal more detail.
- `Lightweight` uses a soft mask to reduce GPU load. The plugin also selects this mode if the blur shader fails to load.
- Realtime blur copies the screen once per frame and samples only the backdrop region. The copy is skipped when undocked, hidden, in Solid or Lightweight mode, at zero strength, or when the tint is fully opaque.

## Installation

1. Close the game.
2. Extract the ZIP for your SPT version into the game root. The plugin goes in `BepInEx\plugins\PinnedSecureContainer.dll`. To carry over your settings, copy `BepInEx\config\com.mio.spt.pinnedsecurecontainer.cfg` to the same location in the new client.
3. Launch the game and press `F12` to configure **Pinned Secure Container**, or click the pushpin icon in the top-right corner of the Secure Container row on the GEAR page.

## Building

Open PowerShell 7 in the matching project directory. SPT 5.0.0 requires the .NET 10 SDK and the interop assemblies generated on first launch. SPT 4.1.6 uses the Windows .NET Framework compiler and the game's Managed assemblies.

```powershell
.\build.ps1
.\package.ps1
```

Both scripts accept `-GamePath`. Each project writes its DLL to `artifacts\bin`. The packaging script builds the plugin and writes the ZIP to `artifacts\dist`.

The SPT 5.0.0 DLL embeds the prebuilt shader bundle. After editing `shader/Backdrop.shader`, run `.\shader\build.ps1` with Unity 6000.5.7f1 before packaging the plugin.

## License

[MIT](LICENSE)
