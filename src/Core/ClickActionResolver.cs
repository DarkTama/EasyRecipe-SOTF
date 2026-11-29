using System;

namespace EasyRecipe.Core;

/// <summary>
/// Resolves mouse + modifier clicks into a requested craft count.
/// </summary>
public static class ClickActionResolver
{
    public const int MinBulkCount = 1;
    public const int MaxBulkCount = 50;

    public static int ResolveRequestedCount(
        bool leftClick,
        bool rightClick,
        bool shiftHeld,
        bool ctrlHeld,
        int bulkCraftCount,
        bool allowRightClickBulk)
    {
        int clampedBulk = Math.Clamp(bulkCraftCount, MinBulkCount, MaxBulkCount);

        if (leftClick)
        {
            if (shiftHeld)
            {
                return int.MaxValue;
            }

            return ctrlHeld ? clampedBulk : 1;
        }

        if (rightClick && allowRightClickBulk)
        {
            return clampedBulk;
        }

        return 0;
    }
}
