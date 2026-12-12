using System;
using System.Collections.Generic;
using System.Text;

namespace RaftSimplified.MobHealthBar.Core;

/// <summary>
/// Bir yaratık türü için isimlendirme, kategori ve baş üstü referans yüksekliği profili.
/// </summary>
public readonly struct CreatureDescriptor
{
    public CreatureDescriptor(
        int speciesCode,
        MobCategory category,
        string turkishName,
        string englishName,
        float baselineHeight,
        float minHeight,
        float maxHeight,
        float headPadding)
    {
        SpeciesCode = speciesCode;
        Category = category;
        TurkishName = turkishName;
        EnglishName = englishName;
        BaselineHeight = baselineHeight;
        MinHeight = minHeight;
        MaxHeight = maxHeight;
        HeadPadding = headPadding;
    }

    public int SpeciesCode { get; }

    public MobCategory Category { get; }

    public string TurkishName { get; }

    public string EnglishName { get; }

    public float BaselineHeight { get; }

    public float MinHeight { get; }

    public float MaxHeight { get; }

    public float HeadPadding { get; }

    public string GetDisplayName(MobLanguageMode languageMode)
    {
        return languageMode == MobLanguageMode.English ? EnglishName : TurkishName;
    }

    public float ClampMeasuredHeight(float measuredLocalHeight, float scaleMultiplier)
    {
        float safeScale = float.IsNaN(scaleMultiplier) || float.IsInfinity(scaleMultiplier) || scaleMultiplier <= 0.05f
            ? 1f
            : Math.Clamp(scaleMultiplier, 0.25f, 4f);

        float minScaled = MinHeight * safeScale;
        float maxScaled = MaxHeight * safeScale;
        float baseScaled = BaselineHeight * safeScale;
        float padScaled = HeadPadding * safeScale;

        if (float.IsNaN(measuredLocalHeight) || float.IsInfinity(measuredLocalHeight) || measuredLocalHeight <= 0.05f)
        {
            return baseScaled + padScaled;
        }

        float clampedBody = Math.Clamp(measuredLocalHeight, minScaled, maxScaled);
        return clampedBody + padScaled;
    }
}

/// <summary>
/// Raft'ın <c>AI_NetworkBehaviourType</c> değerleri, bağımsız <c>Seagull</c> sınıfı ve bilinmeyen/modlu
/// yaratıklar için sıfır tahsisatlı isim, kategori ve boy yüksekliği kataloğu.
/// Asla <c>CultureInfo.CurrentCulture</c> değiştirmez.
/// </summary>
public static class CreatureCatalog
{
    /// <summary>
    /// <c>Seagull</c> sınıfı <c>AI_NetworkBehaviour</c> türevi olmadığından ayrılmış özel tür kodu.
    /// </summary>
    public const int SeagullSpeciesCode = -100;

    /// <summary>
    /// Bilinmeyen veya modlarla eklenmiş yaratıklar için özel tür kodu.
    /// </summary>
    public const int UnknownSpeciesCode = -999;

    // AI_NetworkBehaviourType tam tamsayı karşılıkları (Assembly-CSharp.dll doğrulamalı)
    public const int TypeStoneBird = 0;
    public const int TypePufferFish = 1;
    public const int TypeNone = 2;
    public const int TypeLlama = 3;
    public const int TypeGoat = 4;
    public const int TypeChicken = 5;
    public const int TypeBoar = 6;
    public const int TypeRat = 7;
    public const int TypeShark = 8;
    public const int TypeTest = 9;
    public const int TypeBear = 10;
    public const int TypeMamaBear = 11;
    public const int TypeBugSwarmBee = 12;
    public const int TypePig = 13;
    public const int TypeStoneBirdCaravan = 14;
    public const int TypeButlerBot = 15;
    public const int TypeRatTangaroa = 16;
    public const int TypeBossVaruna = 17;
    public const int TypeAnglerFish = 18;
    public const int TypePolarBear = 19;
    public const int TypeRoach = 20;
    public const int TypePuffin = 21;
    public const int TypeDolphin = 22;
    public const int TypeWhale = 23;
    public const int TypeBirdPack = 24;
    public const int TypeTurtle = 25;
    public const int TypeStingray = 26;
    public const int TypeHyena = 30;
    public const int TypeHyenaBoss = 31;
    public const int TypeFirstNpc = 32;
    public const int TypeLastNpc = 47;

    private const int MaxFallbackCacheEntries = 128;

    private static readonly Dictionary<int, CreatureDescriptor> KnownByCode = BuildKnownTable();
    private static readonly Dictionary<string, string> FallbackNameCache = new(StringComparer.Ordinal);
    private static readonly object FallbackLock = new();

    private static readonly CreatureDescriptor ExcludedDescriptor = new(
        TypeNone,
        MobCategory.Excluded,
        string.Empty,
        string.Empty,
        1.0f,
        0.5f,
        2.0f,
        0.2f);

    private static readonly CreatureDescriptor DefaultHostileDescriptor = new(
        UnknownSpeciesCode,
        MobCategory.Hostile,
        "Yaratık",
        "Creature",
        1.35f,
        0.55f,
        3.20f,
        0.24f);

    public static CreatureDescriptor ResolveSeagull()
    {
        return KnownByCode[SeagullSpeciesCode];
    }

    public static CreatureDescriptor ResolveByBehaviourType(int behaviourTypeValue, string? rawFallbackName = null)
    {
        if (behaviourTypeValue >= TypeFirstNpc && behaviourTypeValue <= TypeLastNpc)
        {
            return ExcludedDescriptor;
        }

        if (KnownByCode.TryGetValue(behaviourTypeValue, out CreatureDescriptor descriptor))
        {
            return descriptor;
        }

        string formatted = FormatFallbackCreatureName(rawFallbackName);
        if (string.IsNullOrEmpty(formatted))
        {
            return DefaultHostileDescriptor;
        }

        return new CreatureDescriptor(
            UnknownSpeciesCode,
            MobCategory.Hostile,
            formatted,
            formatted,
            DefaultHostileDescriptor.BaselineHeight,
            DefaultHostileDescriptor.MinHeight,
            DefaultHostileDescriptor.MaxHeight,
            DefaultHostileDescriptor.HeadPadding);
    }

    /// <summary>
    /// Bilinmeyen veya modlu sınıf/prefab adlarını temiz, okunaklı başlık biçimine dönüştürür.
    /// Örn. <c>"AI_NetworkBehaviour_GiantCrab(Clone)"</c> -> <c>"Giant Crab"</c>.
    /// Sonuçları sınırlı boyutta önbelleğe alarak tekrarlı tahsisatı önler.
    /// </summary>
    public static string FormatFallbackCreatureName(string? rawName)
    {
        if (string.IsNullOrWhiteSpace(rawName))
        {
            return string.Empty;
        }

        string key = rawName!;
        lock (FallbackLock)
        {
            if (FallbackNameCache.TryGetValue(key, out string? cached))
            {
                return cached;
            }
        }

        ReadOnlySpan<char> span = key.AsSpan().Trim();
        span = StripKnownAffixes(span);

        if (span.IsEmpty)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(span.Length + 4);
        bool prevWasSeparator = true;
        bool prevWasLower = false;
        bool prevWasUpper = false;

        for (int i = 0; i < span.Length; i++)
        {
            char c = span[i];
            if (c == '_' || c == '-' || c == '.' || char.IsWhiteSpace(c))
            {
                if (sb.Length > 0 && sb[sb.Length - 1] != ' ')
                {
                    sb.Append(' ');
                }

                prevWasSeparator = true;
                prevWasLower = false;
                prevWasUpper = false;
                continue;
            }

            if (c == '(' || c == '[')
            {
                break;
            }

            bool isUpper = char.IsUpper(c);
            bool isLower = char.IsLower(c);
            bool isDigit = char.IsDigit(c);
            bool nextIsLower = (i + 1 < span.Length) && char.IsLower(span[i + 1]);

            if (sb.Length > 0 && sb[sb.Length - 1] != ' ')
            {
                if ((isUpper && prevWasLower) ||
                    (isUpper && prevWasUpper && nextIsLower) ||
                    (isDigit && (prevWasLower || prevWasUpper)))
                {
                    sb.Append(' ');
                    prevWasSeparator = true;
                }
            }

            if (prevWasSeparator && isLower)
            {
                sb.Append(ToInvariantOrTurkishSafeUpper(c));
            }
            else
            {
                sb.Append(c);
            }

            prevWasSeparator = false;
            prevWasLower = isLower;
            prevWasUpper = isUpper;
        }

        while (sb.Length > 0 && (sb[sb.Length - 1] == ' ' || char.IsDigit(sb[sb.Length - 1])))
        {
            // Sondaki klon numaralarını ("Boar 01" -> "Boar") nazikçe temizle, ancak tek kelime sayıysa bırak
            if (char.IsDigit(sb[sb.Length - 1]))
            {
                int spaceIdx = -1;
                for (int j = sb.Length - 1; j >= 0; j--)
                {
                    if (sb[j] == ' ')
                    {
                        spaceIdx = j;
                        break;
                    }

                    if (!char.IsDigit(sb[j]))
                    {
                        break;
                    }
                }

                if (spaceIdx > 0)
                {
                    sb.Length = spaceIdx;
                    continue;
                }

                break;
            }

            sb.Length--;
        }

        string formattedResult = sb.ToString();

        lock (FallbackLock)
        {
            if (FallbackNameCache.Count >= MaxFallbackCacheEntries)
            {
                FallbackNameCache.Clear();
            }

            FallbackNameCache[key] = formattedResult;
        }

        return formattedResult;
    }

    private static ReadOnlySpan<char> StripKnownAffixes(ReadOnlySpan<char> span)
    {
        string[] suffixes = { "(Clone)", "_Prefab", "Prefab", "_AI", "_Entity", "_Network" };
        bool changed = true;
        while (changed && !span.IsEmpty)
        {
            changed = false;
            span = span.Trim();
            for (int i = 0; i < suffixes.Length; i++)
            {
                ReadOnlySpan<char> sfx = suffixes[i].AsSpan();
                if (span.Length > sfx.Length && span.EndsWith(sfx, StringComparison.OrdinalIgnoreCase))
                {
                    span = span.Slice(0, span.Length - sfx.Length).TrimEnd('_').Trim();
                    changed = true;
                }
            }
        }

        string[] prefixes =
        {
            "AI_NetworkBehaviour_",
            "AI_NetworkBehavior_",
            "AI_StateMachine_",
            "AI_Statemachine_",
            "Network_Entity_",
            "Object_AI_",
            "Object_",
            "Enemy_",
            "Monster_",
            "Mob_",
            "AI_",
        };

        changed = true;
        while (changed && !span.IsEmpty)
        {
            changed = false;
            for (int i = 0; i < prefixes.Length; i++)
            {
                ReadOnlySpan<char> pfx = prefixes[i].AsSpan();
                if (span.Length > pfx.Length && span.StartsWith(pfx, StringComparison.OrdinalIgnoreCase))
                {
                    span = span.Slice(pfx.Length).TrimStart('_').Trim();
                    changed = true;
                }
            }
        }

        return span;
    }

    private static char ToInvariantOrTurkishSafeUpper(char c)
    {
        return c switch
        {
            'i' => 'I',
            'ı' => 'I',
            'ç' => 'Ç',
            'ğ' => 'Ğ',
            'ö' => 'Ö',
            'ş' => 'Ş',
            'ü' => 'Ü',
            _ => char.ToUpperInvariant(c),
        };
    }

    private static Dictionary<int, CreatureDescriptor> BuildKnownTable()
    {
        return new Dictionary<int, CreatureDescriptor>(32)
        {
            // Bağımsız Seagull sınıfı
            [SeagullSpeciesCode] = new(
                SeagullSpeciesCode,
                MobCategory.Hostile,
                "Martı",
                "Seagull",
                baselineHeight: 0.52f,
                minHeight: 0.35f,
                maxHeight: 0.85f,
                headPadding: 0.22f),

            // Saldırgan / Vahşi Yaratıklar
            [TypeShark] = new(
                TypeShark,
                MobCategory.Hostile,
                "Köpekbalığı",
                "Shark",
                baselineHeight: 0.78f,
                minHeight: 0.55f,
                maxHeight: 1.35f,
                headPadding: 0.26f),

            [TypeStoneBird] = new(
                TypeStoneBird,
                MobCategory.Hostile,
                "Çığlıkçı Kuş",
                "Screecher",
                baselineHeight: 1.25f,
                minHeight: 0.85f,
                maxHeight: 1.90f,
                headPadding: 0.28f),

            [TypeStoneBirdCaravan] = new(
                TypeStoneBirdCaravan,
                MobCategory.Hostile,
                "Beyaz Çığlıkçı Kuş",
                "White Screecher",
                baselineHeight: 1.25f,
                minHeight: 0.85f,
                maxHeight: 1.90f,
                headPadding: 0.28f),

            [TypePufferFish] = new(
                TypePufferFish,
                MobCategory.Hostile,
                "Balon Balığı",
                "Poison-Puffer",
                baselineHeight: 0.48f,
                minHeight: 0.30f,
                maxHeight: 0.85f,
                headPadding: 0.20f),

            [TypeBoar] = new(
                TypeBoar,
                MobCategory.Hostile,
                "Yaban Domuzu",
                "Warthog",
                baselineHeight: 1.22f,
                minHeight: 0.90f,
                maxHeight: 1.75f,
                headPadding: 0.24f),

            [TypePig] = new(
                TypePig,
                MobCategory.Hostile,
                "Çamur Domuzu",
                "Mudhog",
                baselineHeight: 1.15f,
                minHeight: 0.85f,
                maxHeight: 1.65f,
                headPadding: 0.24f),

            [TypeRat] = new(
                TypeRat,
                MobCategory.Hostile,
                "Sinsi Sıçan",
                "Lurker",
                baselineHeight: 0.58f,
                minHeight: 0.35f,
                maxHeight: 0.95f,
                headPadding: 0.20f),

            [TypeRatTangaroa] = new(
                TypeRatTangaroa,
                MobCategory.Hostile,
                "Laboratuvar Sıçanı",
                "Lab Lurker",
                baselineHeight: 0.62f,
                minHeight: 0.38f,
                maxHeight: 1.00f,
                headPadding: 0.20f),

            [TypeBear] = new(
                TypeBear,
                MobCategory.Hostile,
                "Ayı",
                "Bear",
                baselineHeight: 1.85f,
                minHeight: 1.35f,
                maxHeight: 2.60f,
                headPadding: 0.28f),

            [TypePolarBear] = new(
                TypePolarBear,
                MobCategory.Hostile,
                "Kutup Ayısı",
                "Polar Bear",
                baselineHeight: 1.95f,
                minHeight: 1.40f,
                maxHeight: 2.70f,
                headPadding: 0.28f),

            [TypeAnglerFish] = new(
                TypeAnglerFish,
                MobCategory.Hostile,
                "Fener Balığı",
                "Anglerfish",
                baselineHeight: 0.92f,
                minHeight: 0.60f,
                maxHeight: 1.45f,
                headPadding: 0.24f),

            [TypeButlerBot] = new(
                TypeButlerBot,
                MobCategory.Hostile,
                "Hizmetçi Robot",
                "Butler-Bot",
                baselineHeight: 1.75f,
                minHeight: 1.30f,
                maxHeight: 2.25f,
                headPadding: 0.26f),

            [TypeRoach] = new(
                TypeRoach,
                MobCategory.Hostile,
                "Buz Böceği",
                "Scuttler",
                baselineHeight: 0.55f,
                minHeight: 0.35f,
                maxHeight: 0.95f,
                headPadding: 0.20f),

            [TypeHyena] = new(
                TypeHyena,
                MobCategory.Hostile,
                "Sırtlan",
                "Hyena",
                baselineHeight: 1.30f,
                minHeight: 0.95f,
                maxHeight: 1.85f,
                headPadding: 0.24f),

            // Boss / Alfa Yaratıklar
            [TypeMamaBear] = new(
                TypeMamaBear,
                MobCategory.Boss,
                "Anne Ayı",
                "Mama Bear",
                baselineHeight: 2.85f,
                minHeight: 2.20f,
                maxHeight: 3.90f,
                headPadding: 0.36f),

            [TypeBossVaruna] = new(
                TypeBossVaruna,
                MobCategory.Boss,
                "Gergedan Köpekbalığı",
                "Rhino Shark",
                baselineHeight: 2.65f,
                minHeight: 1.90f,
                maxHeight: 3.80f,
                headPadding: 0.38f),

            [TypeHyenaBoss] = new(
                TypeHyenaBoss,
                MobCategory.Boss,
                "Alfa Sırtlan",
                "Alpha",
                baselineHeight: 2.25f,
                minHeight: 1.65f,
                maxHeight: 3.20f,
                headPadding: 0.34f),

            // Evcil / Barışçıl Hayvanlar
            [TypeLlama] = new(
                TypeLlama,
                MobCategory.Domestic,
                "Lama",
                "Llama",
                baselineHeight: 1.68f,
                minHeight: 1.25f,
                maxHeight: 2.20f,
                headPadding: 0.26f),

            [TypeGoat] = new(
                TypeGoat,
                MobCategory.Domestic,
                "Keçi",
                "Goat",
                baselineHeight: 1.12f,
                minHeight: 0.80f,
                maxHeight: 1.55f,
                headPadding: 0.22f),

            [TypeChicken] = new(
                TypeChicken,
                MobCategory.Domestic,
                "Tavuk",
                "Clucker",
                baselineHeight: 0.58f,
                minHeight: 0.38f,
                maxHeight: 0.90f,
                headPadding: 0.20f),

            // Hariç Tutulan Ortam / Test / Sürü Nesneleri
            [TypeNone] = ExcludedDescriptor,
            [TypeTest] = ExcludedDescriptor,
            [TypeBugSwarmBee] = ExcludedDescriptor,
            [TypePuffin] = ExcludedDescriptor,
            [TypeDolphin] = ExcludedDescriptor,
            [TypeWhale] = ExcludedDescriptor,
            [TypeBirdPack] = ExcludedDescriptor,
            [TypeTurtle] = ExcludedDescriptor,
            [TypeStingray] = ExcludedDescriptor,
        };
    }
}
