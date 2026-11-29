using EasyRecipe.Crafting;
using HarmonyLib;
using Sons.Crafting;

namespace EasyRecipe.Patches;

/// <summary>
/// Suppresses the 3D player craft body animation during silent instant-craft steps,
/// and cleans up leftover reusable ingredients when an animated EasyRecipe craft completes.
/// </summary>
[HarmonyPatch]
public static class InstantCraftAnimPatch
{
    [HarmonyPatch(typeof(InventoryAnimController), nameof(InventoryAnimController.OnCraftBegin))]
    [HarmonyPrefix]
    private static bool SuppressDuringInstantCraft() => !RecipeCraftExecutor.IsInstantCrafting;

    [HarmonyPatch(typeof(CraftingSystem), nameof(CraftingSystem.OnCraftCompleteInternal))]
    [HarmonyPostfix]
    private static void OnCraftCompletePostfix(CraftingSystem __instance)
    {
        RecipeCraftExecutor.OnCraftCompletedCallback(__instance);
    }
}
