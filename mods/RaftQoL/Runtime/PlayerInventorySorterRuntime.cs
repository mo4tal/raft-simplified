using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RaftSimplified.RaftQoL.Configuration;
using RaftSimplified.RaftQoL.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RaftSimplified.RaftQoL.Runtime;

internal static class PlayerInventorySorterRuntime
{
    private readonly struct ChestSortButtonMetrics
    {
        public ChestSortButtonMetrics(
            bool hasPanelMeasurement,
            bool isFromLiveChest,
            float buttonWidth,
            float buttonHeight,
            float rightMargin,
            float topMargin)
        {
            HasPanelMeasurement = hasPanelMeasurement;
            IsFromLiveChest = isFromLiveChest;
            ButtonWidth = buttonWidth;
            ButtonHeight = buttonHeight;
            RightMargin = rightMargin;
            TopMargin = topMargin;
        }

        public bool HasPanelMeasurement { get; }
        public bool IsFromLiveChest { get; }
        public float ButtonWidth { get; }
        public float ButtonHeight { get; }
        public float RightMargin { get; }
        public float TopMargin { get; }
    }

    private static readonly AccessTools.FieldRef<Inventory, GameObject?> SortButtonRef =
        AccessTools.FieldRefAccess<Inventory, GameObject?>("sortButton");

    private static readonly AccessTools.FieldRef<Inventory, GameObject?> DumpButtonRef =
        AccessTools.FieldRefAccess<Inventory, GameObject?>("dumpButton");

    private static readonly string[] CandidateStorageItems =
    {
        "Placeable_Storage_Medium",
        "Placeable_Storage_Large",
        "Placeable_Storage_Small",
    };

    // Paylasilan 0 B/frame inceleme tamponlari (yalnizca envanter acilisi veya ekran degisiminde kullanilir)
    private static readonly Vector3[] CornerScratch = new Vector3[4];
    private static readonly List<Image> ImageScratch = new(48);
    private static readonly List<Text> LegacyTextScratch = new(16);
    private static readonly List<TMP_Text> TmpTextScratch = new(16);
    private static readonly List<Graphic> GraphicScratch = new(16);
    private static readonly List<Component> ComponentScratch = new(16);
    private static readonly List<Transform> TransformScratch = new(16);

    private static GameObject? _attachedSortButton;
    private static Button? _attachedUiButton;
    private static RectTransform? _attachedButtonRect;
    private static RectTransform? _attachedPanelRect;
    private static PlayerInventory? _boundInventory;
    private static Canvas? _boundCanvas;

    private static Vector2 _baseAnchoredPos;
    private static bool _hasBaseAnchoredPos;
    private static bool _pendingPostOpenReposition;
    private static bool _hasMeasuredLiveChest;

    private static ChestSortButtonMetrics _chestMetrics = new(
        hasPanelMeasurement: false,
        isFromLiveChest: false,
        buttonWidth: InventoryHeaderLayoutMath.DefaultButtonSize,
        buttonHeight: InventoryHeaderLayoutMath.DefaultButtonSize,
        rightMargin: 10f,
        topMargin: 8f);

    private static int _lastSyncScreenW = -1;
    private static int _lastSyncScreenH = -1;
    private static float _lastSyncCanvasScale = -1f;
    private static float _lastSyncPanelW = -1f;
    private static float _lastSyncPanelH = -1f;
    private static bool _hiddenByOverlay;
    private static bool _seaChartProbeDone;
    private static Func<bool>? _seaChartModalOpenFn;

    // Prosedurel fallback [↓≡] kare dugme varliklari (kapanista ReleaseAssets() ile temizlenir)
    private static Texture2D? _fallbackButtonTex;
    private static Sprite? _fallbackButtonSprite;
    private static Texture2D? _fallbackIconTex;
    private static Sprite? _fallbackIconSprite;

    public static void EnsureSortButtonAttached(PlayerInventory? playerInventory, bool forceReposition = false)
    {
        if (playerInventory == null)
        {
            return;
        }

        CachedSortRuntimeOptions opts = Plugin.Settings.SortRuntimeOptions;
        bool shouldShow = opts.Enabled && opts.EnableSortButton;
        if (!shouldShow)
        {
            SetAttachedButtonEnabledOnInventory(playerInventory, enabled: false);
            return;
        }

        if (_attachedSortButton != null && ReferenceEquals(_boundInventory, playerInventory))
        {
            SetAttachedButtonEnabledOnInventory(playerInventory, enabled: true);
            if (forceReposition)
            {
                _pendingPostOpenReposition = true;
                RepositionButtonOnPanel(playerInventory, forceLayoutUpdate: true);
            }
            else
            {
                ApplyConfiguredButtonOffset();
            }

            return;
        }

        // Eski envanter örneğinden kalan bir buton varsa dinleyicilerini sızıntısız temizle
        CleanupButtonListeners();
        if (_attachedSortButton != null)
        {
            UnityEngine.Object.Destroy(_attachedSortButton);
            _attachedSortButton = null;
            _attachedButtonRect = null;
            _attachedPanelRect = null;
        }

        if (playerInventory.gameObject.activeInHierarchy)
        {
            Canvas.ForceUpdateCanvases();
        }

        RectTransform inventoryRootRect = playerInventory.GetComponent<RectTransform>() ?? (RectTransform)playerInventory.transform;
        RectTransform visualPanelRect = ResolveMainInventoryPanelRect(playerInventory);
        RectTransform buttonHostRect = ResolveInteractiveButtonHostRect(inventoryRootRect, visualPanelRect);

        GameObject? templateBtn = TryFindVanillaChestSortButtonPrefab(out ChestSortButtonMetrics metrics);
        _chestMetrics = metrics;
        _hasMeasuredLiveChest = metrics.IsFromLiveChest;

        GameObject createdBtn;
        bool clonedFromTemplate = templateBtn != null;
        if (templateBtn != null)
        {
            createdBtn = UnityEngine.Object.Instantiate(templateBtn, buttonHostRect, worldPositionStays: false);
            createdBtn.name = "RaftSimplified_PlayerSortButton";

            RectTransform? rt = createdBtn.GetComponent<RectTransform>();
            if (rt == null)
            {
                rt = createdBtn.AddComponent<RectTransform>();
            }

            rt.localRotation = Quaternion.identity;
            _attachedButtonRect = rt;
            _attachedPanelRect = visualPanelRect;
        }
        else
        {
            createdBtn = BuildFallbackVanillaStyledSortButton(buttonHostRect, visualPanelRect);
        }

        Button? uiButton = createdBtn.GetComponent<Button>() ?? createdBtn.GetComponentInChildren<Button>(true);
        if (uiButton == null)
        {
            uiButton = createdBtn.AddComponent<Button>();
        }

        if (clonedFromTemplate)
        {
            NormalizeClonedSortButtonHierarchy(createdBtn, uiButton, buttonHostRect.gameObject.layer);
        }

        EnsureSortButtonInteractable(createdBtn, uiButton);

        // Sandık prefab'ından gelen kalıcı (m_PersistentCalls) Sort() bağlantısını tamamen sıfırla;
        // böylece PlayerInventory.Clear() ASLA tetiklenmez ve ekipmanlar %100 korunur!
        uiButton.onClick.RemoveAllListeners();
        uiButton.onClick = new Button.ButtonClickedEvent();
        PlayerInventory captured = playerInventory;
        uiButton.onClick.AddListener(() => ExecuteSafePlayerSort(captured));

        _attachedSortButton = createdBtn;
        _attachedUiButton = uiButton;
        _boundInventory = playerInventory;
        _boundCanvas = ResolveGoverningCanvas(buttonHostRect) ?? playerInventory.GetComponentInParent<Canvas>();

        RepositionButtonOnPanel(playerInventory, forceLayoutUpdate: playerInventory.gameObject.activeInHierarchy);
        _pendingPostOpenSyncFlagIfNeeded(playerInventory);
        SetAttachedButtonEnabledOnInventory(playerInventory, enabled: true);

        Plugin.Log.LogInfo(
            $"Oyuncu envanteri Sırala (Sort) butonu '{buttonHostRect.name}' raycaster tuvaline eklendi " +
            $"(ölçümPanel='{visualPanelRect.name}', kaynak={(templateBtn != null ? "VanillaSandikPrefab" : "ProsedurelKareIkon")}, " +
            $"konum=({_baseAnchoredPos.x:0.#}, {_baseAnchoredPos.y:0.#})).");
    }

    public static void OnInventoryOpenedOrResized(PlayerInventory? playerInventory)
    {
        if (playerInventory == null)
        {
            return;
        }

        EnsureSortButtonAttached(playerInventory, forceReposition: true);
    }

    public static void SyncLayoutIfScreenOrPanelChanged(PlayerInventory? playerInventory)
    {
        if (playerInventory == null ||
            _attachedSortButton == null ||
            _attachedButtonRect == null ||
            !ReferenceEquals(_boundInventory, playerInventory))
        {
            return;
        }

        CachedSortRuntimeOptions opts = Plugin.Settings.SortRuntimeOptions;
        if (!opts.Enabled || !opts.EnableSortButton)
        {
            return;
        }

        bool blocked = IsUiOverlayBlockingSort();
        if (blocked != _hiddenByOverlay)
        {
            _hiddenByOverlay = blocked;
            SetAttachedButtonEnabledOnInventory(playerInventory, enabled: !blocked);
        }

        if (blocked)
        {
            return;
        }

        float canvasScale = ResolveCanvasScaleFactor(playerInventory);
        float panelW = _attachedPanelRect != null ? _attachedPanelRect.rect.width : 0f;
        float panelH = _attachedPanelRect != null ? _attachedPanelRect.rect.height : 0f;

        bool changed = _pendingPostOpenReposition ||
                       Screen.width != _lastSyncScreenW ||
                       Screen.height != _lastSyncScreenH ||
                       Mathf.Abs(canvasScale - _lastSyncCanvasScale) > 0.002f ||
                       Mathf.Abs(panelW - _lastSyncPanelW) > 0.5f ||
                       Mathf.Abs(panelH - _lastSyncPanelH) > 0.5f;

        if (!changed)
        {
            return;
        }

        _pendingPostOpenReposition = false;
        RepositionButtonOnPanel(playerInventory, forceLayoutUpdate: false);
    }

    public static void RefreshLiveButtonState()
    {
        PlayerInventory? inv = _boundInventory != null ? _boundInventory : ComponentManager<PlayerInventory>.Value;
        if (inv == null)
        {
            return;
        }

        CachedSortRuntimeOptions opts = Plugin.Settings.SortRuntimeOptions;
        bool shouldShow = opts.Enabled && opts.EnableSortButton;
        if (!shouldShow)
        {
            SetAttachedButtonEnabledOnInventory(inv, enabled: false);
            return;
        }

        if (_attachedSortButton != null && ReferenceEquals(_boundInventory, inv))
        {
            SetAttachedButtonEnabledOnInventory(inv, enabled: true);
            RepositionButtonOnPanel(inv, forceLayoutUpdate: inv.gameObject.activeInHierarchy);
        }
        else
        {
            EnsureSortButtonAttached(inv, forceReposition: true);
        }
    }

    public static void ResetSceneState()
    {
        if (_boundInventory != null && SortButtonRef(_boundInventory) == _attachedSortButton)
        {
            SortButtonRef(_boundInventory) = null;
        }

        CleanupButtonListeners();
        _attachedSortButton = null;
        _attachedButtonRect = null;
        _attachedPanelRect = null;
        _boundInventory = null;
        _boundCanvas = null;
        _hasBaseAnchoredPos = false;
        _pendingPostOpenReposition = false;
        _hasMeasuredLiveChest = false;
        _lastSyncScreenW = -1;
        _lastSyncScreenH = -1;
        _lastSyncCanvasScale = -1f;
        _lastSyncPanelW = -1f;
        _lastSyncPanelH = -1f;
        _hiddenByOverlay = false;
    }

    internal static bool IsUiOverlayBlockingSort()
    {
        if (Dialogue_UI.IsShowingDialogue)
        {
            return true;
        }

        if (!_seaChartProbeDone && Raft_Network.WorldHasBeenRecieved)
        {
            _seaChartProbeDone = true;
            try
            {
                Type? seaChartType = AccessTools.TypeByName("RaftSimplified.SeaChart.Runtime.SeaChartHudAndModalController");
                MethodInfo? getter = seaChartType?.GetProperty(
                    "IsMapModalOpen",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                    ?.GetGetMethod(nonPublic: true);
                if (getter != null)
                {
                    _seaChartModalOpenFn = Delegate.CreateDelegate(
                        typeof(Func<bool>),
                        getter,
                        throwOnBindFailure: false) as Func<bool>;
                }
            }
            catch
            {
                _seaChartModalOpenFn = null;
            }
        }

        return _seaChartModalOpenFn != null && _seaChartModalOpenFn();
    }

    public static void ReleaseAssets()
    {
        DestroySpriteAndTexture(ref _fallbackButtonSprite, ref _fallbackButtonTex);
        DestroySpriteAndTexture(ref _fallbackIconSprite, ref _fallbackIconTex);
    }

    public static void ExecuteSafePlayerSort(PlayerInventory? playerInventory)
    {
        try
        {
            if (playerInventory == null || playerInventory.allSlots == null || playerInventory.allSlots.Count == 0)
            {
                return;
            }

            // Sürüklenen eşya varsa önce sıfırla ki yuva karışmasın
            Inventory.fromSlot = null;
            Inventory.hoverSlot = null;
            playerInventory.ResetMoveSlots();
            try
            {
                playerInventory.SetItemDescription(null);
            }
            catch
            {
            }

            int slotCount = playerInventory.allSlots.Count;
            var snapshots = new List<SortableSlotSnapshot>(slotCount);

            for (int i = 0; i < slotCount; i++)
            {
                Slot slot = playerInventory.allSlots[i];
                if (slot == null)
                {
                    continue;
                }

                bool isHotbar = slot.slotType == SlotType.Hotbar || i < playerInventory.hotslotCount;
                bool isActive = slot.active && slot.gameObject != null && slot.gameObject.activeSelf;

                SortableItemPayload? payload = null;
                if (slot.HasValidItemInstance() && slot.itemInstance != null && slot.itemInstance.baseItem != null)
                {
                    ItemInstance inst = slot.itemInstance;
                    Item_Base baseItem = inst.baseItem;
                    int liveStackSize = baseItem.settings_Inventory != null
                        ? Math.Max(1, baseItem.settings_Inventory.StackSize)
                        : (inst.settings_Inventory != null ? Math.Max(1, inst.settings_Inventory.StackSize) : 1);
                    string dispName = baseItem.settings_Inventory != null && !string.IsNullOrEmpty(baseItem.settings_Inventory.DisplayName)
                        ? baseItem.settings_Inventory.DisplayName
                        : baseItem.UniqueName;

                    payload = new SortableItemPayload(
                        uniqueIndex: baseItem.UniqueIndex,
                        uniqueName: baseItem.UniqueName,
                        displayName: dispName,
                        category: ClassifyItem(baseItem),
                        amount: inst.Amount,
                        maxStackSize: liveStackSize,
                        uses: inst.Uses,
                        baseMaxUses: Math.Max(1, inst.BaseItemMaxUses),
                        exclusiveString: inst.exclusiveString,
                        originalTag: inst.Clone());
                }

                snapshots.Add(new SortableSlotSnapshot(i, isHotbar, isActive, payload));
            }

            InventorySortPlan plan = InventorySortEngine.ComputePlayerInventorySortPlan(
                snapshots,
                includeHotbarInFullSort: Plugin.Settings.IncludeHotbarInFullSort.Value,
                topUpExistingHotbarStacks: Plugin.Settings.TopUpHotbarStacksOnSort.Value);

            if (!plan.Succeeded)
            {
                Plugin.Log.LogWarning($"Envanter sıralama güvenlik kilidi devreye girdi: {plan.FailureReason}");
                return;
            }

            if (!plan.ChangedAnySlot)
            {
                Plugin.Log.LogDebug(
                    $"Oyuncu envanteri zaten sıralı: birleştirilenYığın={plan.MergedStackCount}, sıralananYuva={plan.SortedItemSlotCount}.");
                SoundManager? smNoChange = ComponentManager<SoundManager>.Value;
                smNoChange?.PlayUI_MoveItem();
                return;
            }

            foreach (KeyValuePair<int, SortableItemPayload?> kv in plan.UpdatedSlotsByIndex)
            {
                int idx = kv.Key;
                if (idx < 0 || idx >= playerInventory.allSlots.Count)
                {
                    continue;
                }

                Slot targetSlot = playerInventory.allSlots[idx];
                if (targetSlot == null)
                {
                    continue;
                }

                SortableItemPayload? next = kv.Value;
                if (next == null || next.Amount <= 0)
                {
                    targetSlot.SetItem(null);
                    continue;
                }

                if (!next.CanMergeStacks && next.OriginalTag is ItemInstance exactClone)
                {
                    targetSlot.SetItem(exactClone.Clone());
                }
                else
                {
                    Item_Base? resolved = ItemManager.GetItemByIndex(next.UniqueIndex) ??
                                          ItemManager.GetItemByName(next.UniqueName);
                    if (resolved != null)
                    {
                        var freshInstance = new ItemInstance(resolved, next.Amount, resolved.MaxUses, next.ExclusiveString);
                        targetSlot.SetItem(freshInstance);
                    }
                }
            }

            if (playerInventory.hotbar != null)
            {
                playerInventory.hotbar.ReselectCurrentSlot();
            }

            SoundManager? soundManager = ComponentManager<SoundManager>.Value;
            soundManager?.PlayUI_MoveItem();

            Plugin.Log.LogDebug(
                $"Oyuncu envanteri sıralandı: birleştirilenYığın={plan.MergedStackCount}, sıralananYuva={plan.SortedItemSlotCount}.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Oyuncu envanteri sıralanırken beklenmeyen hata: {ex}");
        }
    }

    private static void _pendingPostOpenSyncFlagIfNeeded(PlayerInventory inv)
    {
        if (!inv.gameObject.activeInHierarchy)
        {
            _pendingPostOpenReposition = true;
        }
    }

    private static void RepositionButtonOnPanel(PlayerInventory playerInventory, bool forceLayoutUpdate)
    {
        if (_attachedSortButton == null || _attachedButtonRect == null)
        {
            return;
        }

        if (forceLayoutUpdate && playerInventory.gameObject.activeInHierarchy)
        {
            Canvas.ForceUpdateCanvases();
        }

        // İlk yakalama prefab üzerinden olduysa ve sahnede canlı bir sandık oluştuysa hassas ölçümü yükselt
        if (!_hasMeasuredLiveChest && StorageManager.allStorages != null && StorageManager.allStorages.Count > 0)
        {
            TryMeasureLiveChestSortButton(out ChestSortButtonMetrics liveMetrics);
            if (liveMetrics.IsFromLiveChest && liveMetrics.HasPanelMeasurement)
            {
                _chestMetrics = liveMetrics;
                _hasMeasuredLiveChest = true;
            }
        }

        RectTransform inventoryRootRect = playerInventory.GetComponent<RectTransform>() ?? (RectTransform)playerInventory.transform;
        RectTransform visualPanelRect = ResolveMainInventoryPanelRect(playerInventory);
        RectTransform buttonHostRect = ResolveInteractiveButtonHostRect(inventoryRootRect, visualPanelRect);

        if (!ReferenceEquals(_attachedSortButton.transform.parent, buttonHostRect))
        {
            _attachedSortButton.transform.SetParent(buttonHostRect, worldPositionStays: false);
        }

        _attachedSortButton.transform.SetAsLastSibling();
        _attachedPanelRect = visualPanelRect;

        RectTransform rt = _attachedButtonRect;
        float scaleX = Mathf.Abs(rt.localScale.x) > 0.1f ? Mathf.Abs(rt.localScale.x) : 1f;
        float scaleY = Mathf.Abs(rt.localScale.y) > 0.1f ? Mathf.Abs(rt.localScale.y) : 1f;

        float rawBtnW = _chestMetrics.ButtonWidth;
        float rawBtnH = _chestMetrics.ButtonHeight;
        if (rt.rect.width > 8f && rt.rect.height > 8f)
        {
            rawBtnW = Mathf.Clamp(rt.rect.width * scaleX, InventoryHeaderLayoutMath.MinButtonSize, InventoryHeaderLayoutMath.MaxButtonSize);
            rawBtnH = Mathf.Clamp(rt.rect.height * scaleY, InventoryHeaderLayoutMath.MinButtonSize, InventoryHeaderLayoutMath.MaxButtonSize);
        }

        // Görsel BrownBackground panelinin sınırlarını, butonun gerçek konak (raycaster'lı) uzayına dönüştür.
        // Böylece BrownBackground alt Canvas'ının GraphicRaycaster eksikliğini atlar, tüm tıklamalar işler.
        HeaderRectBounds hostBounds = GetLocalRectBounds(buttonHostRect);
        HeaderRectBounds panelBounds = TryGetRectBoundsInSpace(visualPanelRect, buttonHostRect, out HeaderRectBounds measuredPanelBounds)
            ? measuredPanelBounds
            : hostBounds;

        bool hasGridTop = TryMeasureSlotGridTopInSpace(playerInventory, buttonHostRect, out float slotGridTopY);
        bool hasTitle = TryMeasureTitleBoundsInSpace(
            visualPanelRect,
            buttonHostRect,
            hasGridTop ? slotGridTopY : panelBounds.MaxY - 48f,
            out float titleRightX,
            out float titleMinY,
            out float titleMaxY);

        var layoutInput = new InventoryHeaderLayoutInput(
            panelBounds: panelBounds,
            buttonWidth: rawBtnW,
            buttonHeight: rawBtnH,
            hasTitleBounds: hasTitle,
            titleRightX: titleRightX,
            titleMinY: titleMinY,
            titleMaxY: titleMaxY,
            hasSlotGridTopY: hasGridTop,
            slotGridTopY: slotGridTopY,
            desiredRightMargin: _chestMetrics.RightMargin,
            desiredTopMargin: _chestMetrics.TopMargin,
            hasMeasuredChestMargins: _chestMetrics.HasPanelMeasurement,
            minEdgeMargin: 6f,
            titleGap: 8f,
            slotGridGap: 4f);

        InventoryHeaderLayoutResult layout = InventoryHeaderLayoutMath.ComputeTopRightAnchoredPosition(in layoutInput);

        rt.anchorMin = Vector2.one;
        rt.anchorMax = Vector2.one;
        rt.pivot = Vector2.one;
        rt.sizeDelta = new Vector2(
            layout.ResolvedButtonWidth / scaleX,
            layout.ResolvedButtonHeight / scaleY);
        rt.localRotation = Quaternion.identity;

        // anchorMin/Max = (1,1) ebeveyn (buttonHostRect) sağ-üstüne göredir; panelBounds ile farkı uygula.
        float hostRelativeAnchoredX = (panelBounds.MaxX + layout.AnchoredPositionX) - hostBounds.MaxX;
        float hostRelativeAnchoredY = (panelBounds.MaxY + layout.AnchoredPositionY) - hostBounds.MaxY;
        _baseAnchoredPos = new Vector2(hostRelativeAnchoredX, hostRelativeAnchoredY);
        _hasBaseAnchoredPos = true;
        ApplyConfiguredButtonOffset();

        if (_attachedUiButton != null)
        {
            EnsureSortButtonInteractable(_attachedSortButton, _attachedUiButton);
        }

        _lastSyncScreenW = Screen.width;
        _lastSyncScreenH = Screen.height;
        _lastSyncCanvasScale = ResolveCanvasScaleFactor(playerInventory);
        _lastSyncPanelW = visualPanelRect.rect.width;
        _lastSyncPanelH = visualPanelRect.rect.height;
    }

    private static RectTransform ResolveInteractiveButtonHostRect(RectTransform inventoryRootRect, RectTransform visualPanelRect)
    {
        if (ReferenceEquals(visualPanelRect, inventoryRootRect))
        {
            return inventoryRootRect;
        }

        // Eğer aday görsel panel (örn. Inventory_Player/SlotParent/BrownBackground/Image) ile
        // envanter kökü arasında GraphicRaycaster'sız bir alt Canvas (BrownBackground) varsa
        // butonu asla o alt Canvas'ın içine koyma; doğrudan raycaster'lı Inventory_Player altında tut!
        return HasActiveGraphicRaycasterForCanvasBoundary(visualPanelRect, inventoryRootRect)
            ? visualPanelRect
            : inventoryRootRect;
    }

    private static bool HasActiveGraphicRaycasterForCanvasBoundary(Transform candidate, Transform stopAtAncestor)
    {
        Transform? curr = candidate;
        while (curr != null)
        {
            Canvas? subCanvas = curr.GetComponent<Canvas>();
            if (subCanvas != null)
            {
                GraphicRaycaster? raycaster = curr.GetComponent<GraphicRaycaster>();
                return raycaster != null && raycaster.enabled;
            }

            if (ReferenceEquals(curr, stopAtAncestor))
            {
                break;
            }

            curr = curr.parent;
        }

        Canvas? nearest = ResolveGoverningCanvas(candidate);
        if (nearest == null)
        {
            return false;
        }

        GraphicRaycaster? nearestRaycaster = nearest.GetComponent<GraphicRaycaster>();
        return nearestRaycaster != null && nearestRaycaster.enabled;
    }

    private static Canvas? ResolveGoverningCanvas(Transform target)
    {
        Transform? curr = target;
        while (curr != null)
        {
            Canvas? canvas = curr.GetComponent<Canvas>();
            if (canvas != null && canvas.enabled)
            {
                return canvas;
            }

            curr = curr.parent;
        }

        return null;
    }

    private static void NormalizeClonedSortButtonHierarchy(GameObject createdBtn, Button uiButton, int targetLayer)
    {
        Transform buttonRootTransform = uiButton.transform;

        TransformScratch.Clear();
        createdBtn.GetComponentsInChildren(includeInactive: true, TransformScratch);

        for (int i = 0; i < TransformScratch.Count; i++)
        {
            Transform t = TransformScratch[i];
            if (t == null)
            {
                continue;
            }

            t.gameObject.layer = targetLayer;

            if (ReferenceEquals(t, buttonRootTransform))
            {
                continue;
            }

            // Alt nesnelerdeki ButtonSound/EventTrigger/UiMagnet/Button/Selectable veya işaretçi yakalayıcıları temizle;
            // böylece hiçbir alt nesne IPointerDownHandler/IPointerClickHandler akışını üst Button'dan çalamaz.
            ComponentScratch.Clear();
            t.gameObject.GetComponents(ComponentScratch);
            for (int c = 0; c < ComponentScratch.Count; c++)
            {
                Component comp = ComponentScratch[c];
                if (comp == null || comp is Transform)
                {
                    continue;
                }

                bool shouldStrip =
                    SortButtonHierarchyPolicy.ShouldStripChildPointerInterceptor(
                        isButtonRootObject: false,
                        comp.GetType().Name) ||
                    comp is IPointerDownHandler ||
                    comp is IPointerClickHandler ||
                    comp is IPointerUpHandler ||
                    comp is Selectable;

                if (!shouldStrip)
                {
                    continue;
                }

                if (comp is Behaviour behaviour)
                {
                    behaviour.enabled = false;
                }

                UnityEngine.Object.Destroy(comp);
            }

            ComponentScratch.Clear();

            // Cloned "highlight" child has fixed pixel anchor=(0,0) in vanilla Storage_Small prefab;
            // normalize it to stretch cleanly across any pivot/sizeDelta.
            if (t is RectTransform childRt &&
                t.gameObject.name.IndexOf("highlight", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                childRt.anchorMin = Vector2.zero;
                childRt.anchorMax = Vector2.one;
                childRt.pivot = new Vector2(0.5f, 0.5f);
                childRt.offsetMin = Vector2.zero;
                childRt.offsetMax = Vector2.zero;
                childRt.localScale = Vector3.one;
                childRt.localRotation = Quaternion.identity;
            }
        }

        TransformScratch.Clear();
    }

    private static void EnsureSortButtonInteractable(GameObject createdBtn, Button uiButton)
    {
        uiButton.enabled = true;
        uiButton.interactable = true;
        uiButton.navigation = new Navigation { mode = Navigation.Mode.None };

        CanvasGroup? group = createdBtn.GetComponent<CanvasGroup>();
        if (group != null)
        {
            group.interactable = true;
            group.blocksRaycasts = true;
            if (group.alpha < 0.05f)
            {
                group.alpha = 1f;
            }
        }

        Image? rootImg = uiButton.gameObject.GetComponent<Image>();
        if (rootImg == null)
        {
            rootImg = uiButton.gameObject.AddComponent<Image>();
            rootImg.color = new Color(1f, 1f, 1f, 0f);
        }

        rootImg.enabled = true;
        rootImg.raycastTarget = true;

        GraphicScratch.Clear();
        createdBtn.GetComponentsInChildren(includeInactive: true, GraphicScratch);
        for (int i = 0; i < GraphicScratch.Count; i++)
        {
            Graphic g = GraphicScratch[i];
            if (g == null)
            {
                continue;
            }

            bool isButtonRoot = ReferenceEquals(g.gameObject, uiButton.gameObject);
            bool isTargetGraphic = ReferenceEquals(g, uiButton.targetGraphic);
            bool enableRaycast = SortButtonHierarchyPolicy.ShouldEnableGraphicRaycastTarget(
                isButtonRootObject: isButtonRoot,
                isButtonTargetGraphic: isTargetGraphic);

            if (enableRaycast)
            {
                g.enabled = true;
                g.raycastTarget = true;
            }
            else
            {
                g.raycastTarget = false;
            }
        }

        GraphicScratch.Clear();
    }

    private static RectTransform ResolveMainInventoryPanelRect(Inventory inventory)
    {
        RectTransform rootRt = inventory.GetComponent<RectTransform>() ?? (RectTransform)inventory.transform;
        if (inventory.gridLayoutGroup == null)
        {
            return rootRt;
        }

        if (!TryGetSlotGridBoundsInSpace(inventory, inventory.transform, out HeaderRectBounds gridBounds))
        {
            return inventory.gridLayoutGroup.transform.parent as RectTransform ?? rootRt;
        }

        // Hariç tutulacak alanları (ekipman ve eşya açıklama kutuları) referans uzayına taşı
        bool hasEquipPoint = TryGetEquipmentReferencePoint(inventory, inventory.transform, out Vector2 equipPoint);
        bool hasDescPoint = TryGetDescriptionReferencePoint(inventory, inventory.transform, out Vector2 descPoint);

        ImageScratch.Clear();
        inventory.GetComponentsInChildren(includeInactive: true, ImageScratch);

        RectTransform? bestPanel = null;
        float bestScore = float.NegativeInfinity;

        for (int i = 0; i < ImageScratch.Count; i++)
        {
            Image img = ImageScratch[i];
            if (img == null || !img.enabled || img.color.a <= 0.05f || img.type == Image.Type.Filled)
            {
                continue;
            }

            if (IsExcludedInventoryGraphic(inventory, img))
            {
                continue;
            }

            RectTransform candRt = img.rectTransform;
            if (candRt == null || !TryGetRectBoundsInSpace(candRt, inventory.transform, out HeaderRectBounds candBounds))
            {
                continue;
            }

            // Aday panel ana yuva ızgarasını gerçekçi toleransla çevrelemeli
            if (candBounds.Width < gridBounds.Width - 6f ||
                candBounds.Height < gridBounds.Height + 12f ||
                candBounds.MinX > gridBounds.MinX + 8f ||
                candBounds.MaxX < gridBounds.MaxX - 8f ||
                candBounds.MinY > gridBounds.MinY + 8f ||
                candBounds.MaxY < gridBounds.MaxY + 14f)
            {
                continue;
            }

            // Çok büyük tam ekran veya tüm UI sarmalayıcılarını ele
            if (candBounds.Width > gridBounds.Width * 2.8f || candBounds.Height > gridBounds.Height * 2.6f)
            {
                continue;
            }

            float area = candBounds.Width * candBounds.Height;
            float score = -area * 0.001f;

            // Başlık şeridi yüksekliği makul (20..96px) olan panellere öncelik ver
            float headerHeight = candBounds.MaxY - gridBounds.MaxY;
            if (headerHeight >= 22f && headerHeight <= 96f)
            {
                score += 600f;
            }

            // Ekipman veya eşya açıklama panellerini de yutan dış kapsayıcıları cezalandır
            if (hasEquipPoint && ContainsPoint(in candBounds, equipPoint))
            {
                score -= 2000f;
            }

            if (hasDescPoint && ContainsPoint(in candBounds, descPoint))
            {
                score -= 2000f;
            }

            // Panel içinde grid üstünde başlık metni varsa güçlü bonus
            if (HasHeaderTextInsidePanel(candRt, gridBounds.MaxY, inventory.transform))
            {
                score += 900f;
            }

            if (img.type == Image.Type.Sliced)
            {
                score += 120f;
            }

            string objName = img.gameObject.name;
            if (objName.IndexOf("Background", StringComparison.OrdinalIgnoreCase) >= 0 ||
                objName.IndexOf("Panel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                objName.IndexOf("Back", StringComparison.OrdinalIgnoreCase) >= 0 ||
                objName.IndexOf("Inventory", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                score += 180f;
            }

            if (score > bestScore)
            {
                bestScore = score;
                bestPanel = candRt;
            }
        }

        ImageScratch.Clear();

        if (bestPanel != null)
        {
            return bestPanel;
        }

        return inventory.gridLayoutGroup.transform.parent as RectTransform ??
               inventory.gridLayoutGroup.GetComponent<RectTransform>() ??
               rootRt;
    }

    private static bool IsExcludedInventoryGraphic(Inventory inventory, Image img)
    {
        if (ReferenceEquals(img, inventory.hooverImage) || ReferenceEquals(img, inventory.draggingImage))
        {
            return true;
        }

        Transform t = img.transform;
        if (inventory.hoverTransform != null && (t == inventory.hoverTransform || t.IsChildOf(inventory.hoverTransform)))
        {
            return true;
        }

        if (inventory.darkenedTransform != null && (t == inventory.darkenedTransform || t.IsChildOf(inventory.darkenedTransform)))
        {
            return true;
        }

        if (_attachedSortButton != null && (t == _attachedSortButton.transform || t.IsChildOf(_attachedSortButton.transform)))
        {
            return true;
        }

        if (inventory is PlayerInventory pi && ReferenceEquals(img, pi.itemImage))
        {
            return true;
        }

        if (img.GetComponentInParent<Slot>(true) != null ||
            img.GetComponentInParent<Slot_Equip>(true) != null ||
            img.GetComponentInParent<Hotbar>(true) != null)
        {
            return true;
        }

        if (img.GetComponent<Button>() != null || img.GetComponentInParent<Button>(true) != null)
        {
            return true;
        }

        return false;
    }

    private static bool TryGetSlotGridBoundsInSpace(Inventory inventory, Transform space, out HeaderRectBounds bounds)
    {
        Transform? gridT = inventory.gridLayoutGroup != null ? inventory.gridLayoutGroup.transform : null;
        float minX = float.PositiveInfinity;
        float minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float maxY = float.NegativeInfinity;
        int validCount = 0;

        if (inventory.allSlots != null)
        {
            for (int i = 0; i < inventory.allSlots.Count; i++)
            {
                Slot slot = inventory.allSlots[i];
                if (slot == null ||
                    slot.slotType == SlotType.Hotbar ||
                    slot.slotType == SlotType.Equipment)
                {
                    continue;
                }

                if (gridT != null && !slot.transform.IsChildOf(gridT))
                {
                    continue;
                }

                // En azından ana envanter (Normal) yuvalarını her zaman kapsa; sırt çantası aktifse onu da kapsa
                if (!slot.gameObject.activeSelf && slot.slotType == SlotType.Backpack)
                {
                    continue;
                }

                RectTransform? slotRt = slot.rectTransform != null ? slot.rectTransform : slot.GetComponent<RectTransform>();
                if (slotRt == null || !TryGetRectBoundsInSpace(slotRt, space, out HeaderRectBounds sb))
                {
                    continue;
                }

                minX = Math.Min(minX, sb.MinX);
                minY = Math.Min(minY, sb.MinY);
                maxX = Math.Max(maxX, sb.MaxX);
                maxY = Math.Max(maxY, sb.MaxY);
                validCount++;
            }
        }

        if (validCount > 0)
        {
            bounds = new HeaderRectBounds(minX, minY, maxX, maxY);
            if (bounds.IsValid)
            {
                return true;
            }
        }

        RectTransform? gridRt = inventory.gridLayoutGroup != null ? inventory.gridLayoutGroup.GetComponent<RectTransform>() : null;
        if (gridRt != null && TryGetRectBoundsInSpace(gridRt, space, out bounds))
        {
            return true;
        }

        bounds = default;
        return false;
    }

    private static bool TryMeasureSlotGridTopInSpace(PlayerInventory playerInventory, Transform space, out float slotGridTopY)
    {
        if (TryGetSlotGridBoundsInSpace(playerInventory, space, out HeaderRectBounds gridBounds))
        {
            slotGridTopY = gridBounds.MaxY;
            return true;
        }

        slotGridTopY = 0f;
        return false;
    }

    private static bool TryMeasureTitleBoundsInSpace(
        RectTransform searchRoot,
        Transform measurementSpace,
        float minHeaderY,
        out float titleRightX,
        out float titleMinY,
        out float titleMaxY)
    {
        titleRightX = 0f;
        titleMinY = 0f;
        titleMaxY = 0f;

        bool found = false;
        float bestAreaOrTop = float.NegativeInfinity;

        LegacyTextScratch.Clear();
        searchRoot.GetComponentsInChildren(includeInactive: true, LegacyTextScratch);
        for (int i = 0; i < LegacyTextScratch.Count; i++)
        {
            Text txt = LegacyTextScratch[i];
            if (txt == null ||
                string.IsNullOrWhiteSpace(txt.text) ||
                IsExcludedLabelTransform(txt.transform))
            {
                continue;
            }

            if (!TryGetRectBoundsInSpace(txt.rectTransform, measurementSpace, out HeaderRectBounds b))
            {
                continue;
            }

            float centerY = (b.MinY + b.MaxY) * 0.5f;
            if (centerY < minHeaderY - 4f)
            {
                continue;
            }

            float renderedRight = ResolveRenderedTextRightX(
                in b,
                txt.preferredWidth,
                IsCenterAligned(txt.alignment),
                IsRightAligned(txt.alignment));

            if (b.MaxY > bestAreaOrTop)
            {
                bestAreaOrTop = b.MaxY;
                titleRightX = renderedRight;
                titleMinY = b.MinY;
                titleMaxY = b.MaxY;
                found = true;
            }
        }

        LegacyTextScratch.Clear();

        TmpTextScratch.Clear();
        searchRoot.GetComponentsInChildren(includeInactive: true, TmpTextScratch);
        for (int i = 0; i < TmpTextScratch.Count; i++)
        {
            TMP_Text tmp = TmpTextScratch[i];
            if (tmp == null ||
                string.IsNullOrWhiteSpace(tmp.text) ||
                IsExcludedLabelTransform(tmp.transform))
            {
                continue;
            }

            if (!TryGetRectBoundsInSpace(tmp.rectTransform, measurementSpace, out HeaderRectBounds b))
            {
                continue;
            }

            float centerY = (b.MinY + b.MaxY) * 0.5f;
            if (centerY < minHeaderY - 4f)
            {
                continue;
            }

            float prefW = tmp.preferredWidth;
            bool isCenter = (tmp.alignment & TextAlignmentOptions.Center) == TextAlignmentOptions.Center;
            bool isRight = (tmp.alignment & TextAlignmentOptions.Right) == TextAlignmentOptions.Right;
            float renderedRight = ResolveRenderedTextRightX(in b, prefW, isCenter, isRight);

            if (b.MaxY > bestAreaOrTop)
            {
                bestAreaOrTop = b.MaxY;
                titleRightX = renderedRight;
                titleMinY = b.MinY;
                titleMaxY = b.MaxY;
                found = true;
            }
        }

        TmpTextScratch.Clear();
        return found;
    }

    private static float ResolveRenderedTextRightX(in HeaderRectBounds box, float preferredWidth, bool isCenter, bool isRight)
    {
        float clampedPref = float.IsNaN(preferredWidth) || float.IsInfinity(preferredWidth)
            ? box.Width
            : Math.Clamp(preferredWidth, 16f, box.Width);

        if (isRight)
        {
            return box.MaxX;
        }

        if (isCenter)
        {
            float centerX = (box.MinX + box.MaxX) * 0.5f;
            return Math.Min(box.MaxX, centerX + (clampedPref * 0.5f));
        }

        return Math.Min(box.MaxX, box.MinX + clampedPref);
    }

    private static bool IsCenterAligned(TextAnchor anchor) =>
        anchor == TextAnchor.UpperCenter || anchor == TextAnchor.MiddleCenter || anchor == TextAnchor.LowerCenter;

    private static bool IsRightAligned(TextAnchor anchor) =>
        anchor == TextAnchor.UpperRight || anchor == TextAnchor.MiddleRight || anchor == TextAnchor.LowerRight;

    private static bool IsExcludedLabelTransform(Transform t)
    {
        if (_attachedSortButton != null && (t == _attachedSortButton.transform || t.IsChildOf(_attachedSortButton.transform)))
        {
            return true;
        }

        return t.GetComponentInParent<Slot>(true) != null ||
               t.GetComponentInParent<Slot_Equip>(true) != null ||
               t.GetComponentInParent<Button>(true) != null;
    }

    private static bool HasHeaderTextInsidePanel(RectTransform panelRt, float gridMaxYInSpace, Transform space)
    {
        LegacyTextScratch.Clear();
        panelRt.GetComponentsInChildren(includeInactive: true, LegacyTextScratch);
        for (int i = 0; i < LegacyTextScratch.Count; i++)
        {
            Text txt = LegacyTextScratch[i];
            if (txt != null &&
                !string.IsNullOrWhiteSpace(txt.text) &&
                !IsExcludedLabelTransform(txt.transform) &&
                TryGetRectBoundsInSpace(txt.rectTransform, space, out HeaderRectBounds b) &&
                ((b.MinY + b.MaxY) * 0.5f) >= gridMaxYInSpace)
            {
                LegacyTextScratch.Clear();
                return true;
            }
        }

        LegacyTextScratch.Clear();

        TmpTextScratch.Clear();
        panelRt.GetComponentsInChildren(includeInactive: true, TmpTextScratch);
        for (int i = 0; i < TmpTextScratch.Count; i++)
        {
            TMP_Text tmp = TmpTextScratch[i];
            if (tmp != null &&
                !string.IsNullOrWhiteSpace(tmp.text) &&
                !IsExcludedLabelTransform(tmp.transform) &&
                TryGetRectBoundsInSpace(tmp.rectTransform, space, out HeaderRectBounds b) &&
                ((b.MinY + b.MaxY) * 0.5f) >= gridMaxYInSpace)
            {
                TmpTextScratch.Clear();
                return true;
            }
        }

        TmpTextScratch.Clear();
        return false;
    }

    private static bool TryGetEquipmentReferencePoint(Inventory inventory, Transform space, out Vector2 point)
    {
        if (inventory is PlayerInventory pi && pi.equipSlots != null)
        {
            for (int i = 0; i < pi.equipSlots.Count; i++)
            {
                Slot_Equip equip = pi.equipSlots[i];
                if (equip != null &&
                    equip.rectTransform != null &&
                    TryGetRectBoundsInSpace(equip.rectTransform, space, out HeaderRectBounds b))
                {
                    point = new Vector2((b.MinX + b.MaxX) * 0.5f, (b.MinY + b.MaxY) * 0.5f);
                    return true;
                }
            }
        }

        point = default;
        return false;
    }

    private static bool TryGetDescriptionReferencePoint(Inventory inventory, Transform space, out Vector2 point)
    {
        if (inventory is PlayerInventory pi &&
            pi.itemDescriptionText != null &&
            TryGetRectBoundsInSpace(pi.itemDescriptionText.rectTransform, space, out HeaderRectBounds b))
        {
            point = new Vector2((b.MinX + b.MaxX) * 0.5f, (b.MinY + b.MaxY) * 0.5f);
            return true;
        }

        point = default;
        return false;
    }

    private static bool ContainsPoint(in HeaderRectBounds bounds, Vector2 pt) =>
        pt.x >= bounds.MinX - 2f && pt.x <= bounds.MaxX + 2f &&
        pt.y >= bounds.MinY - 2f && pt.y <= bounds.MaxY + 2f;

    private static HeaderRectBounds GetLocalRectBounds(RectTransform rt)
    {
        Rect r = rt.rect;
        if (r.width > 1f && r.height > 1f)
        {
            return new HeaderRectBounds(r.xMin, r.yMin, r.xMax, r.yMax);
        }

        Vector2 sd = rt.sizeDelta;
        if (sd.x > 1f && sd.y > 1f)
        {
            float minX = -sd.x * rt.pivot.x;
            float minY = -sd.y * rt.pivot.y;
            return new HeaderRectBounds(minX, minY, minX + sd.x, minY + sd.y);
        }

        return HeaderRectBounds.FromCenteredSize(320f, 360f);
    }

    private static bool TryGetRectBoundsInSpace(RectTransform rt, Transform space, out HeaderRectBounds bounds)
    {
        rt.GetWorldCorners(CornerScratch);

        float minX = float.PositiveInfinity;
        float minY = float.PositiveInfinity;
        float maxX = float.NegativeInfinity;
        float maxY = float.NegativeInfinity;

        for (int i = 0; i < 4; i++)
        {
            Vector3 local = space.InverseTransformPoint(CornerScratch[i]);
            if (local.x < minX) minX = local.x;
            if (local.y < minY) minY = local.y;
            if (local.x > maxX) maxX = local.x;
            if (local.y > maxY) maxY = local.y;
        }

        bounds = new HeaderRectBounds(minX, minY, maxX, maxY);
        return bounds.IsValid;
    }

    private static float ResolveCanvasScaleFactor(PlayerInventory playerInventory)
    {
        if (_boundCanvas == null)
        {
            _boundCanvas = playerInventory.GetComponentInParent<Canvas>();
        }

        return _boundCanvas != null ? Mathf.Max(0.01f, _boundCanvas.scaleFactor) : 1f;
    }

    private static void SetAttachedButtonEnabledOnInventory(PlayerInventory playerInventory, bool enabled)
    {
        if (_attachedSortButton == null || !ReferenceEquals(_boundInventory, playerInventory))
        {
            return;
        }

        bool blocked = IsUiOverlayBlockingSort();
        _hiddenByOverlay = enabled && blocked;
        if (enabled && !blocked)
        {
            bool gamepad = SimpleMonoBehaviourSingleton<CustomInputConfig>.Instance != null &&
                           SimpleMonoBehaviourSingleton<CustomInputConfig>.Instance.Gamepad;
            _attachedSortButton.SetActive(!gamepad);
            SortButtonRef(playerInventory) = _attachedSortButton;
        }
        else
        {
            // Inventory.Update her karede sortButton.SetActive(!Gamepad) çağırdığı için referansı ayırıyoruz
            if (SortButtonRef(playerInventory) == _attachedSortButton)
            {
                SortButtonRef(playerInventory) = null;
            }

            _attachedSortButton.SetActive(false);
        }
    }

    private static void ApplyConfiguredButtonOffset()
    {
        if (_attachedButtonRect == null || !_hasBaseAnchoredPos)
        {
            return;
        }

        CachedSortRuntimeOptions sortOpts = Plugin.Settings.SortRuntimeOptions;
        _attachedButtonRect.anchoredPosition = _baseAnchoredPos + new Vector2(
            sortOpts.SortButtonOffsetX,
            sortOpts.SortButtonOffsetY);
    }

    private static void CleanupButtonListeners()
    {
        if (_attachedUiButton != null)
        {
            _attachedUiButton.onClick.RemoveAllListeners();
            _attachedUiButton = null;
        }
    }

    private static InventorySortCategory ClassifyItem(Item_Base item)
    {
        string name = item.UniqueName ?? string.Empty;

        if (item.settings_recipe != null && item.settings_recipe.IsBlueprint)
        {
            return InventorySortCategory.BlueprintAndSpecial;
        }

        if (name.StartsWith("Arrow_", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(name, "NetCanister", StringComparison.OrdinalIgnoreCase))
        {
            return InventorySortCategory.Ammunition;
        }

        if (item.MaxUses > 1 ||
            (item.settings_equipment != null && item.settings_equipment.EquipType != EquipSlotType.None))
        {
            return InventorySortCategory.ToolAndWeapon;
        }

        if ((item.settings_consumeable != null &&
             (item.settings_consumeable.HungerYield > 0f || item.settings_consumeable.ThirstYield > 0f)) ||
            name.StartsWith("Cooked_", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Raw_", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Claybowl_", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("ClayPlate_", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("DrinkingGlass_", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("HealingSalve", StringComparison.OrdinalIgnoreCase))
        {
            return InventorySortCategory.FoodAndConsumable;
        }

        if (item.settings_buildable != null &&
            (item.settings_buildable.HasBuildablePrefabs || item.settings_buildable.Placeable))
        {
            return InventorySortCategory.PlaceableAndBlock;
        }

        return InventorySortCategory.Resource;
    }

    private static GameObject? TryFindVanillaChestSortButtonPrefab(out ChestSortButtonMetrics metrics)
    {
        metrics = new ChestSortButtonMetrics(
            hasPanelMeasurement: false,
            isFromLiveChest: false,
            buttonWidth: InventoryHeaderLayoutMath.DefaultButtonSize,
            buttonHeight: InventoryHeaderLayoutMath.DefaultButtonSize,
            rightMargin: 10f,
            topMargin: 8f);

        try
        {
            // 1) Sahnede zaten oluşmuş bir sandık varsa canlı dünya/panel köşelerinden milimetrik ölç
            if (TryMeasureLiveChestSortButton(out ChestSortButtonMetrics liveMetrics, out GameObject? liveBtn) && liveBtn != null)
            {
                metrics = liveMetrics;
                return liveBtn;
            }

            // 2) ItemManager üzerinden sandık blok prefab'ının inventoryPrefab'ındaki sortButton'u al
            for (int i = 0; i < CandidateStorageItems.Length; i++)
            {
                Item_Base? storageItem = ItemManager.GetItemByName(CandidateStorageItems[i]);
                if (storageItem == null || storageItem.settings_buildable == null)
                {
                    continue;
                }

                Block? blockPrefab = storageItem.settings_buildable.GetBlockPrefab(DPS.Default);
                if (blockPrefab is Storage_Small storagePrefab && storagePrefab.inventoryPrefab != null)
                {
                    Inventory chestInv = storagePrefab.inventoryPrefab;
                    GameObject? btn = SortButtonRef(chestInv);
                    if (btn != null)
                    {
                        metrics = MeasureChestButtonMetrics(chestInv, btn, isFromLiveChest: false);
                        return btn;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Vanilla sandık sortButton prefab araması: {ex.Message}");
        }

        return null;
    }

    private static bool TryMeasureLiveChestSortButton(out ChestSortButtonMetrics metrics)
    {
        return TryMeasureLiveChestSortButton(out metrics, out _);
    }

    private static bool TryMeasureLiveChestSortButton(out ChestSortButtonMetrics metrics, out GameObject? liveBtn)
    {
        liveBtn = null;
        metrics = default;

        if (StorageManager.allStorages == null)
        {
            return false;
        }

        GameObject? fallbackBtn = null;
        ChestSortButtonMetrics fallbackMetrics = default;

        for (int i = 0; i < StorageManager.allStorages.Count; i++)
        {
            Storage_Small st = StorageManager.allStorages[i];
            Inventory? inv = st != null ? st.GetInventoryReference() : null;
            GameObject? btn = inv != null ? SortButtonRef(inv) : null;
            if (inv != null && btn != null)
            {
                bool isActive = inv.gameObject.activeInHierarchy;
                ChestSortButtonMetrics m = MeasureChestButtonMetrics(inv, btn, isFromLiveChest: isActive);
                if (isActive && m.HasPanelMeasurement)
                {
                    liveBtn = btn;
                    metrics = m;
                    return true;
                }

                if (fallbackBtn == null)
                {
                    fallbackBtn = btn;
                    fallbackMetrics = m;
                }
            }
        }

        if (fallbackBtn != null)
        {
            liveBtn = fallbackBtn;
            metrics = fallbackMetrics;
            return true;
        }

        return false;
    }

    private static ChestSortButtonMetrics MeasureChestButtonMetrics(Inventory chestInv, GameObject sortBtn, bool isFromLiveChest)
    {
        RectTransform? sortRt = sortBtn.GetComponent<RectTransform>();
        float btnW = InventoryHeaderLayoutMath.DefaultButtonSize;
        float btnH = InventoryHeaderLayoutMath.DefaultButtonSize;

        if (sortRt != null)
        {
            float sx = Mathf.Abs(sortRt.localScale.x) > 0.1f ? Mathf.Abs(sortRt.localScale.x) : 1f;
            float sy = Mathf.Abs(sortRt.localScale.y) > 0.1f ? Mathf.Abs(sortRt.localScale.y) : 1f;
            if (sortRt.rect.width > 8f && sortRt.rect.height > 8f)
            {
                btnW = Mathf.Clamp(sortRt.rect.width * sx, InventoryHeaderLayoutMath.MinButtonSize, InventoryHeaderLayoutMath.MaxButtonSize);
                btnH = Mathf.Clamp(sortRt.rect.height * sy, InventoryHeaderLayoutMath.MinButtonSize, InventoryHeaderLayoutMath.MaxButtonSize);
            }
            else if (sortRt.sizeDelta.x > 8f && sortRt.sizeDelta.y > 8f)
            {
                btnW = Mathf.Clamp(sortRt.sizeDelta.x * sx, InventoryHeaderLayoutMath.MinButtonSize, InventoryHeaderLayoutMath.MaxButtonSize);
                btnH = Mathf.Clamp(sortRt.sizeDelta.y * sy, InventoryHeaderLayoutMath.MinButtonSize, InventoryHeaderLayoutMath.MaxButtonSize);
            }
        }

        RectTransform chestPanel = ResolveMainInventoryPanelRect(chestInv);
        if (sortRt != null &&
            chestPanel != null &&
            TryGetRectBoundsInSpace(chestPanel, chestPanel, out HeaderRectBounds panelBounds) &&
            TryGetRectBoundsInSpace(sortRt, chestPanel, out HeaderRectBounds sortBounds))
        {
            btnW = Mathf.Clamp(sortBounds.Width, InventoryHeaderLayoutMath.MinButtonSize, InventoryHeaderLayoutMath.MaxButtonSize);
            btnH = Mathf.Clamp(sortBounds.Height, InventoryHeaderLayoutMath.MinButtonSize, InventoryHeaderLayoutMath.MaxButtonSize);

            float rightMargin = panelBounds.MaxX - sortBounds.MaxX;
            float topMargin = panelBounds.MaxY - sortBounds.MaxY;

            // Sandıkta sağ üstte Sort'un yanında Dump butonu da varsa en dıştaki butonun sağ kenar boşluğunu referans al
            GameObject? dumpBtn = DumpButtonRef(chestInv);
            RectTransform? dumpRt = dumpBtn != null ? dumpBtn.GetComponent<RectTransform>() : null;
            if (dumpRt != null && TryGetRectBoundsInSpace(dumpRt, chestPanel, out HeaderRectBounds dumpBounds))
            {
                if (Mathf.Abs(dumpBounds.MaxY - sortBounds.MaxY) < 14f)
                {
                    float dumpRightMargin = panelBounds.MaxX - dumpBounds.MaxX;
                    if (dumpRightMargin >= 3f && dumpRightMargin < rightMargin)
                    {
                        rightMargin = dumpRightMargin;
                    }
                }
            }

            if (rightMargin >= 3f && rightMargin <= 36f &&
                topMargin >= 3f && topMargin <= 32f)
            {
                return new ChestSortButtonMetrics(
                    hasPanelMeasurement: true,
                    isFromLiveChest: isFromLiveChest,
                    buttonWidth: btnW,
                    buttonHeight: btnH,
                    rightMargin: rightMargin,
                    topMargin: topMargin);
            }
        }

        return new ChestSortButtonMetrics(
            hasPanelMeasurement: false,
            isFromLiveChest: isFromLiveChest,
            buttonWidth: btnW,
            buttonHeight: btnH,
            rightMargin: 10f,
            topMargin: 8f);
    }

    private static GameObject BuildFallbackVanillaStyledSortButton(RectTransform buttonHostRect, RectTransform visualPanelRect)
    {
        EnsureFallbackButtonSprites();

        var go = new GameObject("RaftSimplified_PlayerSortButton")
        {
            layer = buttonHostRect.gameObject.layer,
        };
        go.transform.SetParent(buttonHostRect, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.one;
        rt.anchorMax = Vector2.one;
        rt.pivot = Vector2.one;
        rt.sizeDelta = new Vector2(InventoryHeaderLayoutMath.DefaultButtonSize, InventoryHeaderLayoutMath.DefaultButtonSize);
        rt.anchoredPosition = new Vector2(-10f, -8f);
        _attachedButtonRect = rt;
        _attachedPanelRect = visualPanelRect;

        var img = go.AddComponent<Image>();
        img.sprite = _fallbackButtonSprite;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        img.raycastTarget = true;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.10f, 1.05f, 0.96f, 1.00f);
        cb.pressedColor = new Color(0.84f, 0.77f, 0.65f, 1.00f);
        cb.selectedColor = Color.white;
        cb.fadeDuration = 0.08f;
        btn.colors = cb;

        // Depo'daki gibi vanilya sıcak açık-ahşap plakette koyu [↓≡] sıralama ikonu
        var iconGo = new GameObject("SortIcon")
        {
            layer = buttonHostRect.gameObject.layer,
        };
        iconGo.transform.SetParent(go.transform, false);
        var iconRt = iconGo.AddComponent<RectTransform>();
        iconRt.anchorMin = Vector2.zero;
        iconRt.anchorMax = Vector2.one;
        iconRt.offsetMin = new Vector2(6f, 6f);
        iconRt.offsetMax = new Vector2(-6f, -6f);

        var iconImg = iconGo.AddComponent<Image>();
        iconImg.sprite = _fallbackIconSprite;
        iconImg.preserveAspect = true;
        iconImg.color = Color.white;
        iconImg.raycastTarget = false;

        return go;
    }

    private static void EnsureFallbackButtonSprites()
    {
        if (_fallbackButtonSprite == null)
        {
            _fallbackButtonSprite = CreateRoundedWoodButtonSprite(out _fallbackButtonTex);
        }

        if (_fallbackIconSprite == null)
        {
            _fallbackIconSprite = CreateSortGlyphIconSprite(out _fallbackIconTex);
        }
    }

    private static Sprite CreateRoundedWoodButtonSprite(out Texture2D tex)
    {
        const int size = 32;
        const float radius = 5f;

        tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
        {
            name = "RaftQoL_FallbackSortBtnBg_Tex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        var pixels = new Color32[size * size];
        // Vanilla Ekran Görüntüsü 2 Envanter Sort düğmesi paleti: sıcak kumlu-meşe taban + #3E2A17 dış kontur
        Color topFill = new(0.62f, 0.50f, 0.34f, 0.99f);
        Color botFill = new(0.51f, 0.40f, 0.25f, 0.99f);
        Color outerBorder = new(0.24f, 0.16f, 0.09f, 1.00f);
        Color innerHi = new(0.84f, 0.72f, 0.50f, 0.34f);

        float half = size * 0.5f;
        float boxHalf = half - radius - 0.5f;

        for (int y = 0; y < size; y++)
        {
            float v = (float)y / (size - 1);
            Color fill = Color.Lerp(botFill, topFill, v);

            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Abs((x + 0.5f) - half) - boxHalf;
                float py = Mathf.Abs((y + 0.5f) - half) - boxHalf;
                float ox = Mathf.Max(px, 0f);
                float oy = Mathf.Max(py, 0f);
                float sdf = Mathf.Sqrt((ox * ox) + (oy * oy)) + Mathf.Min(Mathf.Max(px, py), 0f) - radius;

                if (sdf > 0.6f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float cov = Mathf.Clamp01(0.5f - sdf);
                float borderMix = Mathf.Clamp01(1.35f + sdf);
                Color c = Color.Lerp(fill, outerBorder, borderMix);
                if (y >= size - 3 && sdf < -0.9f)
                {
                    c = Color.Lerp(c, new Color(innerHi.r, innerHi.g, innerHi.b, c.a), innerHi.a);
                }

                c.a *= cov;
                pixels[y * size + x] = c;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);

        var sprite = Sprite.Create(
            tex,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0u,
            SpriteMeshType.FullRect,
            new Vector4(8f, 8f, 8f, 8f));
        sprite.name = "RaftQoL_FallbackSortBtnBg";
        sprite.hideFlags |= HideFlags.HideAndDontSave;
        return sprite;
    }

    private static Sprite CreateSortGlyphIconSprite(out Texture2D tex)
    {
        const int size = 64;

        tex = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false)
        {
            name = "RaftQoL_FallbackSortGlyph_Tex",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };

        var pixels = new Color32[size * size];
        // Vanilla Ekran Görüntüsü 2'deki koyu ahşap ikon tonu (#3A2614) + yumuşak sıcak halo
        Color iconColor = new(0.22f, 0.14f, 0.07f, 1f);
        Color shadowColor = new(0.84f, 0.72f, 0.50f, 0.30f);

        for (int y = 0; y < size; y++)
        {
            float py = y + 0.5f;
            for (int x = 0; x < size; x++)
            {
                float px = x + 0.5f;
                float sdf = EvaluateSortIconSdf(px, py);
                if (sdf > 1.8f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }

                float fillCov = Mathf.Clamp01(0.75f - sdf);
                float outlineCov = Mathf.Clamp01(1.55f - sdf);
                Color col = Color.Lerp(shadowColor, iconColor, fillCov);
                col.a *= outlineCov;
                pixels[y * size + x] = col;
            }
        }

        tex.SetPixels32(pixels);
        tex.Apply(updateMipmaps: false, makeNoLongerReadable: true);

        var sprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        sprite.name = "RaftQoL_FallbackSortGlyph";
        sprite.hideFlags |= HideFlags.HideAndDontSave;
        return sprite;
    }

    private static float EvaluateSortIconSdf(float px, float py)
    {
        // Sol tarafta dikey aşağı ok (↓): gövde + ok başı
        float shaft = SdBox(px - 19f, py - 35f, 2.8f, 16f);
        float head = SdDownTriangle(px - 19f, py - 18f, 10.5f, 11f);
        float arrow = Mathf.Min(shaft, head);

        // Sağ tarafta sıralı azalan 3 yatay çubuk (≡)
        float barTop = SdBox(px - 44.5f, py - 46f, 11.5f, 2.7f);
        float barMid = SdBox(px - 41.5f, py - 32f, 8.5f, 2.7f);
        float barBot = SdBox(px - 38.5f, py - 18f, 5.5f, 2.7f);

        return Mathf.Min(arrow, Mathf.Min(barTop, Mathf.Min(barMid, barBot)));
    }

    private static float SdBox(float x, float y, float halfW, float halfH)
    {
        float dx = Mathf.Abs(x) - halfW;
        float dy = Mathf.Abs(y) - halfH;
        float ox = Mathf.Max(dx, 0f);
        float oy = Mathf.Max(dy, 0f);
        return Mathf.Sqrt((ox * ox) + (oy * oy)) + Mathf.Min(Mathf.Max(dx, dy), 0f);
    }

    private static float SdDownTriangle(float x, float y, float halfBase, float height)
    {
        // Taban y = +height*0.5, sivri uç y = -height*0.5
        float topY = height * 0.5f;
        float botY = -height * 0.5f;
        if (y > topY)
        {
            float dx = Mathf.Max(Mathf.Abs(x) - halfBase, 0f);
            return Mathf.Sqrt((dx * dx) + ((y - topY) * (y - topY)));
        }

        if (y < botY)
        {
            return Mathf.Sqrt((x * x) + ((y - botY) * (y - botY)));
        }

        float t = (y - botY) / height;
        float allowedHalfW = halfBase * t;
        return Mathf.Abs(x) - allowedHalfW;
    }

    private static void DestroySpriteAndTexture(ref Sprite? sprite, ref Texture2D? tex)
    {
        if (sprite != null)
        {
            UnityEngine.Object.Destroy(sprite);
            sprite = null;
        }

        if (tex != null)
        {
            UnityEngine.Object.Destroy(tex);
            tex = null;
        }
    }
}
