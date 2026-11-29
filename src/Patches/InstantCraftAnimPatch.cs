using EasyRecipe.Crafting;
using HarmonyLib;

namespace EasyRecipe.Patches;

/// <summary>
/// Prevents the 3D player craft body animation from starting during Instant Craft execution.
/// </summary>
[HarmonyPatch(typeof(InventoryAnimController), nameof(InventoryAnimController.OnCraftBegin))]
public static class InstantCraftAnimPatch
{
    [HarmonyPrefix]
    private static bool SuppressDuringInstantCraft() => !RecipeCraftExecutor.IsInstantCrafting;
}
