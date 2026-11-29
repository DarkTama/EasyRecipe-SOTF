using EasyRecipe.Core;
using Xunit;

namespace EasyRecipe.Tests;

public sealed class ClickActionResolverTests
{
    [Fact]
    public void LeftClickAlone_ReturnsOne()
    {
        int count = ClickActionResolver.ResolveRequestedCount(
            leftClick: true, rightClick: false, shiftHeld: false, ctrlHeld: false, bulkCraftCount: 5, allowRightClickBulk: true);

        Assert.Equal(1, count);
    }

    [Fact]
    public void ShiftPlusLeftClick_OverridesCtrlAndReturnsMax()
    {
        int count = ClickActionResolver.ResolveRequestedCount(
            leftClick: true, rightClick: false, shiftHeld: true, ctrlHeld: true, bulkCraftCount: 5, allowRightClickBulk: true);

        Assert.Equal(int.MaxValue, count);
    }

    [Fact]
    public void CtrlPlusLeftClick_ReturnsClampedBulkCount()
    {
        int count = ClickActionResolver.ResolveRequestedCount(
            leftClick: true, rightClick: false, shiftHeld: false, ctrlHeld: true, bulkCraftCount: 8, allowRightClickBulk: false);

        Assert.Equal(8, count);
    }

    [Theory]
    [InlineData(true, 7, 7)]
    [InlineData(false, 7, 0)]
    public void RightClick_RespectsAllowRightClickBulk(bool allowRightClickBulk, int bulkCount, int expected)
    {
        int count = ClickActionResolver.ResolveRequestedCount(
            leftClick: false, rightClick: true, shiftHeld: false, ctrlHeld: false, bulkCraftCount: bulkCount, allowRightClickBulk: allowRightClickBulk);

        Assert.Equal(expected, count);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(100, 50)]
    public void BulkCraftCount_IsClampedBetweenOneAndFifty(int configuredBulk, int expected)
    {
        int count = ClickActionResolver.ResolveRequestedCount(
            leftClick: true, rightClick: false, shiftHeld: false, ctrlHeld: true, bulkCraftCount: configuredBulk, allowRightClickBulk: true);

        Assert.Equal(expected, count);
    }

    [Fact]
    public void NoClick_ReturnsZero()
    {
        int count = ClickActionResolver.ResolveRequestedCount(
            leftClick: false, rightClick: false, shiftHeld: true, ctrlHeld: true, bulkCraftCount: 5, allowRightClickBulk: true);

        Assert.Equal(0, count);
    }
}
