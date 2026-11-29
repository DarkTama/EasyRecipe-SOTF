using EasyRecipe.Config;
using EasyRecipe.UI;
using HarmonyLib;
using Sons.Crafting;
using TheForest.Utils;

namespace EasyRecipe.Patches;

/// <summary>
/// Keeps the crafting cog visible and hoverable when the crafting mat is empty,
/// and forwards cog hover transitions to <see cref="RecipePanelController"/>.
/// </summary>
[HarmonyPatch(typeof(CraftingCog))]
public static class CraftingCogPatches
{
    [HarmonyPatch(nameof(CraftingCog.CogIsVisible))]
    [HarmonyPostfix]
    private static void CogIsVisiblePostfix(CraftingCog __instance, ref bool __result)
    {
        if (!EasyRecipeConfig.Enabled.Value || !LocalPlayer.IsInInventory)
        {
            return;
        }

        if (__instance != null && !__instance._craftingInProgress)
        {
            __result = true;
        }
    }

    [HarmonyPatch(nameof(CraftingCog.OnEnable))]
    [HarmonyPostfix]
    private static void OnEnablePostfix(CraftingCog __instance)
    {
        EnsureCogActiveWhenEmpty(__instance);
    }

    [HarmonyPatch(nameof(CraftingCog.RefreshCog))]
    [HarmonyPostfix]
    private static void RefreshCogPostfix(CraftingCog __instance)
    {
        EnsureCogActiveWhenEmpty(__instance);
    }

    [HarmonyPatch(nameof(CraftingCog.OnMouseEnter))]
    [HarmonyPostfix]
    private static void OnMouseEnterPostfix(CraftingCog __instance)
    {
        if (!EasyRecipeConfig.Enabled.Value || !LocalPlayer.IsInInventory || __instance == null || __instance._craftingInProgress)
        {
            return;
        }

        RecipePanelController.OnCogEnter();

        CraftingSystem? craftingSystem = CraftingSystem.Instance;
        if (craftingSystem != null &&
            (craftingSystem.CurrentIngredients == null || craftingSystem.CurrentIngredients.Count == 0) &&
            HudGui.HasInstance)
        {
            HudGui.Instance.ShowValidCraftingRecipes(true, null);
        }
    }

    [HarmonyPatch(nameof(CraftingCog.OnMouseExit))]
    [HarmonyPostfix]
    private static void OnMouseExitPostfix()
    {
        if (!EasyRecipeConfig.Enabled.Value)
        {
            return;
        }

        RecipePanelController.OnCogExit();
    }

    private static void EnsureCogActiveWhenEmpty(CraftingCog? cog)
    {
        if (cog == null || !EasyRecipeConfig.Enabled.Value || !LocalPlayer.IsInInventory || cog._craftingInProgress)
        {
            return;
        }

        CraftingSystem? craftingSystem = CraftingSystem.Instance;
        if (craftingSystem != null &&
            (craftingSystem.CurrentIngredients == null || craftingSystem.CurrentIngredients.Count == 0))
        {
            cog.ActivateCog(true);
        }
    }
}
