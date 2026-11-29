using System;

namespace EasyRecipe.Core;

/// <summary>
/// Execution behavior when a recipe row is clicked.
/// </summary>
public enum CraftExecutionMode
{
    Instant,
    AutoFillMat,
}

/// <summary>
/// Pure-C# mirror of <c>Sons.Crafting.CraftingRecipe.Type</c> for unit testing.
/// </summary>
public enum RecipeKind
{
    CraftNewItem,
    ApplyWeaponMod,
    DismantleWeaponMods,
    ArrowUpgrade,
}

public static class CraftModeHelper
{
    public const string InstantOption = "Instant";
    public const string AutoFillMatOption = "AutoFillMat";

    public static CraftExecutionMode Parse(string? value)
    {
        if (string.Equals(value, AutoFillMatOption, StringComparison.OrdinalIgnoreCase))
        {
            return CraftExecutionMode.AutoFillMat;
        }

        return CraftExecutionMode.Instant;
    }
}
