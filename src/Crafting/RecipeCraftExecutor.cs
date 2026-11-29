using System;
using System.Collections.Generic;
using EasyRecipe.Config;
using EasyRecipe.Core;
using RedLoader;
using Sons.Crafting;
using Sons.Inventory;
using TheForest.Items.Inventory;
using TheForest.Utils;

namespace EasyRecipe.Crafting;

public readonly record struct CraftExecutionResult(int CraftedCount, bool AnimationStarted);

/// <summary>
/// Executes recipe clicks through the native <see cref="CraftingSystem"/> and <see cref="PlayerInventory"/>.
/// </summary>
public static class RecipeCraftExecutor
{
    private static bool _pendingPostAnimCleanup;

    public static bool IsInstantCrafting { get; private set; }

    public static void OnCraftCompletedCallback(CraftingSystem? craftingSystem)
    {
        if (IsInstantCrafting || !_pendingPostAnimCleanup || craftingSystem == null)
        {
            return;
        }

        _pendingPostAnimCleanup = false;
        craftingSystem.StashAllIngredients();
        craftingSystem.RefreshAvailableRecipes(true);
    }

    public static bool CanCraftAtLeastOnce(CraftingRecipe? recipe, PlayerInventory? inventory)
    {
        if (recipe == null || inventory == null)
        {
            return false;
        }

        List<IngredientRequirement> ingredients = BuildIngredientRequirements(recipe, inventory);
        List<ResultCapacityInfo> results = BuildResultCapacities(recipe, inventory);
        return CraftMath.ComputeMaxCraftCount(
            MapRecipeKind(recipe.RecipeType),
            ingredients,
            results,
            allowPartialFinalCraft: true) > 0;
    }

    public static CraftExecutionResult ExecuteRecipeClick(
        CraftingRecipe? recipe,
        int requestedCount,
        Action? onBeforeAnimatedCraft = null)
    {
        if (recipe == null || requestedCount <= 0)
        {
            return default;
        }

        CraftingSystem? craftingSystem = CraftingSystem.Instance;
        PlayerInventory? inventory = LocalPlayer.Inventory;
        if (craftingSystem == null || inventory == null)
        {
            return default;
        }

        if (craftingSystem._craftingCog != null && craftingSystem._craftingCog._craftingInProgress)
        {
            return default;
        }

        try
        {
            _pendingPostAnimCleanup = false;

            // Return any items currently on the mat first so stock/capacity math reflects true inventory.
            craftingSystem.StashAllIngredients();
            craftingSystem.StashAllCraftingResultItems();

            List<IngredientRequirement> ingredients = BuildIngredientRequirements(recipe, inventory);
            List<ResultCapacityInfo> results = BuildResultCapacities(recipe, inventory);
            RecipeKind kind = MapRecipeKind(recipe.RecipeType);

            int maxCraftable = CraftMath.ComputeMaxCraftCount(
                kind,
                ingredients,
                results,
                allowPartialFinalCraft: requestedCount == 1);

            int targetCount = CraftMath.ComputeTargetCount(requestedCount, maxCraftable);
            if (targetCount <= 0)
            {
                return default;
            }

            if (EasyRecipeConfig.ResolvedCraftMode == CraftExecutionMode.AutoFillMat)
            {
                int filled = ExecuteAutoFillMat(craftingSystem, inventory, recipe, targetCount);
                return new CraftExecutionResult(filled, AnimationStarted: false);
            }

            return ExecuteInstantCraft(craftingSystem, inventory, recipe, targetCount, onBeforeAnimatedCraft);
        }
        catch (Exception ex)
        {
            RLog.Error($"EasyRecipe failed executing recipe '{recipe.Name}': {ex}");
            try
            {
                IsInstantCrafting = false;
                _pendingPostAnimCleanup = false;
                craftingSystem.StashAllIngredients();
                craftingSystem.RefreshAvailableRecipes(true);
            }
            catch
            {
                // Ignore secondary cleanup errors after logging primary failure.
            }

            return default;
        }
    }

    private static int ExecuteAutoFillMat(
        CraftingSystem craftingSystem,
        PlayerInventory inventory,
        CraftingRecipe recipe,
        int targetCount)
    {
        var recipeIngredients = recipe.Ingredients;
        if (recipeIngredients == null || recipeIngredients.Count == 0)
        {
            return 0;
        }

        // Place reusable ingredients once so they aren't duplicated onto the mat.
        for (int i = 0; i < recipeIngredients.Count; i++)
        {
            CraftingIngredient ing = recipeIngredients[i];
            if (!ing.IsReusable)
            {
                continue;
            }

            int needed = Math.Max(0, ing.Count - craftingSystem.GetIngredientCount(ing.ItemId));
            for (int n = 0; n < needed; n++)
            {
                if (!TryMoveIngredientToMat(inventory, craftingSystem, ing.ItemId))
                {
                    craftingSystem.StashAllIngredients();
                    craftingSystem.RefreshAvailableRecipes(true);
                    return 0;
                }
            }
        }

        int setsPlaced = 0;
        for (int iter = 0; iter < targetCount; iter++)
        {
            if (!CanFitAnotherNonReusableSet(craftingSystem, inventory, recipeIngredients))
            {
                break;
            }

            bool setSucceeded = true;
            for (int i = 0; i < recipeIngredients.Count; i++)
            {
                CraftingIngredient ing = recipeIngredients[i];
                if (ing.IsReusable)
                {
                    continue;
                }

                for (int n = 0; n < ing.Count; n++)
                {
                    if (!TryMoveIngredientToMat(inventory, craftingSystem, ing.ItemId))
                    {
                        setSucceeded = false;
                        break;
                    }
                }

                if (!setSucceeded)
                {
                    break;
                }
            }

            if (!setSucceeded)
            {
                // Return all mat items safely to inventory so partial/failed moves never strand or drop items.
                craftingSystem.StashAllIngredients();
                setsPlaced = 0;
                break;
            }

            setsPlaced++;
        }

        craftingSystem.RefreshAvailableRecipes(true);
        craftingSystem._craftingCog?.RefreshCog();
        return setsPlaced;
    }

    private static CraftExecutionResult ExecuteInstantCraft(
        CraftingSystem craftingSystem,
        PlayerInventory inventory,
        CraftingRecipe recipe,
        int targetCount,
        Action? onBeforeAnimatedCraft)
    {
        var recipeIngredients = recipe.Ingredients;
        if (recipeIngredients == null || recipeIngredients.Count == 0)
        {
            return default;
        }

        (int instantCount, bool runFinalAnimated) = CraftMath.SplitInstantAndAnimated(
            targetCount,
            EasyRecipeConfig.PlayCraftAnimation.Value);

        bool prevSuppressAudio = craftingSystem._suppressCraftCompleteAudio;
        int crafted = 0;
        bool animationStarted = false;

        try
        {
            if (instantCount > 0)
            {
                IsInstantCrafting = true;
                for (int i = 0; i < instantCount; i++)
                {
                    if (!TryPlaceMissingIngredientsForOneCraft(craftingSystem, inventory, recipeIngredients))
                    {
                        break;
                    }

                    craftingSystem._suppressCraftCompleteAudio = runFinalAnimated || (i < instantCount - 1);
                    craftingSystem._timeUntilNextAllowedCraft = 0f;
                    craftingSystem.StashAllCraftingResultItems();
                    craftingSystem.RefreshAvailableRecipes(false);

                    if (!craftingSystem.HasSatisfiedRecipeWithCurrentIngredients(out CraftingRecipe? satisfied))
                    {
                        break;
                    }

                    craftingSystem.OnCraftCompleteInternal(satisfied ?? recipe);
                    craftingSystem.StashAllCraftingResultItems();
                    crafted++;
                }

                IsInstantCrafting = false;
            }

            if (runFinalAnimated)
            {
                craftingSystem._suppressCraftCompleteAudio = prevSuppressAudio;
                if (TryPlaceMissingIngredientsForOneCraft(craftingSystem, inventory, recipeIngredients))
                {
                    onBeforeAnimatedCraft?.Invoke();
                    craftingSystem._timeUntilNextAllowedCraft = 0f;
                    craftingSystem.StashAllCraftingResultItems();
                    craftingSystem.RefreshAvailableRecipes(false);

                    if (craftingSystem.TryCombineIngredients())
                    {
                        crafted++;
                        animationStarted = craftingSystem._craftingCog != null &&
                            craftingSystem._craftingCog._craftingInProgress;
                        if (animationStarted)
                        {
                            _pendingPostAnimCleanup = true;
                        }
                    }
                }
            }
        }
        finally
        {
            IsInstantCrafting = false;
            craftingSystem._suppressCraftCompleteAudio = prevSuppressAudio;

            if (!animationStarted)
            {
                craftingSystem.StashAllCraftingResultItems();
                craftingSystem.StashAllIngredients();
                craftingSystem.RefreshAvailableRecipes(true);
            }
        }

        return new CraftExecutionResult(crafted, animationStarted);
    }

    private static bool TryPlaceMissingIngredientsForOneCraft(
        CraftingSystem craftingSystem,
        PlayerInventory inventory,
        Il2CppSystem.Collections.Generic.List<CraftingIngredient> recipeIngredients)
    {
        if (!HasRequiredIngredientsForOneMore(craftingSystem, inventory, recipeIngredients))
        {
            return false;
        }

        for (int ingIdx = 0; ingIdx < recipeIngredients.Count; ingIdx++)
        {
            CraftingIngredient ing = recipeIngredients[ingIdx];
            int need = ing.Count - craftingSystem.GetIngredientCount(ing.ItemId);
            for (int n = 0; n < need; n++)
            {
                if (!TryMoveIngredientToMat(inventory, craftingSystem, ing.ItemId))
                {
                    return false;
                }
            }
        }

        return true;
    }

    private static bool CanFitAnotherNonReusableSet(
        CraftingSystem craftingSystem,
        PlayerInventory inventory,
        Il2CppSystem.Collections.Generic.List<CraftingIngredient> recipeIngredients)
    {
        for (int i = 0; i < recipeIngredients.Count; i++)
        {
            CraftingIngredient ing = recipeIngredients[i];
            if (ing.IsReusable || ing.Count <= 0)
            {
                continue;
            }

            if (inventory.AmountOf(ing.ItemId, true, false) < ing.Count)
            {
                return false;
            }

            if (!craftingSystem.CanHoldMoreOfIngredient(ing.ItemId))
            {
                return false;
            }
        }

        return true;
    }

    private static bool HasRequiredIngredientsForOneMore(
        CraftingSystem craftingSystem,
        PlayerInventory inventory,
        Il2CppSystem.Collections.Generic.List<CraftingIngredient> recipeIngredients)
    {
        for (int i = 0; i < recipeIngredients.Count; i++)
        {
            CraftingIngredient ing = recipeIngredients[i];
            if (ing.Count <= 0)
            {
                continue;
            }

            int onMat = craftingSystem.GetIngredientCount(ing.ItemId);
            int neededFromInventory = Math.Max(0, ing.Count - onMat);
            if (neededFromInventory > 0 && inventory.AmountOf(ing.ItemId, true, false) < neededFromInventory)
            {
                return false;
            }
        }

        return true;
    }

    private static bool TryMoveIngredientToMat(
        PlayerInventory inventory,
        CraftingSystem craftingSystem,
        int itemId)
    {
        ItemInstance? instance = inventory.GetItemInstanceOfType(itemId);
        if (instance == null)
        {
            return false;
        }

        bool removed = inventory.RemoveItem(itemId, 1, false, false, false, instance, false);
        if (!removed)
        {
            return false;
        }

        craftingSystem.AddIngredient(instance);
        return true;
    }

    private static List<IngredientRequirement> BuildIngredientRequirements(
        CraftingRecipe recipe,
        PlayerInventory inventory)
    {
        var list = new List<IngredientRequirement>();
        var ingredients = recipe.Ingredients;
        if (ingredients == null)
        {
            return list;
        }

        for (int i = 0; i < ingredients.Count; i++)
        {
            CraftingIngredient ing = ingredients[i];
            int owned = inventory.AmountOf(ing.ItemId, true, false);
            list.Add(new IngredientRequirement(ing.ItemId, ing.Count, ing.IsReusable, owned));
        }

        return list;
    }

    private static List<ResultCapacityInfo> BuildResultCapacities(
        CraftingRecipe recipe,
        PlayerInventory inventory)
    {
        var resultCounts = new Dictionary<int, int>();
        var resultingItems = recipe.GenerateResultingItems() ?? recipe._resultingItems;
        if (resultingItems != null)
        {
            for (int i = 0; i < resultingItems.Count; i++)
            {
                int id = resultingItems[i].Id;
                resultCounts[id] = resultCounts.TryGetValue(id, out int existing) ? existing + 1 : 1;
            }
        }

        var list = new List<ResultCapacityInfo>(resultCounts.Count);
        foreach (KeyValuePair<int, int> kvp in resultCounts)
        {
            int owned = inventory.AmountOf(kvp.Key, true, false);
            int maxOwned = inventory.GetMaxAmountOf(kvp.Key);
            list.Add(new ResultCapacityInfo(kvp.Key, kvp.Value, owned, maxOwned));
        }

        return list;
    }

    private static RecipeKind MapRecipeKind(CraftingRecipe.Type recipeType)
    {
        return recipeType switch
        {
            CraftingRecipe.Type.ApplyWeaponMod => RecipeKind.ApplyWeaponMod,
            CraftingRecipe.Type.DismantleWeaponMods => RecipeKind.DismantleWeaponMods,
            CraftingRecipe.Type.ArrowUpgrade => RecipeKind.ArrowUpgrade,
            _ => RecipeKind.CraftNewItem,
        };
    }
}
