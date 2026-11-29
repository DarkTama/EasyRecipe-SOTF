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
/// Manages hover stay-open behavior, virtual-cursor hit-testing/highlighting,
/// shortcut hint rendering, and click dispatch for the inventory crafting recipe list.
/// </summary>
public static class RecipePanelController
{
    private const float HoverGraceSeconds = 0.25f;
    private const float PanelHoverPaddingPx = 24f;

    private static readonly HoverPanelStateMachine HoverState = new(HoverGraceSeconds);

    private static bool _isExplicitClose;
    private static bool _hasVirtualCursorPos;
    private static Vector2 _lastVirtualCursorPos;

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

    public static bool ShouldBlockInventoryClick =>
        EasyRecipeConfig.Enabled.Value &&
        HoverState.IsPointerOverPanel;

    public static bool ShouldBlockCogClick =>
        EasyRecipeConfig.Enabled.Value &&
        HoverState.IsPointerOverPanel &&
        _hoveredView != null &&
        IsViewCraftable(_hoveredView);

    public static void OnCursorScreenPositionUpdated(Vector3 screenPosition)
    {
        _lastVirtualCursorPos = new Vector2(screenPosition.x, screenPosition.y);
        _hasVirtualCursorPos = true;
    }

    public static void OnCogEnter()
    {
        if (HoverState.IsOpen)
        {
            HoverState.OnCogHoverEntered();
        }
    }

    public static void OnCogExit()
    {
        if (HoverState.IsOpen)
        {
            HoverState.OnCogHoverExited();
        }
    }

    public static void OnPanelShown(HudGui hudGui)
    {
        HoverState.OnCogHoverEntered();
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

        bool panelVisible = IsRecipesViewVisible(hudGui);
        RectTransform? panelRect = ResolvePanelHitRect(hudGui);
        Vector2? cursorPos = GetCursorScreenPosition(hudGui);
        Camera? canvasCam = GetCanvasCamera(panelRect);

        bool pointerOverCog = IsPointerOverCog();
        bool pointerOverPanel =
            HoverState.IsOpen &&
            panelVisible &&
            cursorPos.HasValue &&
            panelRect != null &&
            ContainsScreenPointWithPadding(panelRect, cursorPos.Value, canvasCam, PanelHoverPaddingPx);

        bool shouldClose = HoverState.Update(
            Time.unscaledDeltaTime,
            LocalPlayer.IsInInventory,
            panelVisible,
            pointerOverCog,
            pointerOverPanel);

        if (shouldClose)
        {
            ClosePanelExplicitly(hudGui);
            return;
        }

        if (!HoverState.IsOpen || !panelVisible || !LocalPlayer.IsInInventory)
        {
            ClearRowHighlight();
            SetHintVisible(false);
            return;
        }

        UpdateHintLabel(hudGui, visible: true);

        if (!cursorPos.HasValue || panelRect == null)
        {
            ClearRowHighlight();
            return;
        }

        CraftingRecipeView? hitView = FindHoveredRecipeView(hudGui, panelRect, cursorPos.Value, canvasCam);
        UpdateRowHighlight(hitView);

        if (hitView == null || !IsViewCraftable(hitView))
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

        CraftExecutionResult result = RecipeCraftExecutor.ExecuteRecipeClick(
            recipe,
            requestedCount,
            onBeforeAnimatedCraft: () => ClosePanelExplicitly(hudGui));
        if (result.CraftedCount <= 0)
        {
            return;
        }

        if (result.AnimationStarted)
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

    private static bool IsRecipesViewVisible(HudGui hudGui)
    {
        RectTransform? availableView = hudGui._availableRecipesView;
        return availableView != null && availableView.gameObject.activeInHierarchy;
    }

    private static Vector2? GetCursorScreenPosition(HudGui hudGui)
    {
        Transform? mouseSprite = hudGui.MouseSprite;
        if (mouseSprite != null && mouseSprite.gameObject.activeInHierarchy)
        {
            Camera? mouseCam = GetCanvasCamera(mouseSprite);
            return RectTransformUtility.WorldToScreenPoint(mouseCam, mouseSprite.position);
        }

        if (_hasVirtualCursorPos)
        {
            return _lastVirtualCursorPos;
        }

        return Mouse.current != null ? Mouse.current.position.ReadValue() : null;
    }

    private static bool IsViewCraftable(CraftingRecipeView? view)
    {
        if (view == null)
        {
            return false;
        }

        if (view.IsCraftable)
        {
            return true;
        }

        return RecipeViewRegistry.TryGetRecipe(view, out CraftingRecipe recipe)
            && RecipeCraftExecutor.CanCraftAtLeastOnce(recipe, LocalPlayer.Inventory);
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

    private static RectTransform? ResolveHintAnchorRect(HudGui hudGui)
    {
        RectTransform? availableView = hudGui._availableRecipesView;
        if (availableView == null)
        {
            return null;
        }

        ScrollRect? scrollRect = availableView.GetComponentInParent<ScrollRect>()
            ?? availableView.GetComponent<ScrollRect>();

        if (scrollRect != null)
        {
            RectTransform? scrollRectTransform = scrollRect.GetComponent<RectTransform>();
            if (scrollRectTransform != null)
            {
                return scrollRectTransform;
            }
        }

        return availableView;
    }

    private static Camera? GetCanvasCamera(Transform? transform)
    {
        if (transform == null)
        {
            return null;
        }

        Canvas? canvas = transform.GetComponentInParent<Canvas>();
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
        Vector2 cursorPos,
        Camera? cam)
    {
        if (!RectTransformUtility.RectangleContainsScreenPoint(panelRect, cursorPos, cam))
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

            if (RectTransformUtility.RectangleContainsScreenPoint(viewRect, cursorPos, cam))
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

        if (view == null || !IsViewCraftable(view))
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

        RectTransform? anchorRect = ResolveHintAnchorRect(hudGui);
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
        _hintObject.transform.SetAsLastSibling();
        _hintObject.SetActive(true);
    }

    private static void CreateHintObject(HudGui hudGui, RectTransform outerRect)
    {
        TextMeshProUGUI? templateLabel = FindTemplateLabel(hudGui);
        if (templateLabel == null)
        {
            return;
        }

        var go = new GameObject("EasyRecipeShortcutHint");
        go.transform.SetParent(outerRect.parent, false);

        var rect = go.AddComponent<RectTransform>();
        rect.anchorMin = outerRect.anchorMin;
        rect.anchorMax = outerRect.anchorMax;
        rect.pivot = new Vector2(outerRect.pivot.x, 1f);
        rect.sizeDelta = new Vector2(Mathf.Max(outerRect.rect.width, 280f), 22f);

        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = templateLabel.font;
        tmp.fontSharedMaterial = templateLabel.fontSharedMaterial;
        tmp.fontSize = 13f;
        tmp.alignment = TextAlignmentOptions.Left;
        tmp.color = new Color(0.92f, 0.94f, 0.88f, 0.92f);
        tmp.raycastTarget = false;

        _hintObject = go;
        _hintText = tmp;
    }

    private static void SyncHintPosition(RectTransform outerRect)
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

        hintRect.anchorMin = outerRect.anchorMin;
        hintRect.anchorMax = outerRect.anchorMax;
        hintRect.sizeDelta = new Vector2(Mathf.Max(outerRect.rect.width, 280f), 22f);

        float bottomEdge = outerRect.anchoredPosition.y - outerRect.rect.height * outerRect.pivot.y;
        Camera? cam = GetCanvasCamera(outerRect);
        Vector2 outerBottomScreen = RectTransformUtility.WorldToScreenPoint(
            cam,
            outerRect.TransformPoint(new Vector3(0f, outerRect.rect.yMin, 0f)));

        bool fitsBelow = outerBottomScreen.y >= 30f;
        if (fitsBelow)
        {
            hintRect.pivot = new Vector2(outerRect.pivot.x, 1f);
            hintRect.anchoredPosition = new Vector2(outerRect.anchoredPosition.x, bottomEdge - 4f);
        }
        else
        {
            hintRect.pivot = new Vector2(outerRect.pivot.x, 0f);
            hintRect.anchoredPosition = new Vector2(outerRect.anchoredPosition.x, bottomEdge + 4f);
        }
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
