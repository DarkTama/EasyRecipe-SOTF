# EasyRecipe (Sons of the Forest)

A RedLoader mod for *Sons of the Forest* that lets you click directly on inventory crafting recipes to **instantly craft** them (or **auto-fill** the crafting mat), including **bulk / multi-stack crafting** and **empty-mat recipe browsing**.

## Features

- **Hover Gear on Empty Mat:** The crafting cog stays accessible in your inventory even when the crafting mat is empty, showing recipes with craftable ones sorted at the top.
- **Stay-Open Recipe Panel:** Moving the cursor from the crafting cog into the recipe list keeps the panel open so you can scroll and click recipes without it closing.
- **Click-to-Craft & Bulk Crafting:**
  - **Left-Click (`LMB`):** Craft / fill **1x**
  - **Ctrl + Left-Click** or **Right-Click (`RMB`):** Craft / fill **N** times (default `5`, configurable)
  - **Shift + Left-Click:** Craft / fill **Max** (up to ingredient stock and inventory capacity)
- **Two Modes (Configurable via SUI):**
  - `Instant` (default): Executes the craft immediately through the native `CraftingSystem`. With **Play Craft Animation** enabled (default), bulk crafts complete earlier iterations silently and play the normal first-person craft animation once at the end; disable it for zero-animation instant crafting.
  - `AutoFillMat`: Places ingredients onto the crafting mat so you can click the cog manually.
- **ScrollableRecipes Compatible:** Designed to work seamlessly alongside `ScrollableRecipes` without breaking mouse-wheel scrolling or clipping scrolled-out rows.

## Installation

1. Install **RedLoader** for *Sons of the Forest*.
2. Extract the release zip into your *Sons of the Forest* game directory so the files are located at:
   - `Mods/EasyRecipe.dll`
   - `Mods/EasyRecipe/manifest.json`
   *(Or install directly via RedModManager / `sotf-mods.com`.)*

## In-Game Settings (SUI)

Open the Mods settings menu in-game to configure:
- **Enable EasyRecipe** (`true`)
- **Craft Mode** (`Instant` / `AutoFillMat`)
- **Play Craft Animation** (`true`)
- **Bulk Craft Count** (`1–50`, default `5`)
- **Right-Click Bulk Craft** (`true`)
- **Only Show Craftable (Empty Mat)** (`false`)
- **Show Shortcut Hint** (`true`)

## Building from Source

Requires .NET SDK 6.0+ (tested on .NET 9 SDK) and a local *Sons of the Forest* installation with RedLoader initialized (`_Redloader/` present).

```powershell
dotnet build EasyRecipe.csproj -c Release -p:GameDir="C:\Path\To\Sons Of The Forest"
```

You can also create a `Directory.Build.props.user` file (gitignored) or set the `SOTF_GAME_DIR` environment variable instead of passing `-p:GameDir=...` every time. Builds do **not** copy anything into your game folder automatically.

To run unit tests and produce a release zip in `dist/`:

```powershell
powershell -ExecutionPolicy Bypass -File scripts/package.ps1
```
