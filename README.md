# Pinned Secure Container 1.1.0 (SPT 4.1.6)

English | [简体中文](README.zh-CN.md)

A client-side BepInEx mod for *Escape from Tushonka* SPT 4.1.6 (EFT build 40743) that keeps your Secure Container (`SecuredContainer`) pinned to the bottom of the **GEAR** containers viewport while scrolling, and seamlessly returns it to its original layout position once you scroll down far enough to see the slot in full.

## Features

- **Seamless Snap-Back (Option A)**: Keeps an equal-height placeholder in the original layout slot while docked so the scrollbar length and scroll position never jump. Once the original slot's bottom edge enters above the viewport's bottom edge, the Secure Container smoothly returns to its original position.
- **Full-Width Dock Backdrop & Quick Pin Toggle**: The docked backdrop spans the full width of the containers viewport (covering left and right margins cleanly) and includes a **pushpin toggle button** in the top-right corner of the Secure Container row, synced live with the F12 setting.
- **Frosted Glass Style**: Uses a `Frosted` backdrop style by default — combining a soft-feathered top edge with `RectMask2D` soft clipping so scrolled tactical rigs and backpacks fade out smoothly behind the docked panel while letting the game's blurred background show through. Also supports switching to a flat `Solid` opaque backdrop, toggling the backdrop off, or adjusting its top extension in F12.
- **Scoped to Inventory GEAR Tab**: Active only on the **GEAR** tab of `InventoryScreen` (Main Menu / Stash / Hideout / In-Raid Inventory), leaving Equipment Presets, Scav Transfer, and other tabs (`HEALTH`, `OVERALL`, `TASKS`, etc.) untouched.
- **Trilingual F12 Configuration**: Live `English` / `中文` / `Русский` language switcher inside the F12 Configuration Manager (English by default), with controls for Enable, Backdrop toggle & style (`Frosted` / `Solid`), Opacity, Top Extension, Bottom Offset, and Pin Button scale & X/Y position.

## Installation

1. Close the game.
2. Copy `PinnedSecureContainer.dll` to `<GameRoot>\BepInEx\plugins\PinnedSecureContainer.dll` (or extract `PinnedSecureContainer-1.1.0.zip` directly into your game root directory).
3. Launch the game and press `F12` to configure **Pinned Secure Container**, or click the pushpin icon in the top-right corner of the Secure Container row on the GEAR page.

## Building

Run in PowerShell:

```powershell
.\build.ps1
```

The compiled DLL is output to `artifacts\bin\PinnedSecureContainer.dll`, and `.\package.ps1` produces `artifacts\dist\PinnedSecureContainer-1.1.0.zip`.

## License

[MIT](LICENSE)
