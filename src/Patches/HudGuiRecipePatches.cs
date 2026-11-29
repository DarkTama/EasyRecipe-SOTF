using System.Collections.Generic;
using EasyRecipe.Config;
using EasyRecipe.Core;
using EasyRecipe.Crafting;
using EasyRecipe.UI;
using HarmonyLib;
using Sons.Crafting;
using Sons.UI;
using TheForest.Items.Inventory;
using TheForest.Utils;
using UnityEngine;
using Il2CppGeneric = Il2CppSystem.Collections.Generic;

namespace EasyRecipe.Patches;

/// <summary>
/// Populates empty-mat recipes before ScrollableRecipes runs, suppresses premature close
/// while the cursor travels into the recipe panel, and updates hover/click interactions.
/// </summary>
[HarmonyPatch]
public static class HudGuiRecipePatches
{
    [HarmonyPatch(typeof(HudGui), nameof(HudGui.ShowValidCraftingRecipes))]
    [HarmonyPriority(Priority.High)]
    [HarmonyPrefix]
    private static bool ShowValidCraftingRecipesPrefix(
        HudGui __instance,
        bool enable,
        ref Il2CppGeneric.IEnumerable<CraftingRecipe>? recipes)
    {
        if (!EasyRecipeConfig.Enabled.Value)
        {
            return true;
        }

        if (!enable)
        {
            if (RecipePanelController.ShouldSuppressClose)
            {
                return false;
            }

            RecipePanelController.OnPanelHidden();
            return true;
        }

        CraftingSystem? craftingSystem = CraftingSystem.Instance;
        bool matIsEmpty = craftingSystem == null ||
            craftingSystem.CurrentIngredients == null ||
            craftingSystem.CurrentIngredients.Count == 0;

        if (recipes == null || (matIsEmpty && IsEmpty(recipes)))
        {
            recipes = BuildEmptyMatRecipes(craftingSystem);
        }

        RecipeViewRegistry.Clear();
        RecipePanelController.OnPanelShown(__instance);
        return true;
    }

    private static bool IsEmpty(Il2CppGeneric.IEnumerable<CraftingRecipe> recipes)
    {
        var collection = recipes.TryCast<Il2CppGeneric.ICollection<CraftingRecipe>>();
        if (collection != null)
        {
            return collection.Count == 0;
        }

        var enumerator = recipes.GetEnumerator();
        if (enumerator == null)
        {
            return true;
        }

        try
        {
            var nonGeneric = enumerator.TryCast<Il2CppSystem.Collections.IEnumerator>();
            return nonGeneric == null || !nonGeneric.MoveNext();
        }
        finally
        {
            enumerator.TryCast<Il2CppSystem.IDisposable>()?.Dispose();
        }
    }

    [HarmonyPatch(typeof(HudGui), nameof(HudGui.InventoryUpdate))]
    [HarmonyPostfix]
    private static void InventoryUpdatePostfix(HudGui __instance)
    {
        RecipePanelController.OnInventoryUpdate(__instance);
    }

    [HarmonyPatch(typeof(HudGui), nameof(HudGui.SetCursorScreenPosition))]
    [HarmonyPostfix]
    private static void SetCursorScreenPositionPostfix(Vector3 screenPosition)
    {
        RecipePanelController.OnCursorScreenPositionUpdated(screenPosition);
    }

    [HarmonyPatch(typeof(CraftingRecipeView), nameof(CraftingRecipeView.Initialize))]
    [HarmonyPostfix]
    private static void CraftingRecipeViewInitializePostfix(CraftingRecipeView __instance, CraftingRecipe recipe)
    {
        RecipeViewRegistry.Register(__instance, recipe);
    }

    private static Il2CppGeneric.IEnumerable<CraftingRecipe> BuildEmptyMatRecipes(CraftingSystem? craftingSystem)
    {
        var il2cppList = new Il2CppGeneric.List<CraftingRecipe>();
        if (craftingSystem == null || craftingSystem._recipeDatabase == null || craftingSystem._recipeDatabase._recipes == null)
        {
            return il2cppList.Cast<Il2CppGeneric.IEnumerable<CraftingRecipe>>();
        }

        var dbRecipes = craftingSystem._recipeDatabase._recipes;
        var managed = new List<CraftingRecipe>(dbRecipes.Count);
        for (int i = 0; i < dbRecipes.Count; i++)
        {
            CraftingRecipe? recipe = dbRecipes[i];
            if (recipe != null)
            {
                managed.Add(recipe);
            }
        }

        PlayerInventory? inventory = LocalPlayer.Inventory;
        List<CraftingRecipe> sorted = RecipeSorter.SortAndFilter(
            managed,
            r => RecipeCraftExecutor.CanCraftAtLeastOnce(r, inventory),
            EasyRecipeConfig.OnlyShowCraftableWhenEmpty.Value);

        for (int i = 0; i < sorted.Count; i++)
        {
            il2cppList.Add(sorted[i]);
        }

        return il2cppList.Cast<Il2CppGeneric.IEnumerable<CraftingRecipe>>();
    }
}
