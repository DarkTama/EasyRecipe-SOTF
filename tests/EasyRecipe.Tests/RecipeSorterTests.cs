using EasyRecipe.Core;
using Xunit;

namespace EasyRecipe.Tests;

public sealed class RecipeSorterTests
{
    private sealed record TestRecipe(string Name, bool Craftable);

    [Fact]
    public void SortAndFilter_PlacesCraftableFirstWhilePreservingRelativeOrder()
    {
        var recipes = new[]
        {
            new TestRecipe("Torch", false),
            new TestRecipe("Stone Arrow", true),
            new TestRecipe("Molotov", false),
            new TestRecipe("Bone Armor", true),
        };

        var sorted = RecipeSorter.SortAndFilter(recipes, r => r.Craftable, onlyShowCraftable: false);

        Assert.Equal(
            new[] { "Stone Arrow", "Bone Armor", "Torch", "Molotov" },
            sorted.ConvertAll(r => r.Name));
    }

    [Fact]
    public void SortAndFilter_OnlyShowCraftable_OmitsNonCraftable()
    {
        var recipes = new[]
        {
            new TestRecipe("Torch", false),
            new TestRecipe("Stone Arrow", true),
            new TestRecipe("Molotov", false),
            new TestRecipe("Bone Armor", true),
        };

        var filtered = RecipeSorter.SortAndFilter(recipes, r => r.Craftable, onlyShowCraftable: true);

        Assert.Equal(
            new[] { "Stone Arrow", "Bone Armor" },
            filtered.ConvertAll(r => r.Name));
    }
}
