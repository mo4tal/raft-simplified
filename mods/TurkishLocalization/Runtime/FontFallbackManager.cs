using System;
using System.Collections.Generic;
using HarmonyLib;
using I2.Loc;
using RaftSimplified.TurkishLocalization.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace RaftSimplified.TurkishLocalization.Runtime;

/// <summary>
/// Windows ve Linux (Proton / Steam Deck) uzerinde hem TextMeshPro (SDF, 3B tabelalar dahil)
/// hem klasik UnityEngine.UI.Text bilesenlerinde Turkce karakterlerin
/// (ç, ğ, ı, İ, ö, ş, ü, â, î, û) ve tipografik noktalama isaretlerinin kutu (□) olmadan
/// jilet gibi keskin cizilmesini saglayan sifir-sizinti font yedek motoru.
/// </summary>
internal static class FontFallbackManager
{
    public const string SharedTurkishSdfAssetName = "RaftTurkishFallback_DynamicSDF";
    private const string TurkishRequiredGlyphs = "çÇğĞıİöÖşŞüÜâÂîÎûÛ’‘“”–—…";

    private const string PrewarmCharacterSet =
        " ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZÂÎÛabcçdefgğhıijklmnoöprsştuüvyzâîû" +
        "0123456789.,:;!?+-*/=()[]{}<>%#|'\"’‘“”‹›«»•–—…";

    private const int MaxTrackedLegacyTexts = 4096;

    private static readonly AccessTools.FieldRef<BuildingUI_CostBox, Text?> BuildingCostBoxLabelRef =
        AccessTools.FieldRefAccess<BuildingUI_CostBox, Text?>("label");

    private static readonly AccessTools.FieldRef<BuildingUI_CostBox, Text?> BuildingCostBoxDisplayNameRef =
        AccessTools.FieldRefAccess<BuildingUI_CostBox, Text?>("displayName");

    private static readonly AccessTools.FieldRef<DisplayText, Text?> DisplayTextComponentRef =
        AccessTools.FieldRefAccess<DisplayText, Text?>("textComponent");

    private static readonly AccessTools.FieldRef<TextWriterObject, TextMeshPro?> TextWriterMeshRef =
        AccessTools.FieldRefAccess<TextWriterObject, TextMeshPro?>("textMesh");

    private readonly struct OriginalTextFontEntry
    {
        public readonly Text TextComponent;
        public readonly Font OriginalFont;
        public readonly VerticalWrapMode OriginalVerticalOverflow;
        public readonly int OriginalResizeTextMinSize;

        public OriginalTextFontEntry(
            Text textComponent,
            Font originalFont,
            VerticalWrapMode originalVerticalOverflow,
            int originalResizeTextMinSize)
        {
            TextComponent = textComponent;
            OriginalFont = originalFont;
            OriginalVerticalOverflow = originalVerticalOverflow;
            OriginalResizeTextMinSize = originalResizeTextMinSize;
        }
    }

    private readonly struct OriginalTmpFontEntry
    {
        public readonly TextMeshPro TmpComponent;
        public readonly TMP_FontAsset? OriginalFont;
        public readonly Material? OriginalSharedMaterial;

        public OriginalTmpFontEntry(
            TextMeshPro tmpComponent,
            TMP_FontAsset? originalFont,
            Material? originalSharedMaterial)
        {
            TmpComponent = tmpComponent;
            OriginalFont = originalFont;
            OriginalSharedMaterial = originalSharedMaterial;
        }
    }

    private static readonly HashSet<int> ProcessedTmpFontAssetIds = new();
    private static readonly Dictionary<int, bool> TmpFontSupportsTurkishById = new();
    private static readonly Dictionary<int, Font?> LegacyFontReplacementById = new();
    private static readonly Dictionary<int, OriginalTextFontEntry> SwappedLegacyTextsById = new();
    private static readonly HashSet<int> PreservedCounterTextIds = new();
    private static readonly Dictionary<int, OriginalTmpFontEntry> SwappedTextWriterTmpsById = new();
    private static readonly List<MonoBehaviour> ParentBehavioursBuffer = new(16);
    private static readonly List<int> DeadLegacyTextIdsBuffer = new(64);
    private static readonly List<int> DeadTmpIdsBuffer = new(32);

    private static Font? _regularTurkishFont;
    private static Font? _boldTurkishFont;
    private static TMP_FontAsset? _dynamicTmpFallback;
    private static bool _dynamicTmpFromBundledFont;
    private static bool _sceneHookRegistered;
    private static bool _initialized;
    private static bool _isScanningFonts;

    public static Font? RegularFont => _regularTurkishFont;
    public static Font? BoldFont => _boldTurkishFont;
    public static TMP_FontAsset? DynamicTmpFallback => _dynamicTmpFallback;

    public static void EnsureInitialized()
    {
        if (Plugin.Settings == null || !Plugin.Settings.CachedEnabled || !Plugin.Settings.CachedEnableFontFallback)
        {
            return;
        }

        if (!_sceneHookRegistered)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            _sceneHookRegistered = true;
        }

        _initialized = true;
        ScanAndUpgradeLoadedFontsAndTexts();
    }

    public static void RefreshAfterSourceUpdate()
    {
        if (Plugin.Settings == null || !Plugin.Settings.CachedEnabled || !Plugin.Settings.CachedEnableFontFallback)
        {
            return;
        }

        if (!_initialized)
        {
            EnsureInitialized();
            return;
        }

        ScanAndUpgradeLoadedFontsAndTexts();
    }

    public static void ShutdownOnQuit()
    {
        if (_sceneHookRegistered)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            _sceneHookRegistered = false;
        }

        if (_dynamicTmpFromBundledFont && _dynamicTmpFallback != null)
        {
            try
            {
                TMP_Settings.fallbackFontAssets?.Remove(_dynamicTmpFallback);
            }
            catch
            {
                // Yoksay
            }

            if (_dynamicTmpFallback.atlasTextures != null)
            {
                for (int i = 0; i < _dynamicTmpFallback.atlasTextures.Length; i++)
                {
                    if (_dynamicTmpFallback.atlasTextures[i] != null)
                    {
                        UnityEngine.Object.Destroy(_dynamicTmpFallback.atlasTextures[i]);
                    }
                }
            }

            if (_dynamicTmpFallback.material != null)
            {
                UnityEngine.Object.Destroy(_dynamicTmpFallback.material);
            }

            UnityEngine.Object.Destroy(_dynamicTmpFallback);
        }

        ProcessedTmpFontAssetIds.Clear();
        TmpFontSupportsTurkishById.Clear();
        LegacyFontReplacementById.Clear();
        SwappedLegacyTextsById.Clear();
        PreservedCounterTextIds.Clear();
        SwappedTextWriterTmpsById.Clear();
        ParentBehavioursBuffer.Clear();
        DeadLegacyTextIdsBuffer.Clear();
        DeadTmpIdsBuffer.Clear();
        _regularTurkishFont = null;
        _boldTurkishFont = null;
        _dynamicTmpFallback = null;
        _dynamicTmpFromBundledFont = false;
        _initialized = false;
        _isScanningFonts = false;
    }

    /// <summary>
    /// Aktif dil Türkçe'den baska bir dile cevrildiginde veya font yedegi kapatildiginda
    /// klasik UI.Text ve TextWriterObject (3B tabela) bilesenlerinin orijinal fontlarini eksiksiz geri yukler.
    /// Uzak oyuncu isim etiketi (Network_Player.playerNameTextMesh) kesinlikle kapsam disindadir.
    /// </summary>
    public static void RestoreOriginalLegacyFonts()
    {
        if (SwappedLegacyTextsById.Count > 0)
        {
            foreach (KeyValuePair<int, OriginalTextFontEntry> kv in SwappedLegacyTextsById)
            {
                Text txt = kv.Value.TextComponent;
                if (txt == null)
                {
                    continue;
                }

                RestoreEntryToText(txt, kv.Value);
            }

            SwappedLegacyTextsById.Clear();
        }

        PreservedCounterTextIds.Clear();

        if (SwappedTextWriterTmpsById.Count > 0)
        {
            foreach (KeyValuePair<int, OriginalTmpFontEntry> kv in SwappedTextWriterTmpsById)
            {
                TextMeshPro tmp = kv.Value.TmpComponent;
                if (tmp == null)
                {
                    continue;
                }

                if (kv.Value.OriginalFont != null && !ReferenceEquals(tmp.font, kv.Value.OriginalFont))
                {
                    tmp.font = kv.Value.OriginalFont;
                }

                if (kv.Value.OriginalSharedMaterial != null &&
                    !ReferenceEquals(tmp.fontSharedMaterial, kv.Value.OriginalSharedMaterial))
                {
                    tmp.fontSharedMaterial = kv.Value.OriginalSharedMaterial;
                }

                tmp.SetVerticesDirty();
                tmp.SetLayoutDirty();
            }

            SwappedTextWriterTmpsById.Clear();
        }
    }

    public static bool IsLegacyTextAlreadyUpgraded(Text? text)
    {
        if (text == null)
        {
            return false;
        }

        Font? currentFont = text.font;
        if (currentFont == null)
        {
            return false;
        }

        return (ReferenceEquals(currentFont, _regularTurkishFont) ||
                ReferenceEquals(currentFont, _boldTurkishFont)) &&
               (text.verticalOverflow == VerticalWrapMode.Overflow ||
                SwappedLegacyTextsById.ContainsKey(text.GetInstanceID()));
    }

    /// <summary>
    /// Ahşap tabela ve trofe yazıları (TextWriterObject.textMesh — TMPro.TextMeshPro) için
    /// Türkçe aktifken dinamik SDF Türkçe font yedeğini bağlar ve orijinal font/materyali korur.
    /// Uzak oyuncunun Network_Player.playerNameTextMesh (UnityEngine.TextMesh) bileşenine asla dokunmaz.
    /// </summary>
    public static void UpgradeTextWriterObjectIfNeeded(TextWriterObject? writer)
    {
        if (!_initialized ||
            writer == null ||
            Plugin.Settings == null ||
            !Plugin.Settings.CachedEnabled ||
            !Plugin.Settings.CachedEnableFontFallback ||
            !I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            return;
        }

        TMP_FontAsset? fallback = _dynamicTmpFallback;
        if (fallback == null)
        {
            return;
        }

        TextMeshPro? tmp = TextWriterMeshRef(writer);
        if (tmp == null || ReferenceEquals(tmp.font, fallback))
        {
            return;
        }

        TMP_FontAsset? currentFont = tmp.font;
        if (currentFont != null)
        {
            AttachFallbackToTmpFont(currentFont, fallback);
            if (DoesTmpFontSupportTurkish(currentFont))
            {
                return;
            }
        }

        int tmpId = tmp.GetInstanceID();
        if (!SwappedTextWriterTmpsById.ContainsKey(tmpId))
        {
            if (SwappedTextWriterTmpsById.Count >= MaxTrackedLegacyTexts)
            {
                PruneDeadTextWriterTmpEntries();
            }

            if (SwappedTextWriterTmpsById.Count < MaxTrackedLegacyTexts)
            {
                SwappedTextWriterTmpsById[tmpId] = new OriginalTmpFontEntry(
                    tmp,
                    currentFont,
                    tmp.fontSharedMaterial);
            }
        }

        Material? origMat = tmp.fontSharedMaterial;
        tmp.font = fallback;
        if (origMat != null &&
            fallback.material != null &&
            origMat.HasProperty(ShaderUtilities.ID_GradientScale) &&
            fallback.material.HasProperty(ShaderUtilities.ID_GradientScale))
        {
            tmp.fontSharedMaterial = TMP_MaterialManager.GetFallbackMaterial(origMat, fallback.material);
        }

        tmp.SetVerticesDirty();
        tmp.SetLayoutDirty();
    }

    /// <summary>
    /// Text.OnEnable ve LocalizeTarget_UnityUI_Text.DoLocalize kancalarindan cagrilir.
    /// Slot/sayici bilesenlerini LegacyTextFontPolicy ile kesin olarak korur; yalnizca aktif dil
    /// Türkçe iken yerellestirilmis klasik metinleri O(1) int InstanceID sozluk aramasiyla yukseltir.
    /// </summary>
    public static void UpgradeLegacyTextIfNeeded(Text? text)
    {
        if (!_initialized || text == null || !I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            return;
        }

        int textId = text.GetInstanceID();

        // Hızlı çıkış 1: Statik slot/sayaç bileşeni önbelleği (envanter/sandık [Tab] açılışlarında
        // tekrarlayan GetComponentsInParent yerel çağrılarını tamamen ortadan kaldırır).
        if (PreservedCounterTextIds.Contains(textId))
        {
            if (!LegacyTextFontPolicy.ContainsTurkishSpecificCharacters(text.text))
            {
                return;
            }

            PreservedCounterTextIds.Remove(textId);
        }

        // Hızlı çıkış 2: Zaten yükseltilmiş ve font/overflow/BestFit ayarları yerindeyse O(1) dön.
        if (SwappedLegacyTextsById.TryGetValue(textId, out _))
        {
            Font? existingFont = text.font;
            if (existingFont != null &&
                (ReferenceEquals(existingFont, _regularTurkishFont) ||
                 ReferenceEquals(existingFont, _boldTurkishFont) ||
                 IsBundledRaftFontName(existingFont.name)))
            {
                bool stillNeedsOverflow = ShouldApplyVerticalOverflow(text);
                int expectedMinSize = LegacyTextFontPolicy.ComputeAdjustedBestFitMinSize(
                    text.resizeTextForBestFit,
                    text.resizeTextMinSize,
                    isPreservedCounter: false);
                if (!stillNeedsOverflow && text.resizeTextMinSize == expectedMinSize)
                {
                    return;
                }
            }
        }

        if (ShouldPreserveLegacyCounterFont(text, out bool isStaticPreservedCounter))
        {
            RestoreSingleLegacyTextIfTracked(text, textId);
            if (isStaticPreservedCounter && PreservedCounterTextIds.Count < MaxTrackedLegacyTexts)
            {
                PreservedCounterTextIds.Add(textId);
            }

            return;
        }

        Font? currentFont = text.font;
        if (currentFont == null)
        {
            return;
        }

        int fontId = currentFont.GetInstanceID();
        if (!LegacyFontReplacementById.TryGetValue(fontId, out Font? replacement))
        {
            replacement = ComputeLegacyFontReplacement(currentFont);
            LegacyFontReplacementById[fontId] = replacement;
        }

        bool needsFontSwap = replacement != null && !ReferenceEquals(currentFont, replacement);
        Font effectiveFont = needsFontSwap ? replacement! : currentFont;

        bool usesTurkishNoto = IsBundledRaftFontName(effectiveFont.name) ||
                               ReferenceEquals(effectiveFont, _regularTurkishFont) ||
                               ReferenceEquals(effectiveFont, _boldTurkishFont);

        bool needsVerticalOverflow = usesTurkishNoto && ShouldApplyVerticalOverflow(text);
        int adjustedBestFitMinSize = usesTurkishNoto
            ? LegacyTextFontPolicy.ComputeAdjustedBestFitMinSize(
                text.resizeTextForBestFit,
                text.resizeTextMinSize,
                isPreservedCounter: false)
            : text.resizeTextMinSize;
        bool needsMinSizeAdjust = usesTurkishNoto && text.resizeTextMinSize != adjustedBestFitMinSize;

        if (!needsFontSwap && !needsVerticalOverflow && !needsMinSizeAdjust)
        {
            return;
        }

        if (!SwappedLegacyTextsById.ContainsKey(textId))
        {
            if (SwappedLegacyTextsById.Count >= MaxTrackedLegacyTexts)
            {
                PruneDeadLegacyTextEntries();
            }

            if (SwappedLegacyTextsById.Count < MaxTrackedLegacyTexts)
            {
                SwappedLegacyTextsById[textId] = new OriginalTextFontEntry(
                    text,
                    currentFont,
                    text.verticalOverflow,
                    text.resizeTextMinSize);
            }
        }

        if (needsFontSwap)
        {
            text.font = replacement!;
        }

        if (needsVerticalOverflow)
        {
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        if (needsMinSizeAdjust)
        {
            text.resizeTextMinSize = adjustedBestFitMinSize;
        }

        text.SetVerticesDirty();
        if (needsMinSizeAdjust)
        {
            text.SetLayoutDirty();
        }
    }

    private static void RestoreSingleLegacyTextIfTracked(Text text, int textId)
    {
        if (!SwappedLegacyTextsById.TryGetValue(textId, out OriginalTextFontEntry entry))
        {
            return;
        }

        RestoreEntryToText(text, entry);
        SwappedLegacyTextsById.Remove(textId);
    }

    private static void RestoreEntryToText(Text text, in OriginalTextFontEntry entry)
    {
        bool changed = false;
        if (entry.OriginalFont != null && !ReferenceEquals(text.font, entry.OriginalFont))
        {
            text.font = entry.OriginalFont;
            changed = true;
        }

        if (text.verticalOverflow != entry.OriginalVerticalOverflow)
        {
            text.verticalOverflow = entry.OriginalVerticalOverflow;
            changed = true;
        }

        if (text.resizeTextMinSize != entry.OriginalResizeTextMinSize)
        {
            text.resizeTextMinSize = entry.OriginalResizeTextMinSize;
            text.SetLayoutDirty();
            changed = true;
        }

        if (changed)
        {
            text.SetVerticesDirty();
        }
    }

    private static bool ShouldPreserveLegacyCounterFont(Text text, out bool isStaticPreservedCounter)
    {
        string? rawText = text.text;
        string objectName = text.gameObject.name;
        string? fieldName = null;
        string? hierarchyName = null;
        bool hasI2Localize = false;
        bool isSlotOrCounterComponent = false;
        bool isExplicitDisplayOrDescriptionField = false;

        ParentBehavioursBuffer.Clear();
        try
        {
            text.GetComponentsInParent(includeInactive: true, ParentBehavioursBuffer);
            for (int i = 0; i < ParentBehavioursBuffer.Count; i++)
            {
                MonoBehaviour? mb = ParentBehavioursBuffer[i];
                if (mb == null)
                {
                    continue;
                }

                switch (mb)
                {
                    case Localize loc:
                        if (ReferenceEquals(loc.gameObject, text.gameObject))
                        {
                            hasI2Localize = true;
                        }
                        break;

                    case Slot:
                        isSlotOrCounterComponent = true;
                        hierarchyName ??= "Slot";
                        break;

                    case Hotbar:
                        hierarchyName ??= "Hotbar";
                        break;

                    case BingoMenuItem:
                        hierarchyName ??= "BingoMenuItem";
                        break;

                    case ItemCostBox icb:
                        hierarchyName ??= "ItemCostBox";
                        if (ReferenceEquals(icb.costLabel, text))
                        {
                            isSlotOrCounterComponent = true;
                            fieldName ??= "costLabel";
                        }
                        else if (ReferenceEquals(icb.displayName, text))
                        {
                            isExplicitDisplayOrDescriptionField = true;
                            fieldName ??= "displayName";
                        }
                        break;

                    case BuildingUI_CostBox bcb:
                        hierarchyName ??= "BuildingUI_CostBox";
                        if (ReferenceEquals(BuildingCostBoxLabelRef(bcb), text))
                        {
                            isSlotOrCounterComponent = true;
                            fieldName ??= "label";
                        }
                        else if (ReferenceEquals(BuildingCostBoxDisplayNameRef(bcb), text))
                        {
                            isExplicitDisplayOrDescriptionField = true;
                            fieldName ??= "displayName";
                        }
                        break;

                    case UI_Cost uic:
                        hierarchyName ??= "UI_Cost";
                        if (ReferenceEquals(uic.amount, text))
                        {
                            isSlotOrCounterComponent = true;
                            fieldName ??= "amount";
                        }
                        else if (ReferenceEquals(uic.name, text) || ReferenceEquals(uic.description, text))
                        {
                            isExplicitDisplayOrDescriptionField = true;
                            fieldName ??= ReferenceEquals(uic.name, text) ? "displayName" : "description";
                        }
                        break;

                    case Inventory inv:
                        if (ReferenceEquals(inv.draggingText, text))
                        {
                            isSlotOrCounterComponent = true;
                            fieldName ??= "draggingText";
                        }
                        break;

                    case SelectedRecipeBox srb:
                        if (ReferenceEquals(srb.craftAmountText, text))
                        {
                            isSlotOrCounterComponent = true;
                            fieldName ??= "craftAmountText";
                        }
                        else if (ReferenceEquals(srb.recipeLabel, text) || ReferenceEquals(srb.recipeDescription, text))
                        {
                            isExplicitDisplayOrDescriptionField = true;
                            fieldName ??= ReferenceEquals(srb.recipeLabel, text) ? "recipeLabel" : "recipeDescription";
                        }
                        break;

                    case InventoryPickupMenuItem ipmi:
                        if (ReferenceEquals(ipmi.amountTextComponent, text))
                        {
                            isSlotOrCounterComponent = true;
                            fieldName ??= "amountTextComponent";
                        }
                        else if (ReferenceEquals(ipmi.nameTextComponent, text))
                        {
                            isExplicitDisplayOrDescriptionField = true;
                            fieldName ??= "nameText";
                        }
                        break;

                    case DisplayText dt:
                        if (ReferenceEquals(DisplayTextComponentRef(dt), text))
                        {
                            isExplicitDisplayOrDescriptionField = true;
                        }
                        break;

                    case CanvasHelper ch:
                        if (ReferenceEquals(ch.dropText, text))
                        {
                            isExplicitDisplayOrDescriptionField = true;
                        }
                        break;
                }
            }
        }
        finally
        {
            ParentBehavioursBuffer.Clear();
        }

        if (hierarchyName == null &&
            !isSlotOrCounterComponent &&
            !isExplicitDisplayOrDescriptionField)
        {
            Transform? parent = text.transform.parent;
            for (int depth = 0; parent != null && depth < 4; depth++, parent = parent.parent)
            {
                string parentName = parent.name;
                if (LegacyTextFontPolicy.IsSlotOrCounterHierarchyName(parentName))
                {
                    hierarchyName = parentName;
                    break;
                }
            }
        }

        bool shouldPreserve = LegacyTextFontPolicy.ShouldPreserveOriginalSlotOrCounterFont(
            rawText,
            objectName,
            fieldName,
            hierarchyName,
            hasI2Localize,
            isSlotOrCounterComponent,
            isExplicitDisplayOrDescriptionField);

        isStaticPreservedCounter = shouldPreserve &&
            (isSlotOrCounterComponent ||
             LegacyTextFontPolicy.IsCounterFieldOrObjectName(fieldName) ||
             LegacyTextFontPolicy.IsCounterFieldOrObjectName(objectName) ||
             LegacyTextFontPolicy.IsSlotOrCounterHierarchyName(hierarchyName));

        return shouldPreserve;
    }

    private static bool ShouldApplyVerticalOverflow(Text text)
    {
        if (text.verticalOverflow != VerticalWrapMode.Truncate || text.resizeTextForBestFit)
        {
            return false;
        }

        RectTransform? rectTransform = text.rectTransform;
        float rectHeight = 0f;
        if (rectTransform != null)
        {
            rectHeight = rectTransform.rect.height;
            if (rectHeight <= 0f && Mathf.Approximately(rectTransform.anchorMin.y, rectTransform.anchorMax.y))
            {
                rectHeight = rectTransform.sizeDelta.y;
            }
        }

        return LegacyTextFontPolicy.ShouldUseVerticalOverflow(
            isCurrentlyTruncated: true,
            resizeTextForBestFit: text.resizeTextForBestFit,
            isHorizontalOverflow: text.horizontalOverflow == HorizontalWrapMode.Overflow,
            rectHeight: rectHeight,
            fontSize: text.fontSize,
            text: text.text);
    }

    private static void PruneDeadLegacyTextEntries()
    {
        DeadLegacyTextIdsBuffer.Clear();
        foreach (KeyValuePair<int, OriginalTextFontEntry> kv in SwappedLegacyTextsById)
        {
            if (kv.Value.TextComponent == null)
            {
                DeadLegacyTextIdsBuffer.Add(kv.Key);
            }
        }

        for (int i = 0; i < DeadLegacyTextIdsBuffer.Count; i++)
        {
            SwappedLegacyTextsById.Remove(DeadLegacyTextIdsBuffer[i]);
        }

        DeadLegacyTextIdsBuffer.Clear();
    }

    private static void PruneDeadTextWriterTmpEntries()
    {
        DeadTmpIdsBuffer.Clear();
        foreach (KeyValuePair<int, OriginalTmpFontEntry> kv in SwappedTextWriterTmpsById)
        {
            if (kv.Value.TmpComponent == null)
            {
                DeadTmpIdsBuffer.Add(kv.Key);
            }
        }

        for (int i = 0; i < DeadTmpIdsBuffer.Count; i++)
        {
            SwappedTextWriterTmpsById.Remove(DeadTmpIdsBuffer[i]);
        }

        DeadTmpIdsBuffer.Clear();
    }

    private static void AttachFallbackToTmpFont(TMP_FontAsset font, TMP_FontAsset fallback)
    {
        if (ReferenceEquals(font, fallback))
        {
            return;
        }

        int id = font.GetInstanceID();
        if (!ProcessedTmpFontAssetIds.Add(id))
        {
            return;
        }

        List<TMP_FontAsset>? table = font.fallbackFontAssetTable;
        if (table == null)
        {
            font.fallbackFontAssetTable = new List<TMP_FontAsset>(2) { fallback };
        }
        else if (!table.Contains(fallback))
        {
            table.Add(fallback);
        }
    }

    private static bool DoesTmpFontSupportTurkish(TMP_FontAsset font)
    {
        int id = font.GetInstanceID();
        if (TmpFontSupportsTurkishById.TryGetValue(id, out bool supported))
        {
            return supported;
        }

        string fontName = font.name ?? string.Empty;
        if (fontName.IndexOf("ChineseRocks", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            TmpFontSupportsTurkishById[id] = false;
            return false;
        }

        bool hasAll = font.HasCharacters(TurkishRequiredGlyphs);
        TmpFontSupportsTurkishById[id] = hasAll;
        return hasAll;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        try
        {
            PreservedCounterTextIds.Clear();
            if (Plugin.Settings != null && Plugin.Settings.CachedEnabled && Plugin.Settings.CachedEnableFontFallback)
            {
                ScanAndUpgradeLoadedFontsAndTexts();
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Sahne yuklemesinde font yedegi guncellenirken hata: {ex.Message}");
        }
    }

    private static void EnsureBaseFontsResolved()
    {
        // Raft'in kendi gomulu dinamik Noto TTF fontlari (resources.assets / sharedassets0.assets)
        // hem Windows hem Linux/Proton'da %100 Turkce Unicode gliflerini icerir ve oyunun
        // vanilya oranlariyla birebir uyumludur; OS font farki olusturmaz.
        Font? raftRegular = TryFindBundledRaftUnicodeFont(preferBold: false);
        Font? raftBold = TryFindBundledRaftUnicodeFont(preferBold: true);

        if (_regularTurkishFont == null)
        {
            _regularTurkishFont = raftRegular ?? GetBuiltinArialFallback();
        }
        else if (raftRegular != null && !ReferenceEquals(_regularTurkishFont, raftRegular) &&
                 !IsBundledRaftFontName(_regularTurkishFont.name))
        {
            _regularTurkishFont = raftRegular;
            LegacyFontReplacementById.Clear();
        }

        if (_boldTurkishFont == null)
        {
            _boldTurkishFont = raftBold ?? _regularTurkishFont;
        }
        else if (raftBold != null && !ReferenceEquals(_boldTurkishFont, raftBold) &&
                 (_boldTurkishFont == _regularTurkishFont || !IsBundledRaftFontName(_boldTurkishFont.name)))
        {
            _boldTurkishFont = raftBold;
            LegacyFontReplacementById.Clear();
        }
    }

    private static void EnsureTmpFallbackCreatedAndAttached()
    {
        // Oncelik 1: Zaten olusturulmus paylasimli RaftTurkishFallback_DynamicSDF varsa yeniden kullan
        if (_dynamicTmpFallback == null)
        {
            TMP_FontAsset? existingShared = TryFindExistingSharedTurkishTmpFallback();
            if (existingShared != null)
            {
                _dynamicTmpFallback = existingShared;
                _dynamicTmpFromBundledFont = true;
            }
        }

        // Oncelik 2: Yalnizca gomulu font verisi ("Include Font Data") tasiyan Raft TTF fontlarindan
        // (NotoSemiCondensedRussianRegular / Bold / Roboto-Regular) dinamik SDF olustur.
        // ASLA Font.CreateDynamicFontFromOSFont(...) veya builtin Arial.ttf uzerinde CreateFontAsset cagirma!
        if (_dynamicTmpFallback == null || !_dynamicTmpFromBundledFont)
        {
            Font? bundledSource = TryFindBundledRaftUnicodeFont(preferBold: false)
                                  ?? TryFindBundledRaftUnicodeFont(preferBold: true);
            if (bundledSource != null)
            {
                TMP_FontAsset? created = CreateDynamicSdfTmpFont(bundledSource);
                if (created != null)
                {
                    _dynamicTmpFallback = created;
                    _dynamicTmpFromBundledFont = true;
                    ProcessedTmpFontAssetIds.Clear();
                    TmpFontSupportsTurkishById.Clear();
                }
            }
        }

        // Oncelik 3: Hicbir gomulu dinamik TTF bulunamadiysa (orn. kaynaklar henuz acilmadiysa),
        // OS/Arial uzerinde CreateFontAsset cagirmak yerine Raft'in hazir TMP_FontAsset varligini kullan.
        if (_dynamicTmpFallback == null)
        {
            _dynamicTmpFallback = TryFindBundledRaftTmpFontAsset();
            _dynamicTmpFromBundledFont = false;
        }

        if (_dynamicTmpFallback == null)
        {
            return;
        }

        try
        {
            List<TMP_FontAsset>? globalFallbacks = TMP_Settings.fallbackFontAssets;
            if (globalFallbacks != null && !globalFallbacks.Contains(_dynamicTmpFallback))
            {
                globalFallbacks.Insert(0, _dynamicTmpFallback);
            }
        }
        catch
        {
            // TMP_Settings henuz hazir degilse bir sonraki sahne taramasinda baglanir
        }
    }

    private static TMP_FontAsset? TryFindExistingSharedTurkishTmpFallback()
    {
        try
        {
            List<TMP_FontAsset>? globalFallbacks = TMP_Settings.fallbackFontAssets;
            if (globalFallbacks != null)
            {
                for (int i = 0; i < globalFallbacks.Count; i++)
                {
                    TMP_FontAsset candidate = globalFallbacks[i];
                    if (candidate != null &&
                        string.Equals(candidate.name, SharedTurkishSdfAssetName, StringComparison.Ordinal))
                    {
                        return candidate;
                    }
                }
            }
        }
        catch
        {
            // Resources taramasina gec
        }

        try
        {
            TMP_FontAsset[] loadedTmp = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            for (int i = 0; i < loadedTmp.Length; i++)
            {
                TMP_FontAsset candidate = loadedTmp[i];
                if (candidate != null &&
                    string.Equals(candidate.name, SharedTurkishSdfAssetName, StringComparison.Ordinal))
                {
                    return candidate;
                }
            }
        }
        catch
        {
            // Yoksay
        }

        return null;
    }

    private static TMP_FontAsset? TryFindBundledRaftTmpFontAsset()
    {
        string[] preferredTmpNames =
        {
            "NotoSans-ExtraCondensedSemiBold SDF",
            "calibrib SDF 2",
        };

        try
        {
            List<LanguageSourceData>? sources = LocalizationManager.Sources;
            if (sources != null)
            {
                for (int n = 0; n < preferredTmpNames.Length; n++)
                {
                    string targetName = preferredTmpNames[n];
                    for (int i = 0; i < sources.Count; i++)
                    {
                        LanguageSourceData? src = sources[i];
                        if (src != null && src.FindAsset(targetName) is TMP_FontAsset foundTmp)
                        {
                            return foundTmp;
                        }
                    }
                }
            }

            TMP_FontAsset[] allTmp = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            for (int n = 0; n < preferredTmpNames.Length; n++)
            {
                string targetName = preferredTmpNames[n];
                for (int i = 0; i < allTmp.Length; i++)
                {
                    TMP_FontAsset candidate = allTmp[i];
                    if (candidate != null &&
                        string.Equals(candidate.name, targetName, StringComparison.OrdinalIgnoreCase))
                    {
                        return candidate;
                    }
                }
            }

            return TMP_Settings.defaultFontAsset;
        }
        catch
        {
            return null;
        }
    }

    private static TMP_FontAsset? CreateDynamicSdfTmpFont(Font sourceFont)
    {
        try
        {
            TMP_FontAsset? created = TMP_FontAsset.CreateFontAsset(
                sourceFont,
                samplingPointSize: 44,
                atlasPadding: 5,
                renderMode: GlyphRenderMode.SDFAA,
                atlasWidth: 1024,
                atlasHeight: 1024,
                atlasPopulationMode: AtlasPopulationMode.Dynamic,
                enableMultiAtlasSupport: true);

            if (created == null)
            {
                return null;
            }

            created.name = SharedTurkishSdfAssetName;
            created.hideFlags |= HideFlags.HideAndDontSave;

            if (created.material != null)
            {
                created.material.hideFlags |= HideFlags.HideAndDontSave;
            }

            if (created.atlasTextures != null)
            {
                for (int i = 0; i < created.atlasTextures.Length; i++)
                {
                    if (created.atlasTextures[i] != null)
                    {
                        created.atlasTextures[i].hideFlags |= HideFlags.HideAndDontSave;
                    }
                }
            }

            created.TryAddCharacters(PrewarmCharacterSet, out _);
            Plugin.Log?.LogInfo($"Dinamik SDF Turkce TMP font yedegi olusturuldu (kaynak: {sourceFont.name}).");
            return created;
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogWarning($"TMP dinamik font yedegi olusturulamadi ({sourceFont.name}): {ex.Message}");
            return null;
        }
    }

    private static void ScanAndUpgradeLoadedFontsAndTexts()
    {
        if (_isScanningFonts)
        {
            return;
        }

        _isScanningFonts = true;
        try
        {
            if (SwappedLegacyTextsById.Count > 0)
            {
                PruneDeadLegacyTextEntries();
            }

            if (SwappedTextWriterTmpsById.Count > 0)
            {
                PruneDeadTextWriterTmpEntries();
            }

            EnsureBaseFontsResolved();
            EnsureTmpFallbackCreatedAndAttached();

            if (_dynamicTmpFallback != null)
            {
                TMP_FontAsset[] allTmpFonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
                for (int i = 0; i < allTmpFonts.Length; i++)
                {
                    TMP_FontAsset fa = allTmpFonts[i];
                    if (fa == null)
                    {
                        continue;
                    }

                    AttachFallbackToTmpFont(fa, _dynamicTmpFallback);
                }
            }

            if (I2IntegrationManager.IsTurkishCurrentlyActive())
            {
                Text[] allTexts = Resources.FindObjectsOfTypeAll<Text>();
                for (int i = 0; i < allTexts.Length; i++)
                {
                    UpgradeLegacyTextIfNeeded(allTexts[i]);
                }

                TextWriterObject[] writers = Resources.FindObjectsOfTypeAll<TextWriterObject>();
                for (int i = 0; i < writers.Length; i++)
                {
                    UpgradeTextWriterObjectIfNeeded(writers[i]);
                }
            }
            else
            {
                RestoreOriginalLegacyFonts();
            }
        }
        finally
        {
            _isScanningFonts = false;
        }
    }

    private static Font? ComputeLegacyFontReplacement(Font font)
    {
        if (ReferenceEquals(font, _regularTurkishFont) || ReferenceEquals(font, _boldTurkishFont))
        {
            return null;
        }

        string fontName = font.name ?? string.Empty;

        // ChineseRocks: ALL-CAPS statik/bitmap baslik fontudur ve ğ, ı, İ, ş gliflerini icermez.
        if (fontName.IndexOf("ChineseRocks", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return _boldTurkishFont ?? _regularTurkishFont;
        }

        if (HasAllTurkishGlyphs(font))
        {
            return null;
        }

        bool wantsBold =
            fontName.Equals("calibrib", StringComparison.OrdinalIgnoreCase) ||
            fontName.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) >= 0 ||
            fontName.IndexOf("Black", StringComparison.OrdinalIgnoreCase) >= 0;

        return wantsBold ? (_boldTurkishFont ?? _regularTurkishFont) : _regularTurkishFont;
    }

    private static bool IsBundledRaftFontName(string? fontName)
    {
        if (string.IsNullOrEmpty(fontName))
        {
            return false;
        }

        return string.Equals(fontName, "NotoSemiCondensedRussianRegular", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(fontName, "NotoSemiCondensedRussianBold", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(fontName, "Roboto-Regular", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(fontName, "NotoSans-ExtraCondensedSemiBold", StringComparison.OrdinalIgnoreCase);
    }

    private static Font? TryFindBundledRaftUnicodeFont(bool preferBold)
    {
        string primaryTarget = preferBold ? "NotoSemiCondensedRussianBold" : "NotoSemiCondensedRussianRegular";
        string secondaryTarget = preferBold ? "NotoSans-ExtraCondensedSemiBold" : "Roboto-Regular";

        try
        {
            List<LanguageSourceData>? sources = LocalizationManager.Sources;
            if (sources != null)
            {
                for (int i = 0; i < sources.Count; i++)
                {
                    LanguageSourceData? src = sources[i];
                    if (src == null)
                    {
                        continue;
                    }

                    if (src.FindAsset(primaryTarget) is Font foundPrimary && HasAllTurkishGlyphs(foundPrimary))
                    {
                        return foundPrimary;
                    }
                }
            }

            Font[] loadedFonts = Resources.FindObjectsOfTypeAll<Font>();
            Font? secondaryCandidate = null;

            for (int i = 0; i < loadedFonts.Length; i++)
            {
                Font f = loadedFonts[i];
                if (f == null || !f.dynamic)
                {
                    continue;
                }

                if (string.Equals(f.name, primaryTarget, StringComparison.OrdinalIgnoreCase) && HasAllTurkishGlyphs(f))
                {
                    return f;
                }

                if (secondaryCandidate == null &&
                    string.Equals(f.name, secondaryTarget, StringComparison.OrdinalIgnoreCase) &&
                    HasAllTurkishGlyphs(f))
                {
                    secondaryCandidate = f;
                }
            }

            return secondaryCandidate;
        }
        catch
        {
            return null;
        }
    }

    private static Font? GetBuiltinArialFallback()
    {
        try
        {
            Font? arial = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (arial != null)
            {
                arial.RequestCharactersInTexture(TurkishRequiredGlyphs, 16, FontStyle.Normal);
            }

            return arial;
        }
        catch
        {
            return null;
        }
    }

    private static bool HasAllTurkishGlyphs(Font? font)
    {
        if (font == null)
        {
            return false;
        }

        try
        {
            if (font.dynamic)
            {
                font.RequestCharactersInTexture(TurkishRequiredGlyphs, 16, FontStyle.Normal);
            }

            for (int i = 0; i < TurkishRequiredGlyphs.Length; i++)
            {
                if (!font.HasCharacter(TurkishRequiredGlyphs[i]))
                {
                    return false;
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }
}
