using System;
using EasyRecipe.Core;
using Xunit;

namespace EasyRecipe.Tests;

public sealed class CraftMathTests
{
    [Fact]
    public void ComputeMaxCraftCount_EmptyIngredients_ReturnsZero()
    {
        int result = CraftMath.ComputeMaxCraftCount(
            RecipeKind.CraftNewItem,
            Array.Empty<IngredientRequirement>(),
            Array.Empty<ResultCapacityInfo>(),
            allowPartialFinalCraft: true);

        Assert.Equal(0, result);
    }

    [Fact]
    public void ComputeMaxCraftCount_ReusableIngredientDoesNotCapMaxCount()
    {
        var ingredients = new[]
        {
            new IngredientRequirement(ItemId: 380, RequiredCount: 1, IsReusable: true, OwnedCount: 1),
            new IngredientRequirement(ItemId: 392, RequiredCount: 1, IsReusable: false, OwnedCount: 10),
        };
        var results = new[]
        {
            new ResultCapacityInfo(ItemId: 507, YieldPerCraft: 1, CurrentOwned: 0, MaxOwned: 20),
        };

        int result = CraftMath.ComputeMaxCraftCount(
            RecipeKind.CraftNewItem,
            ingredients,
            results,
            allowPartialFinalCraft: false);

        Assert.Equal(10, result);
    }

    [Fact]
    public void ComputeMaxCraftCount_MissingReusableIngredient_ReturnsZero()
    {
        var ingredients = new[]
        {
            new IngredientRequirement(ItemId: 380, RequiredCount: 1, IsReusable: true, OwnedCount: 0),
            new IngredientRequirement(ItemId: 392, RequiredCount: 1, IsReusable: false, OwnedCount: 10),
        };

        int result = CraftMath.ComputeMaxCraftCount(
            RecipeKind.CraftNewItem,
            ingredients,
            Array.Empty<ResultCapacityInfo>(),
            allowPartialFinalCraft: true);

        Assert.Equal(0, result);
    }

    [Theory]
    [InlineData(12, 20, 4, false, 2)]
    [InlineData(12, 20, 4, true, 2)]
    [InlineData(18, 20, 4, false, 0)]
    [InlineData(18, 20, 4, true, 1)]
    [InlineData(20, 20, 4, false, 0)]
    [InlineData(20, 20, 4, true, 0)]
    public void ComputeMaxCraftCount_MultiYieldOutputCapacityCap(
        int currentOwned,
        int maxOwned,
        int yieldPerCraft,
        bool allowPartialFinalCraft,
        int expectedMax)
    {
        var ingredients = new[]
        {
            new IngredientRequirement(ItemId: 392, RequiredCount: 2, IsReusable: false, OwnedCount: 100),
        };
        var results = new[]
        {
            new ResultCapacityInfo(ItemId: 507, YieldPerCraft: yieldPerCraft, CurrentOwned: currentOwned, MaxOwned: maxOwned),
        };

        int result = CraftMath.ComputeMaxCraftCount(
            RecipeKind.CraftNewItem,
            ingredients,
            results,
            allowPartialFinalCraft);

        Assert.Equal(expectedMax, result);
    }

    [Theory]
    [InlineData(RecipeKind.ApplyWeaponMod)]
    [InlineData(RecipeKind.DismantleWeaponMods)]
    public void ComputeMaxCraftCount_SingleOperationRecipesCapAtOne(RecipeKind kind)
    {
        var ingredients = new[]
        {
            new IngredientRequirement(ItemId: 10, RequiredCount: 1, IsReusable: false, OwnedCount: 25),
        };
        var results = new[]
        {
            new ResultCapacityInfo(ItemId: 20, YieldPerCraft: 1, CurrentOwned: 0, MaxOwned: 10),
        };

        int result = CraftMath.ComputeMaxCraftCount(kind, ingredients, results, allowPartialFinalCraft: true);

        Assert.Equal(1, result);
    }

    [Fact]
    public void ComputeMaxCraftCount_ClampsToHardMaxCraftsPerClick()
    {
        var ingredients = new[]
        {
            new IngredientRequirement(ItemId: 1, RequiredCount: 1, IsReusable: false, OwnedCount: 500),
        };

        int result = CraftMath.ComputeMaxCraftCount(
            RecipeKind.CraftNewItem,
            ingredients,
            Array.Empty<ResultCapacityInfo>(),
            allowPartialFinalCraft: false);

        Assert.Equal(CraftMath.HardMaxCraftsPerClick, result);
    }

    [Theory]
    [InlineData(1, 5, 1)]
    [InlineData(5, 3, 3)]
    [InlineData(int.MaxValue, 12, 12)]
    [InlineData(0, 5, 0)]
    [InlineData(5, 0, 0)]
    public void ComputeTargetCount_RespectsRequestedAndMaxCraftable(int requested, int maxCraftable, int expected)
    {
        Assert.Equal(expected, CraftMath.ComputeTargetCount(requested, maxCraftable));
    }

    [Theory]
    [InlineData(0, true, 0, false)]
    [InlineData(0, false, 0, false)]
    [InlineData(1, true, 0, true)]
    [InlineData(5, true, 4, true)]
    [InlineData(1, false, 1, false)]
    [InlineData(5, false, 5, false)]
    public void SplitInstantAndAnimated_SplitsBatchCorrectly(
        int targetCount,
        bool playCraftAnimation,
        int expectedInstant,
        bool expectedAnimated)
    {
        var result = CraftMath.SplitInstantAndAnimated(targetCount, playCraftAnimation);

        Assert.Equal((expectedInstant, expectedAnimated), result);
    }
}
