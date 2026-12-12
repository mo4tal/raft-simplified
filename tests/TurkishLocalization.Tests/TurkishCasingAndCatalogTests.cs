using System.Globalization;
using System.Text.RegularExpressions;
using RaftSimplified.TurkishLocalization.Core;
using Xunit;

namespace TurkishLocalization.Tests;

public class TurkishCasingAndCatalogTests
{
    [Fact]
    public void GlobalCurrentCulture_IsNeverMutatedByTurkishTextCasingOrCatalog()
    {
        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        CultureInfo originalUiCulture = CultureInfo.CurrentUICulture;

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-US");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");

            var catalog = new TranslationCatalog();
            Assert.True(catalog.Count >= 1840);

            string upper = TurkishTextCasing.ToUpperDisplay("İletişim, ışık, yeni dünya, çağrı, şömine");
            string lower = TurkishTextCasing.ToLowerDisplay("İLETİŞİM, IŞIK, YENİ DÜNYA, ÇAĞRI, ŞÖMİNE");
            string title = TurkishTextCasing.ToTitleDisplay("ikinci bölüm: ışık ve iletişim");
            string first = TurkishTextCasing.ToUpperFirstDisplay("inşa çekici");

            Assert.Equal("İLETİŞİM, IŞIK, YENİ DÜNYA, ÇAĞRI, ŞÖMİNE", upper);
            Assert.Equal("iletişim, ışık, yeni dünya, çağrı, şömine", lower);
            Assert.Equal("İkinci Bölüm: Işık Ve İletişim", title);
            Assert.Equal("İnşa çekici", first);

            // Oyun motorunun dahili Ingilizce sabit/varlik aramalari %100 bozulmadan calismali:
            Assert.Equal("en-US", CultureInfo.CurrentCulture.Name);
            Assert.Equal("en-US", CultureInfo.CurrentUICulture.Name);
            Assert.Equal("item_ingot", "ITEM_INGOT".ToLower());
            Assert.Equal("ITEM_INGOT", "item_ingot".ToUpper());
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUiCulture;
        }
    }

    [Fact]
    public void TurkishTextCasing_PreservesRichTextTagsAndI2PlaceholdersIntact()
    {
        string input = "<size=14><color=#FFD27D>İnşa:</color></size> {[ItemX]} için {[ItemCount]} ışık [HOLD] ({0:0.0})";
        string upper = TurkishTextCasing.ToUpperDisplay(input);

        // RichText (<size=14>, <color=...>) ve I2 parametresi ({[ItemX]}) ASLA <SİZE=14> veya {[İTEMX]} olmamali!
        Assert.Contains("<size=14>", upper);
        Assert.Contains("</size>", upper);
        Assert.Contains("<color=#FFD27D>", upper);
        Assert.Contains("</color>", upper);
        Assert.Contains("{[ItemX]}", upper);
        Assert.Contains("{[ItemCount]}", upper);
        Assert.Contains("[HOLD]", upper);
        Assert.Contains("{0:0.0}", upper);
        Assert.Equal("<size=14><color=#FFD27D>İNŞA:</color></size> {[ItemX]} İÇİN {[ItemCount]} IŞIK [HOLD] ({0:0.0})", upper);

        string lower = TurkishTextCasing.ToLowerDisplay("<SIZE=16>{[IncapacitatedPlayer]} IŞIK İPTAL</SIZE>");
        Assert.Equal("<SIZE=16>{[IncapacitatedPlayer]} ışık iptal</SIZE>", lower);
    }

    [Fact]
    public void TurkishTextCasing_ReturnsSameReferenceWhenAlreadyCased()
    {
        const string alreadyUpper = "YENİ DÜNYA VE IŞIK";
        Assert.Same(alreadyUpper, TurkishTextCasing.ToUpperDisplay(alreadyUpper));

        const string alreadyLower = "yeni dünya ve ışık";
        Assert.Same(alreadyLower, TurkishTextCasing.ToLowerDisplay(alreadyLower));
    }

    [Fact]
    public void BuiltInCatalog_HasComprehensiveCoverageNoEmptyValuesAndValidDelimiters()
    {
        var catalog = new TranslationCatalog();
        Assert.True(catalog.Count >= 1840, $"Beklenen >= 1840 terim, bulunan: {catalog.Count}");

        var unbalancedPlaceholderRegex = new Regex(@"\{\[[^\]]*$");

        foreach ((string key, string value) in catalog.Entries)
        {
            Assert.False(string.IsNullOrWhiteSpace(key), "Boş terim anahtarı bulunamaz.");
            Assert.False(string.IsNullOrWhiteSpace(value), $"'{key}' teriminin çevirisi boş olamaz.");
            Assert.DoesNotContain('\t', key);
            Assert.DoesNotContain("  ", value);
            Assert.Equal(value.Trim(), value);
            Assert.DoesNotContain("Varuna Point", value);
            Assert.False(unbalancedPlaceholderRegex.IsMatch(value), $"'{key}' içinde kapanmamış yer tutucu var: {value}");

            // Eşya ve blok açıklamalarında en fazla tek '@' ayırıcısı bulunmalı ve ad kısmı boş olmamalı
            int firstAt = value.IndexOf('@');
            if (firstAt >= 0)
            {
                int lastAt = value.LastIndexOf('@');
                Assert.True(firstAt == lastAt, $"'{key}' içinde birden fazla '@' ayırıcısı var: {value}");
                Assert.True(TranslationCatalog.TrySplitItemTerm(value, out string dispName, out _));
                Assert.False(string.IsNullOrWhiteSpace(dispName), $"'{key}' eşya adı '@' öncesinde boş olamaz.");
            }
        }
    }

    [Fact]
    public void BuiltInCatalog_ContainsAllStoryChaptersVoicelinesAndConsistentBlueprintsAndRecipes()
    {
        var catalog = new TranslationCatalog();

        int voicelineCount = 0;
        foreach (string key in catalog.Entries.Keys)
        {
            if (key.StartsWith("Story/", StringComparison.Ordinal) &&
                key.Contains("/Voiceline/", StringComparison.Ordinal))
            {
                voicelineCount++;
            }
        }

        Assert.Equal(660, voicelineCount);
        Assert.True(catalog.TryGetTranslation("Story/Prologue", out _));
        Assert.True(catalog.TryGetTranslation("Story/Prologue/Prologue", out _));
        Assert.True(catalog.TryGetTranslation("Story/Varuna/Grabber1", out string varunaNote));
        Assert.Contains("Varuna Noktası", varunaNote);
        Assert.True(catalog.TryGetTranslation("Story/Varuna/Voiceline/Grabber1_1", out string varunaVoice));
        Assert.Contains("Varuna Noktası", varunaVoice);

        Assert.True(catalog.TryGetTranslation("Item/SeaChart_Parchment", out string seaChart));
        Assert.StartsWith("Denizci Parşömen Haritası@", seaChart);

        // Taslak ve tarif isimleri hedef eşya/blok adlarıyla birebir örtüşmeli
        Assert.True(catalog.TryGetTranslation("Item/ZiplineTool", out string zipTool));
        Assert.True(catalog.TryGetTranslation("Item/BlueprintZiplineTool", out string zipBp));
        Assert.True(TranslationCatalog.TrySplitItemTerm(zipTool, out string zipToolName, out _));
        Assert.True(TranslationCatalog.TrySplitItemTerm(zipBp, out string zipBpName, out _));
        Assert.Equal($"Taslak: {zipToolName}", zipBpName);

        Assert.True(catalog.TryGetTranslation("Item/ZiplineToolElectric", out string eZipTool));
        Assert.True(catalog.TryGetTranslation("Item/BlueprintZiplineToolElectric", out string eZipBp));
        Assert.True(TranslationCatalog.TrySplitItemTerm(eZipTool, out string eZipToolName, out _));
        Assert.True(TranslationCatalog.TrySplitItemTerm(eZipBp, out string eZipBpName, out _));
        Assert.Equal($"Taslak: {eZipToolName}", eZipBpName);

        foreach ((string key, string value) in catalog.Entries)
        {
            if (!key.StartsWith("Item/Recipe_", StringComparison.Ordinal))
            {
                continue;
            }

            string targetKey = "Item/" + key.Substring("Item/Recipe_".Length);
            Assert.True(catalog.TryGetTranslation(targetKey, out string? targetValue), $"Hedef eksik: {targetKey}");
            Assert.True(TranslationCatalog.TrySplitItemTerm(value, out string recipeName, out _));
            Assert.True(TranslationCatalog.TrySplitItemTerm(targetValue, out string targetName, out _));
            Assert.Equal($"Tarif: {targetName}", recipeName);
        }
    }

    [Theory]
    [InlineData("Game/PickUpX", "{[ItemX]}")]
    [InlineData("Game/HoldToPickupX", "{[ItemX]}")]
    [InlineData("Game/PlantItemX", "{[ItemX]}")]
    [InlineData("Game/PlaceItem", "{[CurrentItem]}")]
    [InlineData("Game/PlaceItemX", "{[ItemX]}")]
    [InlineData("Game/Carry", "{[IncapacitatedPlayer]}")]
    [InlineData("Game/PlaceInBed", "{[CarriedPlayer]}")]
    [InlineData("Game/CollectItemCount", "{[ItemCount]}")]
    [InlineData("Game/ResearchedBy", "{[RemoteSteamID]}")]
    [InlineData("Menu/RaftBuiltBy", "{[RaftBuiltByName]}")]
    [InlineData("Menu/WelcomeToRaft", "{[Gamertag]}")]
    [InlineData("Game/InStock", "{[ItemX]}")]
    [InlineData("Game/TalkToX", "{[ItemX]}")]
    [InlineData("Game/CraftX", "{[ItemX]}")]
    [InlineData("Game/ResearchX", "{[ItemX]}")]
    [InlineData("Game/LearnX", "{[ItemX]}")]
    public void BuiltInCatalog_PreservesAllCriticalI2RuntimeParameterTokens(string term, string requiredPlaceholder)
    {
        var catalog = new TranslationCatalog();
        Assert.True(catalog.TryGetTranslation(term, out string tr));
        Assert.Contains(requiredPlaceholder, tr);
    }

    [Fact]
    public void CatalogLookup_SupportsCaseInsensitiveBackslashAndCustomOverridesWithFallback()
    {
        var catalog = new TranslationCatalog();

        // Doğrudan O(1), büyük-küçük harf duyarsız ve ters eğik çizgi uyumu
        Assert.True(catalog.TryGetTranslation("Menu/NewWorld", out string newWorld));
        Assert.Equal("Yeni Dünya", newWorld);

        Assert.True(catalog.TryGetTranslation("menu/newworld", out string ciHit));
        Assert.Equal("Yeni Dünya", ciHit);

        Assert.True(catalog.TryGetTranslation(@"Item\Plank", out string backslashHit));
        Assert.StartsWith("Kalas@", backslashHit);

        // Bilinmeyen/mod terimi için false dönerek I2 İngilizce fallback zincirine izin verir
        Assert.False(catalog.TryGetTranslation("ThirdPartyMod/UnknownTerm", out _));

        // TSV ve JSON özel geçersiz kılma (override) testi
        const string tsvOverrides =
            "# Yorum satırı\n" +
            "Menu/NewWorld\tYepyeni Sal Dünyası\n" +
            "Custom/Greeting\tMerhaba Kaptan!\\nİyi yolculuklar.\n";

        Dictionary<string, string> parsedTsv = TranslationOverrideSerializer.ParseAuto(tsvOverrides, "overrides.tsv");
        catalog.ResetToBuiltInAndApplyOverrides(parsedTsv);

        Assert.Equal(2, catalog.ActiveOverrideCount);
        Assert.True(catalog.TryGetTranslation("Menu/NewWorld", out string overriddenNewWorld));
        Assert.Equal("Yepyeni Sal Dünyası", overriddenNewWorld);
        Assert.True(catalog.TryGetTranslation("Custom/Greeting", out string customGreeting));
        Assert.Equal("Merhaba Kaptan!\nİyi yolculuklar.", customGreeting);

        const string jsonOverrides = "{\n  // JSON yorum desteği\n  \"Item/Plank\": \"Özel Kalas@Dayanıklı çam kalası.\",\n  \"Menu/Exit\": \"Oyundan Ayrıl\"\n}";
        Dictionary<string, string> parsedJson = TranslationOverrideSerializer.ParseAuto(jsonOverrides, "overrides.json");
        catalog.ResetToBuiltInAndApplyOverrides(parsedJson);

        Assert.Equal(2, catalog.ActiveOverrideCount);
        Assert.True(catalog.TryGetTranslation("Item/Plank", out string jsonPlank));
        Assert.Equal("Özel Kalas@Dayanıklı çam kalası.", jsonPlank);
        Assert.True(catalog.TryGetTranslation("Menu/Exit", out string jsonExit));
        Assert.Equal("Oyundan Ayrıl", jsonExit);
    }

    [Theory]
    [InlineData("Türkçe", true)]
    [InlineData("Turkish", true)]
    [InlineData("turkce", true)]
    [InlineData("tr", true)]
    [InlineData("tr-TR", true)]
    [InlineData("English", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsTurkishLanguageName_RecognizesAllSupportedIdentifiers(string? candidate, bool expected)
    {
        Assert.Equal(expected, TranslationCatalog.IsTurkishLanguageName(candidate));
    }
}
