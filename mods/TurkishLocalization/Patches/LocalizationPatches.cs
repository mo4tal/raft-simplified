using System;
using System.Collections;
using HarmonyLib;
using I2.Loc;
using RaftSimplified.TurkishLocalization.Core;
using RaftSimplified.TurkishLocalization.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RaftSimplified.TurkishLocalization.Patches;

[HarmonyPatch]
internal static class LocalizationPatches
{
    /// <summary>
    /// Thread.CurrentThread.CurrentCulture'in tr-TR'ye gecmesini kesin olarak engeller.
    /// Aksi halde oyun motorundaki Ingilizce enum/varlik isimlerinde "I".ToLower() -> "ı" hatasi olusur.
    /// </summary>
    [HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.EnableChangingCultureInfo), new[] { typeof(bool) })]
    [HarmonyPrefix]
    private static void PreventGlobalCultureMutationPrefix(ref bool bEnable)
    {
        if (Plugin.Settings != null && Plugin.Settings.CachedEnabled)
        {
            bEnable = false;
        }
    }

    private static bool _isUpdatingSources;

    /// <summary>
    /// I2.Loc kaynaklari her guncellendiginde Türkçe sutununu ve font eslemelerini otomatik ekler.
    /// InitializeIfNeeded() -> UpdateSources() sirasinda mCurrentLanguage henuz null oldugundan
    /// cift katmanli yeniden-giris (re-entrancy) kilidi ile StackOverflowException kesin olarak onlenir.
    /// </summary>
    [HarmonyPatch(typeof(LocalizationManager), nameof(LocalizationManager.UpdateSources), new Type[0])]
    [HarmonyPostfix]
    private static void UpdateSourcesPostfix()
    {
        if (_isUpdatingSources || I2IntegrationManager.IsUpdatingSources)
        {
            return;
        }

        _isUpdatingSources = true;
        try
        {
            I2IntegrationManager.HandleUpdateSourcesPostfix();
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"UpdateSources Postfix hatasi: {ex.Message}");
        }
        finally
        {
            _isUpdatingSources = false;
        }
    }

    /// <summary>
    /// Türkçe dil seciliyken O(1) karma tablosu uzerinden sifir kare-basi tahsisatla terim cozumler;
    /// sozlukte bulunmayan ozel/mod terimlerinde I2'nin varsayilan Ingilizce yedegine duser.
    /// </summary>
    [HarmonyPatch(
        typeof(LocalizationManager),
        nameof(LocalizationManager.TryGetTranslation),
        new[]
        {
            typeof(string),
            typeof(string),
            typeof(bool),
            typeof(int),
            typeof(bool),
            typeof(bool),
            typeof(GameObject),
            typeof(string),
        },
        new[]
        {
            ArgumentType.Normal,
            ArgumentType.Out,
            ArgumentType.Normal,
            ArgumentType.Normal,
            ArgumentType.Normal,
            ArgumentType.Normal,
            ArgumentType.Normal,
            ArgumentType.Normal,
        })]
    [HarmonyPrefix]
    private static bool TryGetTranslationFastPathPrefix(
        string Term,
        ref string? Translation,
        bool applyParameters,
        GameObject? localParametersRoot,
        string? overrideLanguage,
        ref bool __result)
    {
        if (Plugin.Settings == null || !Plugin.Settings.CachedEnabled || string.IsNullOrEmpty(Term))
        {
            return true;
        }

        bool wantsTurkish = overrideLanguage != null
            ? TranslationCatalog.IsTurkishLanguageName(overrideLanguage)
            : I2IntegrationManager.IsTurkishCurrentlyActive();

        if (!wantsTurkish)
        {
            return true;
        }

        if (I2IntegrationManager.TryResolveFontTermForTurkish(Term, out string fontName))
        {
            Translation = fontName;
            __result = true;
            return false;
        }

        if (!Plugin.Catalog.TryGetTranslation(Term, out string resolved))
        {
            return true;
        }

        if (applyParameters && resolved.IndexOf("{[", StringComparison.Ordinal) >= 0)
        {
            LocalizationManager.ApplyLocalizationParams(ref resolved, localParametersRoot);
        }

        Translation = resolved;
        __result = true;
        return false;
    }

    /// <summary>
    /// Localize.OnLocalize icinde PrimaryTermModifier (ToUpper / ToLower / ToUpperFirst / ToTitle)
    /// uygulanmadan hemen once yalnizca goruntu metnine tr-TR harf donusumu uygular (i -> İ, ı -> I).
    /// Yalnizca root == Localize.CurrentLocalizeComponent.gameObject eslestiginde calisarak
    /// erken cikis yapan bilesenlerden kalan bayat CurrentLocalizeComponent etkisini engeller.
    /// </summary>
    [HarmonyPatch(
        typeof(LocalizationManager),
        nameof(LocalizationManager.ApplyLocalizationParams),
        new[] { typeof(string), typeof(GameObject), typeof(bool) },
        new[] { ArgumentType.Ref, ArgumentType.Normal, ArgumentType.Normal })]
    [HarmonyPostfix]
    private static void ApplyTurkishDisplayCasingPostfix(ref string? translation, GameObject? root)
    {
        Localize? activeLoc = Localize.CurrentLocalizeComponent;
        if (translation == null ||
            root == null ||
            activeLoc == null ||
            !ReferenceEquals(root, activeLoc.gameObject) ||
            !I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            return;
        }

        switch (activeLoc.PrimaryTermModifier)
        {
            case Localize.TermModification.ToUpper:
                translation = TurkishTextCasing.ToUpperDisplay(translation);
                break;
            case Localize.TermModification.ToLower:
                translation = TurkishTextCasing.ToLowerDisplay(translation);
                break;
            case Localize.TermModification.ToUpperFirst:
                translation = TurkishTextCasing.ToUpperFirstDisplay(translation);
                break;
            case Localize.TermModification.ToTitle:
                translation = TurkishTextCasing.ToTitleDisplay(translation);
                break;
        }
    }

    /// <summary>
    /// Vanilla Localize.OnLocalize icindeki !FindTarget() erken donusunde CurrentLocalizeComponent'in
    /// sifirlanmadan kalmasini temizler.
    /// </summary>
    [HarmonyPatch(typeof(Localize), nameof(Localize.OnLocalize), new[] { typeof(bool) })]
    [HarmonyFinalizer]
    private static Exception? ClearStaleCurrentLocalizeFinalizer(Exception? __exception)
    {
        Localize.CurrentLocalizeComponent = null;
        return __exception;
    }

    /// <summary>
    /// TextMeshProUGUI uzerinde FontStyles.UpperCase ([AA]) aciksa TMP'nin dahili ASCII
    /// buyutmeye dusup 'i' harfini 'I' yapmamasi icin metni onceden tr-TR kurallariyla buyutur.
    /// </summary>
    [HarmonyPatch(
        typeof(LocalizeTarget_TextMeshPro_UGUI),
        nameof(LocalizeTarget_TextMeshPro_UGUI.DoLocalize),
        new[] { typeof(Localize), typeof(string), typeof(string) })]
    [HarmonyPrefix]
    private static void TmpUguiDoLocalizePrefix(LocalizeTarget_TextMeshPro_UGUI __instance, ref string? mainTranslation)
    {
        if (mainTranslation == null || __instance == null || __instance.mTarget == null || !I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            return;
        }

        FontStyles style = __instance.mTarget.fontStyle;
        if ((style & FontStyles.UpperCase) != 0)
        {
            mainTranslation = TurkishTextCasing.ToUpperDisplay(mainTranslation);
        }
        else if ((style & FontStyles.LowerCase) != 0)
        {
            mainTranslation = TurkishTextCasing.ToLowerDisplay(mainTranslation);
        }
    }

    [HarmonyPatch(
        typeof(LocalizeTarget_TextMeshPro_Label),
        nameof(LocalizeTarget_TextMeshPro_Label.DoLocalize),
        new[] { typeof(Localize), typeof(string), typeof(string) })]
    [HarmonyPrefix]
    private static void TmpLabelDoLocalizePrefix(LocalizeTarget_TextMeshPro_Label __instance, ref string? mainTranslation)
    {
        if (mainTranslation == null || __instance == null || __instance.mTarget == null || !I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            return;
        }

        FontStyles style = __instance.mTarget.fontStyle;
        if ((style & FontStyles.UpperCase) != 0)
        {
            mainTranslation = TurkishTextCasing.ToUpperDisplay(mainTranslation);
        }
        else if ((style & FontStyles.LowerCase) != 0)
        {
            mainTranslation = TurkishTextCasing.ToLowerDisplay(mainTranslation);
        }
    }

    /// <summary>
    /// Dinamik olusturulan klasik UnityEngine.UI.Text bilesenlerinde (bildirimler, sohbet,
    /// tarif listesi satirlari, etkilesim ipuclari) statik/eksik glifli fontlari O(1) ile yukseltir.
    /// </summary>
    [HarmonyPatch(typeof(Text), "OnEnable", new Type[0])]
    [HarmonyPostfix]
    private static void LegacyTextOnEnablePostfix(Text __instance)
    {
        if (Plugin.Settings != null &&
            Plugin.Settings.CachedEnabled &&
            Plugin.Settings.CachedEnableFontFallback &&
            I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            FontFallbackManager.UpgradeLegacyTextIfNeeded(__instance);
        }
    }

    /// <summary>
    /// Sonradan metni Turkce ozel karakter icerecek sekilde guncellenen klasik UnityEngine.UI.Text
    /// bilesenlerini yukseltir; bos veya sayisal/ASCII metinlerde 0 B tahsisatla hizli cikis yapar.
    /// </summary>
    [HarmonyPatch(typeof(Text), nameof(Text.text), MethodType.Setter)]
    [HarmonyPostfix]
    private static void LegacyTextSetTextPostfix(Text __instance, string? value)
    {
        if (string.IsNullOrEmpty(value) ||
            Plugin.Settings == null ||
            !Plugin.Settings.CachedEnabled ||
            !Plugin.Settings.CachedEnableFontFallback ||
            !LegacyTextFontPolicy.ContainsTurkishSpecificCharacters(value) ||
            !I2IntegrationManager.IsTurkishCurrentlyActive() ||
            FontFallbackManager.IsLegacyTextAlreadyUpgraded(__instance))
        {
            return;
        }

        FontFallbackManager.UpgradeLegacyTextIfNeeded(__instance);
    }

    /// <summary>
    /// I2.Loc klasik UnityEngine.UI.Text bilesenini sonradan yerellestirdiginde veya font
    /// terimini uyguladiginda Türkçe glif/overflow destegini gunceller; slot/sayici bilesenleri
    /// LegacyTextFontPolicy tarafindan korunmaya devam eder.
    /// </summary>
    [HarmonyPatch(
        typeof(LocalizeTarget_UnityUI_Text),
        nameof(LocalizeTarget_UnityUI_Text.DoLocalize),
        new[] { typeof(Localize), typeof(string), typeof(string) })]
    [HarmonyPostfix]
    private static void UnityUiTextDoLocalizePostfix(LocalizeTarget_UnityUI_Text __instance)
    {
        if (__instance != null &&
            __instance.mTarget != null &&
            Plugin.Settings != null &&
            Plugin.Settings.CachedEnabled &&
            Plugin.Settings.CachedEnableFontFallback &&
            I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            FontFallbackManager.UpgradeLegacyTextIfNeeded(__instance.mTarget);
        }
    }

    /// <summary>
    /// Ahsap tabela ve trofe yazilarinin (TextWriterObject.textMesh — TMPro.TextMeshPro)
    /// Turkce aktifken keskin dinamik SDF font yedegine gecisini saglar.
    /// </summary>
    [HarmonyPatch(typeof(TextWriterObject), "Start", new Type[0])]
    [HarmonyPostfix]
    private static void TextWriterObjectStartPostfix(TextWriterObject __instance)
    {
        FontFallbackManager.UpgradeTextWriterObjectIfNeeded(__instance);
    }

    [HarmonyPatch(typeof(TextWriterObject), nameof(TextWriterObject.SetText), new[] { typeof(string), typeof(bool) })]
    [HarmonyPostfix]
    private static void TextWriterObjectSetTextPostfix(TextWriterObject __instance)
    {
        FontFallbackManager.UpgradeTextWriterObjectIfNeeded(__instance);
    }

    [HarmonyPatch(typeof(TextWriterObject), nameof(TextWriterObject.SetTextFiltered), new[] { typeof(string) })]
    [HarmonyPostfix]
    private static void TextWriterObjectSetTextFilteredPostfix(TextWriterObject __instance)
    {
        FontFallbackManager.UpgradeTextWriterObjectIfNeeded(__instance);
    }

    /// <summary>
    /// ItemManager esyalarini ilk kez yukledigi anda (ItemsLoaded: false -> true)
    /// tum Item_Base.settings_Inventory.DisplayName ve Description alanlarini tek seferde yerellestirir.
    /// </summary>
    [HarmonyPatch(typeof(ItemManager), "LoadAllItems", new Type[0])]
    [HarmonyPrefix]
    private static void ItemManagerLoadAllItemsPrefix(out bool __state)
    {
        __state = !ItemManager.ItemsLoaded;
    }

    [HarmonyPatch(typeof(ItemManager), "LoadAllItems", new Type[0])]
    [HarmonyPostfix]
    private static void ItemManagerLoadAllItemsPostfix(bool __state)
    {
        if (__state && ItemManager.ItemsLoaded && I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            I2IntegrationManager.LocalizeLoadedItemsIfReady();
        }
    }

    /// <summary>
    /// ItemManager.PreloadAllItems() arka plan coroutine'i tamamlandiginda (ItemsLoaded == true)
    /// aktif dil Türkçe ise tum Item_Base esyalarinin Ad/Aciklama alanlarini yerellestirir.
    /// </summary>
    [HarmonyPatch(typeof(ItemManager), nameof(ItemManager.PreloadAllItems), new Type[0])]
    [HarmonyPostfix]
    private static void ItemManagerPreloadAllItemsPostfix(ref IEnumerator __result)
    {
        if (__result == null)
        {
            return;
        }

        __result = WrapPreloadAllItems(__result);
    }

    private static IEnumerator WrapPreloadAllItems(IEnumerator inner)
    {
        while (inner.MoveNext())
        {
            yield return inner.Current;
        }

        if (ItemManager.ItemsLoaded && I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            I2IntegrationManager.LocalizeLoadedItemsIfReady();
        }
    }

    /// <summary>
    /// Ana menude Settings basladiginda esyalar zaten yuklenmisse ve aktif dil Türkçe ise
    /// DisplayName/Description alanlarini gunceller; ItemManager.GetAllItems() cagirmayarak
    /// arka plandaki PreloadAllItems() coroutine'i ile liste yarisini engeller.
    /// </summary>
    [HarmonyPatch(typeof(Settings), nameof(Settings.Start), new Type[0])]
    [HarmonyPostfix]
    private static void SettingsStartPostfix()
    {
        if (ItemManager.ItemsLoaded && I2IntegrationManager.IsTurkishCurrentlyActive())
        {
            I2IntegrationManager.LocalizeLoadedItemsIfReady();
        }
    }
}
