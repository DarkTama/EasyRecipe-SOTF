using System;
using System.Collections.Generic;

namespace EasyRecipe.Core;

public readonly record struct IngredientRequirement(
    int ItemId,
    int RequiredCount,
    bool IsReusable,
    int OwnedCount);

public readonly record struct ResultCapacityInfo(
    int ItemId,
    int YieldPerCraft,
    int CurrentOwned,
    int MaxOwned);

/// <summary>
/// Pure capacity and ingredient count calculations for single and bulk crafting.
/// </summary>
public static class CraftMath
{
    public const int HardMaxCraftsPerClick = 99;

    public static int ComputeMaxCraftCount(
        RecipeKind kind,
        IReadOnlyList<IngredientRequirement> ingredients,
        IReadOnlyList<ResultCapacityInfo> results,
        bool allowPartialFinalCraft)
    {
        if (ingredients == null || ingredients.Count == 0)
        {
            return 0;
        }

        int maxByIngredients = HardMaxCraftsPerClick;
        for (int i = 0; i < ingredients.Count; i++)
        {
            IngredientRequirement ing = ingredients[i];
            if (ing.RequiredCount <= 0)
            {
                continue;
            }

            if (ing.OwnedCount < ing.RequiredCount)
            {
                return 0;
            }

            if (!ing.IsReusable)
            {
                int possible = ing.OwnedCount / ing.RequiredCount;
                if (possible < maxByIngredients)
                {
                    maxByIngredients = possible;
                }
            }
        }

        if (kind == RecipeKind.ApplyWeaponMod || kind == RecipeKind.DismantleWeaponMods)
        {
            return Math.Min(maxByIngredients, 1);
        }

        int maxByCapacity = HardMaxCraftsPerClick;
        if (kind == RecipeKind.CraftNewItem && results != null)
        {
            for (int i = 0; i < results.Count; i++)
            {
                ResultCapacityInfo res = results[i];
                if (res.MaxOwned <= 0 || res.YieldPerCraft <= 0)
                {
                    continue;
                }

                int remaining = Math.Max(0, res.MaxOwned - res.CurrentOwned);
                if (remaining == 0)
                {
                    return 0;
                }

                int fullCrafts = remaining / res.YieldPerCraft;
                int allowedForResult = fullCrafts > 0
                    ? fullCrafts
                    : (allowPartialFinalCraft ? 1 : 0);

                if (allowedForResult < maxByCapacity)
                {
                    maxByCapacity = allowedForResult;
                }
            }
        }

        int combined = Math.Min(maxByIngredients, maxByCapacity);
        return Math.Clamp(combined, 0, HardMaxCraftsPerClick);
    }

    public static int ComputeTargetCount(int requestedCount, int maxCraftable)
    {
        if (requestedCount <= 0 || maxCraftable <= 0)
        {
            return 0;
        }

        return Math.Min(requestedCount, maxCraftable);
    }

    public static (int InstantCount, bool RunFinalAnimatedCraft) SplitInstantAndAnimated(
        int targetCount,
        bool playCraftAnimation)
    {
        if (targetCount <= 0)
        {
            return (0, false);
        }

        if (!playCraftAnimation)
        {
            return (targetCount, false);
        }

        return (targetCount - 1, true);
    }
}
