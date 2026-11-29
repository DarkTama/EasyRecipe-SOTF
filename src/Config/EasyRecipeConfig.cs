using EasyRecipe.Core;
using RedLoader;

namespace EasyRecipe.Config;

/// <summary>
/// RedLoader configuration entries exposed in-game via SUI SettingsRegistry.
/// </summary>
public static class EasyRecipeConfig
{
    public static ConfigCategory Category { get; private set; } = null!;

    public static ConfigEntry<bool> Enabled { get; private set; } = null!;

    public static ConfigEntry<string> CraftMode { get; private set; } = null!;

    public static ConfigEntry<bool> PlayCraftAnimation { get; private set; } = null!;

    public static ConfigEntry<int> BulkCraftCount { get; private set; } = null!;

    public static ConfigEntry<bool> AllowRightClickBulk { get; private set; } = null!;

    public static ConfigEntry<bool> OnlyShowCraftableWhenEmpty { get; private set; } = null!;

    public static ConfigEntry<bool> ShowShortcutHint { get; private set; } = null!;

    public static CraftExecutionMode ResolvedCraftMode =>
        CraftModeHelper.Parse(CraftMode?.Value);

    public static void Init()
    {
        Category = ConfigSystem.CreateFileCategory("EasyRecipe", "EasyRecipe", "EasyRecipe.cfg");

        Enabled = Category.CreateEntry(
            "Enabled",
            true,
            "Enable EasyRecipe",
            "Toggle clickable inventory crafting recipes and empty-mat recipe browsing.");

        CraftMode = Category.CreateEntry(
            "CraftMode",
            CraftModeHelper.InstantOption,
            "Craft Mode",
            "Instant: craft immediately on click. AutoFillMat: only place ingredients onto the crafting mat.");
        CraftMode.SetOptions(new[] { CraftModeHelper.InstantOption, CraftModeHelper.AutoFillMatOption });

        PlayCraftAnimation = Category.CreateEntry(
            "PlayCraftAnimation",
            true,
            "Play Craft Animation",
            "In Instant mode, play the normal first-person crafting animation once per click (even for bulk crafts). Disable for zero-animation instant crafting.");

        BulkCraftCount = Category.CreateEntry(
            "BulkCraftCount",
            5,
            "Bulk Craft Count",
            "Number of crafts triggered by Ctrl+Click or Right-Click.");
        BulkCraftCount.SetRange(1, 50);

        AllowRightClickBulk = Category.CreateEntry(
            "AllowRightClickBulk",
            true,
            "Right-Click Bulk Craft",
            "Allow Right-Click as a shortcut for bulk crafting in addition to Ctrl+Click.");

        OnlyShowCraftableWhenEmpty = Category.CreateEntry(
            "OnlyShowCraftableWhenEmpty",
            false,
            "Only Show Craftable (Empty Mat)",
            "When the crafting mat is empty, hide recipes you cannot currently craft.");

        ShowShortcutHint = Category.CreateEntry(
            "ShowShortcutHint",
            true,
            "Show Shortcut Hint",
            "Show a compact shortcut hint inside the recipe panel.");
    }
}
