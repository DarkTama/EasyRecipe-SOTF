# EasyRecipe Mod Design (Sons of the Forest)

## 1. Goal & Scope
- **Goal:** Speed up inventory crafting in *Sons of the Forest* so players can click directly on recipes in the recipe list to craft them (including bulk / multi-stack crafting such as arrows) instead of adding ingredients to the crafting mat one by one.
- **Distribution targets:** Compatible with both **sotf-mods.com** (RedModManager) and **Nexus Mods**.
- **Scope (v1):**
  - Inventory crafting (`CraftingSystem`, `CraftingCog`, `HudGui._availableRecipesView`).
  - Full compatibility with `ScrollableRecipes`.
  - In-game configuration via RedLoader **SUI** (`SettingsRegistry`).
- **Out of scope (v1):**
  - Cooking pot recipes (`CookingRecipeView` / `CookingCog`).
  - Automatic copying of build outputs (`.dll` / `manifest.json`) into the game directory.
- **Anti-goals:**
  - Item duplication, wasted ingredients when inventory is full, or lost/broken item modules (batteries, upgrades, weapon mods).
  - Click-through onto 3D inventory items behind the recipe panel.
  - Breaking mouse-wheel scrolling or layout in `ScrollableRecipes`.

## 2. Technical Approach
**Native `CraftingSystem` + Fast-Complete** — chosen over direct `PlayerInventory` manipulation because it safely handles all recipe types (`CraftNewItem`, `ApplyWeaponMod`, `DismantleWeaponMods`, `ArrowUpgrade`), reusable ingredients, item modules, and multiplayer synchronization.

## 3. User Flow & Behavior

### A. Accessing the Recipe List (Hover Gear & Stay-Open)
1. **Always-accessible crafting cog:** While in the inventory, the crafting cog (`CraftingCog`) remains visible and hoverable even when the crafting mat is empty.
2. **Recipe list population:**
   - **Empty mat:** Displays recipes from `CraftingSystem._recipeDatabase`, sorted with craftable recipes first (optionally filtered to craftable-only via SUI).
   - **Non-empty mat:** Uses vanilla filtering based on ingredients currently on the mat.
3. **Stay-open transition:** Leaving the cog (`CraftingCog.OnMouseExit`) starts a short grace period (`0.25s`) so the cursor can move onto `_availableRecipesView`. While the cursor remains over the cog or the recipe panel, the list stays open; leaving both or closing the inventory closes it.
4. **Click-through blocking:** While the cursor is over the open recipe panel, 3D inventory/mat/cog clicks beneath the panel are blocked.

### B. Click Controls & Bulk Crafting
- **Left-Click (`LMB`):** Craft / fill **1x**.
- **Ctrl + Left-Click** or **Right-Click (`RMB`):** Craft / fill **N** times (default `5`, configurable).
- **Shift + Left-Click:** Craft / fill **Max** (up to ingredient stock, inventory capacity, or mat slot limits in `AutoFillMat` mode).

### C. Execution Modes
Before executing, any existing ingredients on the mat are returned via `StashAllIngredients()`.
1. **Instant Craft (Default):**
   - Computes safe craft limit from ingredient stock (`IsReusable` ingredients require >= `Count` and are not consumed) and output capacity (`GetMaxAmountOf - AmountOf`). Single-operation recipes (`ApplyWeaponMod`, `DismantleWeaponMods`) cap at 1.
   - Loops per craft: moves required ingredients (`PlayerInventory.RemoveItem` then `CraftingSystem.AddIngredient`) -> `TryCombineIngredients()` -> `ForceCompleteCurrentCraft()` if in progress -> `StashAllCraftingResultItems()`.
   - Suppresses intermediate craft audio (`_suppressCraftCompleteAudio`) and plays once on the final craft. Returns reusable/leftover items via `StashAllIngredients()` and refreshes the recipe list live.
2. **Auto-Fill Mat (Optional via SUI):**
   - Places ingredients onto the mat via `PlayerInventory.RemoveItem` + `CraftingSystem.AddIngredient` up to target count, stock, capacity, and `CanHoldMoreOfIngredient`, placing reusable ingredients once. Refreshes `CraftingCog` so the player can click to craft manually.

## 4. In-Game Settings (SUI)
- `Enabled` (`bool`, default `true`)
- `CraftMode` (`Instant` / `AutoFillMat`, default `Instant`)
- `BulkCraftCount` (`int`, default `5`, range `1–50`)
- `AllowRightClickBulk` (`bool`, default `true`)
- `OnlyShowCraftableWhenEmpty` (`bool`, default `false`)
- `ShowShortcutHint` (`bool`, default `true`)

## 5. Project Structure & Packaging
- Stored in workspace `EasyRecipe SOTF` using flexible `GameDir` MSBuild resolution (no auto-copy to game `Mods/`).
- `scripts/package.ps1` builds Release, runs unit tests, and outputs `dist/EasyRecipe-v<version>.zip` containing `Mods/EasyRecipe.dll` and `Mods/EasyRecipe/manifest.json`.
