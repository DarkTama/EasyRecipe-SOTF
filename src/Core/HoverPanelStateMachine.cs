namespace EasyRecipe.Core;

/// <summary>
/// Tracks the crafting gear-to-recipe-panel hover grace window so the panel stays open
/// while the pointer travels from the gear icon into the recipe list.
/// </summary>
public sealed class HoverPanelStateMachine
{
    private readonly float _graceSeconds;
    private float _remainingGrace;
    private bool _pointerOverCog;

    public HoverPanelStateMachine(float graceSeconds = 0.25f)
    {
        _graceSeconds = graceSeconds < 0f ? 0f : graceSeconds;
    }

    public bool IsOpen { get; private set; }

    public bool IsPointerOverPanel { get; private set; }

    public bool ShouldSuppressClose => IsOpen && (_pointerOverCog || IsPointerOverPanel || _remainingGrace > 0f);

    public void OnCogHoverEntered()
    {
        IsOpen = true;
        _pointerOverCog = true;
        _remainingGrace = _graceSeconds;
    }

    public void OnCogHoverExited()
    {
        _pointerOverCog = false;
        if (IsOpen)
        {
            _remainingGrace = _graceSeconds;
        }
    }

    /// <summary>
    /// Advances the hover timer and returns <c>true</c> only on the frame the panel should close.
    /// </summary>
    public bool Update(
        float deltaTime,
        bool isInventoryOpen,
        bool panelActuallyVisible,
        bool pointerOverCog,
        bool pointerOverPanel)
    {
        if (!isInventoryOpen)
        {
            bool wasOpen = IsOpen;
            ForceClose();
            return wasOpen;
        }

        if (IsOpen && !panelActuallyVisible)
        {
            ForceClose();
            return false;
        }

        _pointerOverCog = pointerOverCog;
        IsPointerOverPanel = IsOpen && pointerOverPanel;

        if (!IsOpen)
        {
            return false;
        }

        if (_pointerOverCog || IsPointerOverPanel)
        {
            _remainingGrace = _graceSeconds;
            return false;
        }

        float dt = deltaTime < 0f ? 0f : deltaTime;
        _remainingGrace -= dt;
        if (_remainingGrace <= 0f)
        {
            ForceClose();
            return true;
        }

        return false;
    }

    public void ForceClose()
    {
        IsOpen = false;
        IsPointerOverPanel = false;
        _pointerOverCog = false;
        _remainingGrace = 0f;
    }
}
