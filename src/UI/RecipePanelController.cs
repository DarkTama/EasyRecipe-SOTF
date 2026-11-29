using System;
using EasyRecipe.Config;
using EasyRecipe.Core;
using EasyRecipe.Crafting;
using Sons.Crafting;
using Sons.UI;
using TheForest.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EasyRecipe.UI;

/// <summary>
/// Manages hover stay-open behavior, row hit-testing/highlighting, shortcut hint rendering,
/// and click dispatch for the inventory crafting recipe list.
/// </summary>
public static class RecipePanelController
{
    private const float HoverGraceSeconds = 0.25f;
    private const float PanelHoverPaddingPx = 24f;

    private static readonly HoverPanelStateMachine HoverState = new(HoverGraceSeconds);

    private static bool _isExplicitClose;
    private static CraftingRecipeView? _hoveredView;
    private static Image? _hoveredImage;
    private static Color _hoveredOriginalImageColor;
    private static TextMeshProUGUI? _hoveredLabel;
    private static Color _hoveredOriginalLabelColor;

    private static GameObject? _hintObject;
    private static TextMeshProUGUI? _hintText;

    public static bool ShouldSuppressClose =>
        !_isExplicitClose &&
        EasyRecipeConfig.Enabled.Value &&
        HoverState.ShouldSuppressClose;

    public static bool IsPointerOverPanel =>
        EasyRecipeConfig.Enabled.Value &&
        HoverState.IsPointerOverPanel;

    public static void OnCogEnter()
    {
        HoverState.OnCogHoverEntered();
    }

    public static void OnCogExit()
    {
        HoverState.OnCogHoverExited();
    }

    public static void OnPanelShown(HudGui hudGui)
    {
        if (!HoverState.IsOpen)
        {
            HoverState.OnCogHoverEntered();
        }

        ClearRowHighlight();
        UpdateHintLabel(hudGui, visible: true);
    }

    public static void OnPanelHidden()
    {
        ClearRowHighlight();
        HoverState.ForceClose();
        SetHintVisible(false);
    }

    public static void OnInventoryUpdate(HudGui? hudGui)
    {
        if (hudGui == null)
        {
            return;
        }

        if (!EasyRecipeConfig.Enabled.Value)
        {
            if (HoverState.IsOpen)
            {
                ClosePanelExplicitly(hudGui);
            }
            return;
        }

        RectTransform? panelRect = ResolvePanelHitRect(hudGui);
        Vector2? mousePos = Mouse.current != null ? Mouse.current.position.ReadValue() : null;
        Camera? canvasCam = GetCanvasCamera(panelRect);

        bool pointerOverCog = IsPointerOverCog();
        bool pointerOverPanel =
            HoverState.IsOpen &&
            mousePos.HasValue &&
            panelRect != null &&
            panelRect.gameObject.activeInHierarchy &&
            ContainsScreenPointWithPadding(panelRect, mousePos.Value, canvasCam, PanelHoverPaddingPx);

        bool shouldClose = HoverState.Update(
            Time.unscaledDeltaTime,
            LocalPlayer.IsInInventory,
            pointerOverCog,
            pointerOverPanel);

        if (shouldClose)
        {
            ClosePanelExplicitly(hudGui);
            return;
        }

        if (!HoverState.IsOpen || !LocalPlayer.IsInInventory)
        {
            ClearRowHighlight();
            SetHintVisible(false);
            return;
        }

        UpdateHintLabel(hudGui, visible: true);

        if (!mousePos.HasValue || panelRect == null || !panelRect.gameObject.activeInHierarchy)
        {
            ClearRowHighlight();
            return;
        }

        CraftingRecipeView? hitView = FindHoveredRecipeView(hudGui, panelRect, mousePos.Value, canvasCam);
        UpdateRowHighlight(hitView);

        if (hitView == null || !hitView.IsCraftable)
        {
            return;
        }

        int requestedCount = ReadRequestedClickCount();
        if (requestedCount <= 0)
        {
            return;
        }

        if (!RecipeViewRegistry.TryGetRecipe(hitView, out CraftingRecipe recipe))
        {
            return;
        }

        int executed = RecipeCraftExecutor.ExecuteRecipeClick(recipe, requestedCount);
        if (executed <= 0)
        {
            return;
        }

        if (EasyRecipeConfig.ResolvedCraftMode == CraftExecutionMode.Instant)
        {
            RefreshOpenRecipeList(hudGui);
        }
        else
        {
            ClosePanelExplicitly(hudGui);
        }
    }

    private static int ReadRequestedClickCount()
    {
        Mouse? mouse = Mouse.current;
        if (mouse == null)
        {
            return 0;
        }

        bool leftClick = mouse.leftButton.wasPressedThisFrame;
        bool rightClick = mouse.rightButton.wasPressedThisFrame;
        if (!leftClick && !rightClick)
        {
            return 0;
        }

        Keyboard? keyboard = Keyboard.current;
        bool shiftHeld = keyboard != null &&
            (keyboard.shiftKey.isPressed || keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        bool ctrlHeld = keyboard != null &&
            (keyboard.ctrlKey.isPressed || keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);

        return ClickActionResolver.ResolveRequestedCount(
            leftClick,
            rightClick,
            shiftHeld,
            ctrlHeld,
            EasyRecipeConfig.BulkCraftCount.Value,
            EasyRecipeConfig.AllowRightClickBulk.Value);
    }

    private static void RefreshOpenRecipeList(HudGui hudGui)
    {
        CraftingSystem? craftingSystem = CraftingSystem.Instance;
        if (craftingSystem == null)
        {
            return;
        }

        ClearRowHighlight();
        RecipeViewRegistry.Clear();

        if (craftingSystem.CurrentIngredients != null && craftingSystem.CurrentIngredients.Count > 0)
        {
            hudGui.ShowValidCraftingRecipes(true, craftingSystem.CurrentlyAvailableRecipes);
        }
        else
        {
            hudGui.ShowValidCraftingRecipes(true, null);
        }
    }

    private static void ClosePanelExplicitly(HudGui hudGui)
    {
        ClearRowHighlight();
        HoverState.ForceClose();
        SetHintVisible(false);

        _isExplicitClose = true;
        try
        {
            hudGui.ShowValidCraftingRecipes(false, null);
        }
        finally
        {
            _isExplicitClose = false;
        }
    }

    private static bool IsPointerOverCog()
    {
        CraftingCog? cog = CraftingSystem.Instance?._craftingCog;
        return cog != null && cog._isMouseOver;
    }

    private static RectTransform? ResolvePanelHitRect(HudGui hudGui)
    {
        RectTransform? availableView = hudGui._availableRecipesView;
        if (availableView == null)
        {
            return null;
        }

        ScrollRect? scrollRect = availableView.GetComponentInParent<ScrollRect>()
            ?? availableView.GetComponent<ScrollRect>();

        if (scrollRect != null && scrollRect.viewport != null)
        {
            return scrollRect.viewport;
        }

        return availableView;
    }

    private static Camera? GetCanvasCamera(RectTransform? rect)
    {
        if (rect == null)
        {
            return null;
        }

        Canvas? canvas = rect.GetComponentInParent<Canvas>();
        Canvas? rootCanvas = canvas != null ? canvas.rootCanvas : null;
        if (rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            return null;
        }

        return rootCanvas.worldCamera;
    }

    private static bool ContainsScreenPointWithPadding(
        RectTransform rect,
        Vector2 screenPoint,
        Camera? cam,
        float paddingPx)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPoint, cam, out Vector2 local))
        {
            return false;
        }

        Rect r = rect.rect;
        return local.x >= r.xMin - paddingPx
            && local.x <= r.xMax + paddingPx
            && local.y >= r.yMin - paddingPx
            && local.y <= r.yMax + paddingPx;
    }

    private static CraftingRecipeView? FindHoveredRecipeView(
        HudGui hudGui,
        RectTransform panelRect,
        Vector2 mousePos,
        Camera? cam)
    {
        if (!RectTransformUtility.RectangleContainsScreenPoint(panelRect, mousePos, cam))
        {
            return null;
        }

        var views = hudGui._craftingRecipeViews;
        if (views == null)
        {
            return null;
        }

        for (int i = 0; i < views.Count; i++)
        {
            CraftingRecipeView? view = views[i];
            if (view == null || !view.gameObject.activeInHierarchy)
            {
                continue;
            }

            RectTransform? viewRect = view.GetComponent<RectTransform>();
            if (viewRect == null)
            {
                continue;
            }

            if (RectTransformUtility.RectangleContainsScreenPoint(viewRect, mousePos, cam))
            {
                return view;
            }
        }

        return null;
    }

    private static void UpdateRowHighlight(CraftingRecipeView? view)
    {
        if (_hoveredView == view)
        {
            return;
        }

        ClearRowHighlight();

        if (view == null || !view.IsCraftable)
        {
            return;
        }

        _hoveredView = view;

        Image? bg = view.GetComponent<Image>();
        if (bg != null)
        {
            _hoveredImage = bg;
            _hoveredOriginalImageColor = bg.color;
            Color c = bg.color;
            bg.color = new Color(
                Mathf.Clamp01(c.r + 0.14f),
                Mathf.Clamp01(c.g + 0.16f),
                Mathf.Clamp01(c.b + 0.14f),
                Mathf.Clamp01(Mathf.Max(c.a, 0.35f)));
        }

        TextMeshProUGUI? label = view._recipeName;
        if (label != null)
        {
            _hoveredLabel = label;
            _hoveredOriginalLabelColor = label.color;
            label.color = new Color(1f, 0.96f, 0.72f, 1f);
        }
    }

    private static void ClearRowHighlight()
    {
        if (_hoveredImage != null)
        {
            _hoveredImage.color = _hoveredOriginalImageColor;
            _hoveredImage = null;
        }

        if (_hoveredLabel != null)
        {
            _hoveredLabel.color = _hoveredOriginalLabelColor;
            _hoveredLabel = null;
        }

        _hoveredView = null;
    }

    private static void UpdateHintLabel(HudGui hudGui, bool visible)
    {
        if (!visible || !EasyRecipeConfig.ShowShortcutHint.Value)
        {
            SetHintVisible(false);
            return;
        }

        RectTransform? anchorRect = ResolvePanelHitRect(hudGui);
        if (anchorRect == null || anchorRect.parent == null)
        {
            return;
        }

        if (_hintObject == null || _hintText == null)
        {
            CreateHintObject(hudGui, anchorRect);
        }

        if (_hintObject == null || _hintText == null)
        {
            return;
        }

        int bulk = Math.Clamp(EasyRecipeConfig.BulkCraftCount.Value, 1, 50);
        string bulkBinding = EasyRecipeConfig.AllowRightClickBulk.Value ? "Ctrl/RMB" : "Ctrl+LMB";
        string modeTag = EasyRecipeConfig.ResolvedCraftMode == CraftExecutionMode.AutoFillMat
            ? "Fill"
            : "Craft";

        _hintText.text = $"{modeTag}: LMB x1 | {bulkBinding} x{bulk} | Shift Max";
        SyncHintPosition(anchorRect);
        _hintObject.SetActive(true);
    }

    private static void CreateHintObject(HudGui hudGui, RectTransform anchorRect)
    {
        TextMeshProUGUI? templateLabel = FindTemplateLabel(hudGui);
        if (templateLabel == null)
        {
            return;
        }

        var go = new GameObject("EasyRecipeShortcutHint");
        go.transform.SetParent(anchorRect.parent, false);

        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = anchorRect.anchorMin;
        rect.anchorMax = anchorRect.anchorMax;
        rect.pivot = new Vector2(anchorRect.pivot.x, 0f);
        rect.sizeDelta = new Vector2(Mathf.Max(anchorRect.rect.width, 280f), 22f);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = templateLabel.font;
        tmp.fontSharedMaterial = templateLabel.fontSharedMaterial;
        tmp.fontSize = 13f;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = new Color(0.88f, 0.90f, 0.85f, 0.85f);
        tmp.raycastTarget = false;

        _hintObject = go;
        _hintText = tmp;
    }

    private static void SyncHintPosition(RectTransform anchorRect)
    {
        if (_hintObject == null)
        {
            return;
        }

        RectTransform? hintRect = _hintObject.GetComponent<RectTransform>();
        if (hintRect == null)
        {
            return;
        }

        float topOffset = anchorRect.rect.height * (1f - anchorRect.pivot.y) + 4f;
        hintRect.anchoredPosition = new Vector2(anchorRect.anchoredPosition.x, anchorRect.anchoredPosition.y + topOffset);
    }

    private static TextMeshProUGUI? FindTemplateLabel(HudGui hudGui)
    {
        var views = hudGui._craftingRecipeViews;
        if (views == null)
        {
            return null;
        }

        for (int i = 0; i < views.Count; i++)
        {
            CraftingRecipeView? view = views[i];
            if (view != null && view._recipeName != null)
            {
                return view._recipeName;
            }
        }

        return null;
    }

    private static void SetHintVisible(bool visible)
    {
        if (_hintObject != null && _hintObject.activeSelf != visible)
        {
            _hintObject.SetActive(visible);
        }
    }
}
