using System;
using System.Collections.Generic;

namespace EasyRecipe.Core;

/// <summary>
/// Stable partitioning of recipes so craftable entries appear first.
/// </summary>
public static class RecipeSorter
{
    public static List<T> SortAndFilter<T>(
        IEnumerable<T> recipes,
        Func<T, bool> isCraftable,
        bool onlyShowCraftable)
    {
        var craftable = new List<T>();
        var uncraftable = onlyShowCraftable ? null : new List<T>();

        if (recipes == null || isCraftable == null)
        {
            return craftable;
        }

        foreach (T recipe in recipes)
        {
            if (isCraftable(recipe))
            {
                craftable.Add(recipe);
            }
            else if (uncraftable != null)
            {
                uncraftable.Add(recipe);
            }
        }

        if (uncraftable != null && uncraftable.Count > 0)
        {
            craftable.AddRange(uncraftable);
        }

        return craftable;
    }
}
