using EasyRecipe.Core;
using Xunit;

namespace EasyRecipe.Tests;

public sealed class HoverPanelStateMachineTests
{
    [Fact]
    public void LeavingCog_KeepsPanelOpenDuringGracePeriod_ThenCloses()
    {
        var sm = new HoverPanelStateMachine(graceSeconds: 0.25f);

        sm.OnCogHoverEntered();
        Assert.True(sm.IsOpen);
        Assert.True(sm.ShouldSuppressClose);

        sm.OnCogHoverExited();
        Assert.False(sm.Update(0.10f, isInventoryOpen: true, panelActuallyVisible: true, pointerOverCog: false, pointerOverPanel: false));
        Assert.True(sm.IsOpen);
        Assert.True(sm.ShouldSuppressClose);

        Assert.True(sm.Update(0.20f, isInventoryOpen: true, panelActuallyVisible: true, pointerOverCog: false, pointerOverPanel: false));
        Assert.False(sm.IsOpen);
        Assert.False(sm.ShouldSuppressClose);
        Assert.False(sm.IsPointerOverPanel);
    }

    [Fact]
    public void EnteringPanel_HoldsOpenIndefinitely_AndResetsGraceTimer()
    {
        var sm = new HoverPanelStateMachine(graceSeconds: 0.25f);

        sm.OnCogHoverEntered();
        sm.OnCogHoverExited();
        Assert.False(sm.Update(0.20f, isInventoryOpen: true, panelActuallyVisible: true, pointerOverCog: false, pointerOverPanel: false));

        // Pointer reaches the recipe panel before grace expires.
        Assert.False(sm.Update(5.00f, isInventoryOpen: true, panelActuallyVisible: true, pointerOverCog: false, pointerOverPanel: true));
        Assert.True(sm.IsOpen);
        Assert.True(sm.IsPointerOverPanel);

        // Pointer leaves panel: grace period starts fresh (0.25s).
        Assert.False(sm.Update(0.10f, isInventoryOpen: true, panelActuallyVisible: true, pointerOverCog: false, pointerOverPanel: false));
        Assert.True(sm.IsOpen);
        Assert.False(sm.IsPointerOverPanel);

        Assert.True(sm.Update(0.20f, isInventoryOpen: true, panelActuallyVisible: true, pointerOverCog: false, pointerOverPanel: false));
        Assert.False(sm.IsOpen);
    }

    [Fact]
    public void ClosingInventory_ForcesImmediateClose()
    {
        var sm = new HoverPanelStateMachine(graceSeconds: 0.25f);

        sm.OnCogHoverEntered();
        sm.Update(0.01f, isInventoryOpen: true, panelActuallyVisible: true, pointerOverCog: false, pointerOverPanel: true);

        bool closed = sm.Update(0.01f, isInventoryOpen: false, panelActuallyVisible: true, pointerOverCog: false, pointerOverPanel: true);

        Assert.True(closed);
        Assert.False(sm.IsOpen);
        Assert.False(sm.IsPointerOverPanel);
        Assert.False(sm.ShouldSuppressClose);
    }

    [Fact]
    public void PanelBecomingHiddenExternally_ResetsOpenAndPointerOverPanel()
    {
        var sm = new HoverPanelStateMachine(graceSeconds: 0.25f);

        sm.OnCogHoverEntered();
        Assert.False(sm.Update(0.01f, isInventoryOpen: true, panelActuallyVisible: true, pointerOverCog: false, pointerOverPanel: true));
        Assert.True(sm.IsOpen);
        Assert.True(sm.IsPointerOverPanel);

        bool shouldEmitClose = sm.Update(0.01f, isInventoryOpen: true, panelActuallyVisible: false, pointerOverCog: true, pointerOverPanel: true);

        Assert.False(shouldEmitClose);
        Assert.False(sm.IsOpen);
        Assert.False(sm.IsPointerOverPanel);
        Assert.False(sm.ShouldSuppressClose);
    }
}
