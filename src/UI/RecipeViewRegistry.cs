using System;
using System.Collections.Generic;
using Sons.Crafting;
using Sons.UI;

namespace EasyRecipe.UI;

/// <summary>
/// Maps active <see cref="CraftingRecipeView"/> instances (by native pointer) to their <see cref="CraftingRecipe"/>.
/// </summary>
public static class RecipeViewRegistry
{
    private static readonly Dictionary<IntPtr, CraftingRecipe> ViewToRecipe = new();

    public static void Register(CraftingRecipeView? view, CraftingRecipe? recipe)
    {
        if (view == null || recipe == null)
        {
            return;
        }

        ViewToRecipe[view.Pointer] = recipe;
    }

    public static bool TryGetRecipe(CraftingRecipeView? view, out CraftingRecipe recipe)
    {
        if (view != null && ViewToRecipe.TryGetValue(view.Pointer, out CraftingRecipe? found) && found != null)
        {
            recipe = found;
            return true;
        }

        recipe = null!;
        return false;
    }

    public static void Clear()
    {
        ViewToRecipe.Clear();
    }
}
