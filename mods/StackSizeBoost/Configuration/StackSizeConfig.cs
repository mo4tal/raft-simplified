using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using RaftSimplified.StackSizeBoost.Core;

namespace RaftSimplified.StackSizeBoost.Configuration;

internal sealed class StackSizeConfig
{
    private readonly object _cacheSync = new();
    private StackBoostSettings? _cachedSettings;
    private bool _cachedEnabled;
    private bool _cachedLogModifiedSummary;

    public ConfigEntry<bool> Enabled { get; }
    public ConfigEntry<string> StackMultiplier { get; }
    public ConfigEntry<bool> RoundToMultipleOfFive { get; }
    public ConfigEntry<int> MaxStackSize { get; }
    public ConfigEntry<int> MinimumBoostedStackSize { get; }
    public ConfigEntry<bool> ExcludeMultiUseItems { get; }
    public ConfigEntry<bool> LogModifiedSummary { get; }

    public ConfigEntry<string> ResourceMultiplier { get; }
    public ConfigEntry<string> FoodMultiplier { get; }
    public ConfigEntry<string> PlaceableMultiplier { get; }
    public ConfigEntry<string> AmmunitionMultiplier { get; }

    public ConfigEntry<string> ExcludedItems { get; }
    public ConfigEntry<string> ItemOverrides { get; }

    public StackSizeConfig(ConfigFile config)
    {
        Enabled = config.Bind(
            "General",
            "Enabled",
            true,
            "Modu etkinleştirir veya devre dışı bırakır.");

        StackMultiplier = config.Bind(
            "General",
            "StackMultiplier",
            "2.5",
            "İstiflenebilir eşyaların (StackSize > 1) genel çarpanı. Varsayılan 2.5 => 20 -> 50, 10 -> 25, 30 -> 75. Nokta ve virgül desteklenir.");

        RoundToMultipleOfFive = config.Bind(
            "General",
            "RoundToMultipleOfFive",
            true,
            "true ise hesaplanan yığın limitlerini temiz 5'in katlarına yuvarlar (örn. 5 -> 15, 20 -> 50).");

        MaxStackSize = config.Bind(
            "General",
            "MaxStackSize",
            250,
            new ConfigDescription(
                "Tek bir slotta izin verilen en yüksek yığın limiti (kayıt/ağ güvenliği için short üst sınırı altındadır).",
                new AcceptableValueRange<int>(20, 9999)));

        MinimumBoostedStackSize = config.Bind(
            "General",
            "MinimumBoostedStackSize",
            0,
            new ConfigDescription(
                "İstiflenebilir eşyalar için isteğe bağlı taban yığın limiti (0 = kapalı; örn. 50 yapılırsa tüm istiflenebilir eşyalar en az 50 olur).",
                new AcceptableValueRange<int>(0, 999)));

        ExcludeMultiUseItems = config.Bind(
            "General",
            "ExcludeMultiUseItems",
            true,
            "true ise dayanıklılığı veya çoklu kullanımı (MaxUses > 1) olan eşyaları korur.");

        LogModifiedSummary = config.Bind(
            "General",
            "LogModifiedSummary",
            true,
            "Eşya katalogu güncellendiğinde BepInEx loguna özet yazar.");

        ResourceMultiplier = config.Bind(
            "Categories",
            "ResourceMultiplier",
            "1.0",
            "Hammadde ve malzeme kategorisi için ek çarpan (genel çarpanla çarpılır).");

        FoodMultiplier = config.Bind(
            "Categories",
            "FoodMultiplier",
            "1.0",
            "Yiyecek ve içecek kategorisi için ek çarpan.");

        PlaceableMultiplier = config.Bind(
            "Categories",
            "PlaceableMultiplier",
            "1.0",
            "Yerleştirilebilir yapı/dekorasyon eşyaları için ek çarpan.");

        AmmunitionMultiplier = config.Bind(
            "Categories",
            "AmmunitionMultiplier",
            "1.0",
            "Ok ve mühimmat (Arrow_*, NetCanister) için ek çarpan.");

        ExcludedItems = config.Bind(
            "Overrides",
            "ExcludedItems",
            string.Empty,
            "Yığın limiti değiştirilmeyecek ItemManager adları (virgülle ayrılmış).");

        ItemOverrides = config.Bind(
            "Overrides",
            "ItemOverrides",
            string.Empty,
            "Eşyaya özel doğrudan yığın limitleri (EsyaAdi:Limit biçiminde virgülle ayrılmış, örn. Plank:100,Plastic:100).");

        RefreshScalarCaches();
    }

    public bool CachedEnabled => _cachedEnabled;
    public bool CachedLogModifiedSummary => _cachedLogModifiedSummary;

    public void InvalidateCache()
    {
        lock (_cacheSync)
        {
            _cachedSettings = null;
            RefreshScalarCaches();
        }
    }

    private void RefreshScalarCaches()
    {
        _cachedEnabled = Enabled.Value;
        _cachedLogModifiedSummary = LogModifiedSummary.Value;
    }

    public StackBoostSettings BuildSettings()
    {
        lock (_cacheSync)
        {
            if (_cachedSettings != null)
            {
                return _cachedSettings;
            }
        }

        float globalMult = StackSizeEngine.ParsePositiveFloat(StackMultiplier.Value, 2.5f, 0.1f, 500f, out _);
        float resMult = StackSizeEngine.ParsePositiveFloat(ResourceMultiplier.Value, 1.0f, 0.1f, 100f, out _);
        float foodMult = StackSizeEngine.ParsePositiveFloat(FoodMultiplier.Value, 1.0f, 0.1f, 100f, out _);
        float placeMult = StackSizeEngine.ParsePositiveFloat(PlaceableMultiplier.Value, 1.0f, 0.1f, 100f, out _);
        float ammoMult = StackSizeEngine.ParsePositiveFloat(AmmunitionMultiplier.Value, 1.0f, 0.1f, 100f, out _);

        HashSet<string> excluded = StackSizeEngine.ParseCsvSet(ExcludedItems.Value);
        Dictionary<string, int> overrides = StackSizeEngine.ParseItemOverrides(ItemOverrides.Value);

        var built = new StackBoostSettings(
            globalMultiplier: globalMult,
            roundToMultipleOfFive: RoundToMultipleOfFive.Value,
            maxStackSize: MaxStackSize.Value,
            minimumBoostedStackSize: MinimumBoostedStackSize.Value,
            excludeMultiUseItems: ExcludeMultiUseItems.Value,
            resourceCategoryMultiplier: resMult,
            foodCategoryMultiplier: foodMult,
            placeableCategoryMultiplier: placeMult,
            ammunitionCategoryMultiplier: ammoMult,
            excludedItems: excluded,
            itemOverrides: overrides);

        lock (_cacheSync)
        {
            _cachedSettings = built;
        }

        return built;
    }

    public void ValidateAndLogWarnings(ManualLogSource log)
    {
        StackSizeEngine.ParsePositiveFloat(StackMultiplier.Value, 2.5f, 0.1f, 500f, out bool wGlobal);
        StackSizeEngine.ParsePositiveFloat(ResourceMultiplier.Value, 1.0f, 0.1f, 100f, out bool wRes);
        StackSizeEngine.ParsePositiveFloat(FoodMultiplier.Value, 1.0f, 0.1f, 100f, out bool wFood);
        StackSizeEngine.ParsePositiveFloat(PlaceableMultiplier.Value, 1.0f, 0.1f, 100f, out bool wPlace);
        StackSizeEngine.ParsePositiveFloat(AmmunitionMultiplier.Value, 1.0f, 0.1f, 100f, out bool wAmmo);

        if (wGlobal) log.LogWarning($"[General] StackMultiplier ('{StackMultiplier.Value}') geçersiz/sınır dışı; güvenli değere çekildi.");
        if (wRes) log.LogWarning($"[Categories] ResourceMultiplier ('{ResourceMultiplier.Value}') geçersiz/sınır dışı; güvenli değere çekildi.");
        if (wFood) log.LogWarning($"[Categories] FoodMultiplier ('{FoodMultiplier.Value}') geçersiz/sınır dışı; güvenli değere çekildi.");
        if (wPlace) log.LogWarning($"[Categories] PlaceableMultiplier ('{PlaceableMultiplier.Value}') geçersiz/sınır dışı; güvenli değere çekildi.");
        if (wAmmo) log.LogWarning($"[Categories] AmmunitionMultiplier ('{AmmunitionMultiplier.Value}') geçersiz/sınır dışı; güvenli değere çekildi.");
    }
}
