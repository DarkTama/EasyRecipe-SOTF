using EasyRecipe.UI;
using HarmonyLib;
using Sons.Crafting;
using Sons.Inventory;

namespace EasyRecipe.Patches;

/// <summary>
/// Prevents clicks on the open recipe panel from falling through onto 3D inventory items,
/// crafting mat ingredients, or the crafting cog underneath.
/// </summary>
[HarmonyPatch]
public static class ClickThroughBlockPatches
{
    [HarmonyPatch(typeof(InventoryLayoutItemGroup), nameof(InventoryLayoutItemGroup.OnInteractWithItem))]
    [HarmonyPrefix]
    private static bool BlockInventoryInteract() => !RecipePanelController.IsPointerOverPanel;

    [HarmonyPatch(typeof(InventoryLayoutItemGroup), nameof(InventoryLayoutItemGroup.OnAddItemToMat))]
    [HarmonyPrefix]
    private static bool BlockInventoryAddToMat() => !RecipePanelController.IsPointerOverPanel;

    [HarmonyPatch(typeof(InventoryLayoutItemGroup), nameof(InventoryLayoutItemGroup.OnAlternateInteractWithItem))]
    [HarmonyPrefix]
    private static bool BlockInventoryAltInteract() => !RecipePanelController.IsPointerOverPanel;

    [HarmonyPatch(typeof(IngredientLayoutItemGroup), nameof(IngredientLayoutItemGroup.OnInteractWithItem))]
    [HarmonyPrefix]
    private static bool BlockIngredientInteract() => !RecipePanelController.IsPointerOverPanel;

    [HarmonyPatch(typeof(IngredientLayoutItemGroup), nameof(IngredientLayoutItemGroup.OnRemoveItemFromMat))]
    [HarmonyPrefix]
    private static bool BlockIngredientRemove() => !RecipePanelController.IsPointerOverPanel;

    [HarmonyPatch(typeof(CraftingCog), nameof(CraftingCog.OnInteract))]
    [HarmonyPrefix]
    private static bool BlockCogInteract() => !RecipePanelController.IsPointerOverPanel;
}
