# EasyRecipe Implementation Plan

> **For agentic workers:** Executed task-by-task using TDD for `src/Core/` and Release build + packaging verification for the RedLoader mod.

**Goal:** Build EasyRecipe (`net6.0` RedLoader mod) for *Sons of the Forest* with Instant Craft (default), Auto-Fill Mat mode, bulk crafting (`LMB` 1x / `Ctrl+LMB` or `RMB` Nx / `Shift+LMB` Max), empty-mat cog access, stay-open hover panel, `ScrollableRecipes` compatibility, SUI settings, unit tests, and release zip packaging.

**Spec:** `docs/superpowers/specs/2026-11-29-easyrecipe-design.md`

## Tasks
1. Repository setup, spec & plan docs, and flexible build scaffolding (`Directory.Build.props`, `EasyRecipe.csproj`, `manifest.json`, `LICENSE`, `README.md`, `src/EasyRecipeMod.cs`).
2. Pure Core logic + xUnit tests (`src/Core/*`, `tests/EasyRecipe.Tests/*`).
3. SUI configuration & mod entry point (`src/Config/EasyRecipeConfig.cs`, `src/EasyRecipeMod.cs`).
4. Native crafting execution engine (`src/Crafting/RecipeCraftExecutor.cs`).
5. UI registry, hover/click controller, and Harmony patches (`src/UI/*`, `src/Patches/*`).
6. Release packaging script (`scripts/package.ps1`), README polish, and final verification.
