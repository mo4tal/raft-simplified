using BepInEx.Configuration;
using RaftSimplified.RaftQoL.Core;
using UnityEngine;

namespace RaftSimplified.RaftQoL.Configuration;

internal readonly struct CachedSortRuntimeOptions
{
    public CachedSortRuntimeOptions(
        bool enabled,
        bool enableSortButton,
        KeyCode sortHotkey,
        float sortButtonOffsetX,
        float sortButtonOffsetY)
    {
        Enabled = enabled;
        EnableSortButton = enableSortButton;
        SortHotkey = sortHotkey;
        SortButtonOffsetX = sortButtonOffsetX;
        SortButtonOffsetY = sortButtonOffsetY;
    }

    public bool Enabled { get; }

    public bool EnableSortButton { get; }

    public KeyCode SortHotkey { get; }

    public float SortButtonOffsetX { get; }

    public float SortButtonOffsetY { get; }
}

internal sealed class RaftQoLConfig
{
    private readonly object _cacheSync = new();
    private ArmoredDefenseOptions? _cachedDefenseOptions;
    private CachedSortRuntimeOptions _cachedSortOptions;

    public ConfigEntry<bool> Enabled { get; }

    public ConfigEntry<bool> MergePickupNotifications { get; }
    public ConfigEntry<float> MinMergeableNotificationAlpha { get; }

    public ConfigEntry<bool> EnableArmoredBlockDefense { get; }
    public ConfigEntry<float> ArmoredEffectiveHealthMultiplier { get; }
    public ConfigEntry<bool> IncludeReinforcedFoundations { get; }
    public ConfigEntry<bool> IncludeSolidTier3Foundations { get; }
    public ConfigEntry<bool> BroadcastGlobalAttackAlerts { get; }
    public ConfigEntry<bool> MirrorAttackAlertsToChat { get; }
    public ConfigEntry<float> GlobalAttackAlertCooldownSeconds { get; }

    public ConfigEntry<bool> EnablePlayerInventorySortButton { get; }
    public ConfigEntry<bool> TopUpHotbarStacksOnSort { get; }
    public ConfigEntry<bool> IncludeHotbarInFullSort { get; }
    public ConfigEntry<KeyCode> InventorySortHotkey { get; }
    public ConfigEntry<float> SortButtonOffsetX { get; }
    public ConfigEntry<float> SortButtonOffsetY { get; }

    public RaftQoLConfig(ConfigFile config)
    {
        Enabled = config.Bind(
            "General",
            "Enabled",
            true,
            "RaftQoL modunu etkinleştirir veya devre dışı bırakır.");

        MergePickupNotifications = config.Bind(
            "PickupNotifications",
            "MergePickupNotifications",
            true,
            "Varil, ağ, kanca ve genel eşya toplama sırasında +1 +1 +1 bildirimlerini tek satırda (+3, +5 vb.) birleştirir.");

        MinMergeableNotificationAlpha = config.Bind(
            "PickupNotifications",
            "MinMergeableNotificationAlpha",
            0.08f,
            new ConfigDescription(
                "Ekrandaki mevcut bildirimin birleştirilebilir kabul edileceği minimum görünürlük eşiği.",
                new AcceptableValueRange<float>(0.01f, 0.95f)));

        EnableArmoredBlockDefense = config.Bind(
            "ArmoredDefense",
            "EnableArmoredBlockDefense",
            true,
            "Zırhlandırılmış ve güçlendirilmiş sal zeminlerinin saldırı altındayken 2 kat dayanıklı olmasını sağlar.");

        ArmoredEffectiveHealthMultiplier = config.Bind(
            "ArmoredDefense",
            "ArmoredEffectiveHealthMultiplier",
            2.0f,
            new ConfigDescription(
                "Zırhlı/sağlam sal zeminlerinin köpekbalığı vb. saldırılar karşısındaki efektif can çarpanı (2.0 = 2 kat can).",
                new AcceptableValueRange<float>(1.0f, 10.0f)));

        IncludeReinforcedFoundations = config.Bind(
            "ArmoredDefense",
            "IncludeReinforcedFoundations",
            true,
            "Metal zırhlı temelleri (FoundationArmor / Block.Reinforced) kapsar.");

        IncludeSolidTier3Foundations = config.Bind(
            "ArmoredDefense",
            "IncludeSolidTier3Foundations",
            true,
            "Sağlam ahşap temelleri ve gelişmiş toplama ağlarını (Solid Foundation / Advanced Collection Net) kapsar.");

        BroadcastGlobalAttackAlerts = config.Bind(
            "ArmoredDefense",
            "BroadcastGlobalAttackAlerts",
            true,
            "Köpekbalığı sal temelini ısırmaya başladığında tüm oyunculara soğuma korumalı global savunma uyarısı gönderir.");

        MirrorAttackAlertsToChat = config.Bind(
            "ArmoredDefense",
            "MirrorAttackAlertsToChat",
            false,
            "false (önerilen): BarrelLootBoost sağ üst bildirim kartı varsa saldırı uyarılarını yalnızca sağ üstte gösterir; sohbet kutusunu kirletmez.");

        GlobalAttackAlertCooldownSeconds = config.Bind(
            "ArmoredDefense",
            "GlobalAttackAlertCooldownSeconds",
            22.0f,
            new ConfigDescription(
                "Global saldırı uyarıları arasındaki minimum bekleme süresi (saniye).",
                new AcceptableValueRange<float>(5.0f, 300.0f)));

        EnablePlayerInventorySortButton = config.Bind(
            "InventorySort",
            "EnablePlayerInventorySortButton",
            true,
            "Oyuncu envanterine (Tab) sandıklardaki vanilla görünümlü Sırala (Sort) butonunu ekler.");

        TopUpHotbarStacksOnSort = config.Bind(
            "InventorySort",
            "TopUpHotbarStacksOnSort",
            true,
            "Sıralama sırasında hotbar'daki aletlerin yerini bozmadan yarım malzeme yığınlarını çantadan tamamlar.");

        IncludeHotbarInFullSort = config.Bind(
            "InventorySort",
            "IncludeHotbarInFullSort",
            false,
            "false (önerilen) ise hotbar düzeniniz korunur ve yalnızca çanta yuvaları sıralanır.");

        InventorySortHotkey = config.Bind(
            "InventorySort",
            "InventorySortHotkey",
            KeyCode.None,
            "Envanter açıkken isteğe bağlı klavye sıralama tuşu (varsayılan None = yalnızca buton).");

        SortButtonOffsetX = config.Bind(
            "InventorySort",
            "SortButtonOffsetX",
            0f,
            "Oyuncu envanteri Sırala butonu için ek X konum ince ayarı (piksel).");

        SortButtonOffsetY = config.Bind(
            "InventorySort",
            "SortButtonOffsetY",
            0f,
            "Oyuncu envanteri Sırala butonu için ek Y konum ince ayarı (piksel).");

        RefreshSortCache();
    }

    public CachedSortRuntimeOptions SortRuntimeOptions => _cachedSortOptions;

    public void InvalidateCache()
    {
        lock (_cacheSync)
        {
            _cachedDefenseOptions = null;
            RefreshSortCache();
        }
    }

    private void RefreshSortCache()
    {
        _cachedSortOptions = new CachedSortRuntimeOptions(
            enabled: Enabled.Value,
            enableSortButton: EnablePlayerInventorySortButton.Value,
            sortHotkey: InventorySortHotkey.Value,
            sortButtonOffsetX: SortButtonOffsetX.Value,
            sortButtonOffsetY: SortButtonOffsetY.Value);
    }

    /// <summary>
    /// Block.Damage sıcak yolunda her vuruşta yeni nesne tahsis etmemek için önbelleğe alınmış seçenekleri döndürür.
    /// </summary>
    public ArmoredDefenseOptions GetDefenseOptions()
    {
        lock (_cacheSync)
        {
            if (_cachedDefenseOptions != null)
            {
                return _cachedDefenseOptions;
            }
        }

        var built = new ArmoredDefenseOptions(
            enabled: Enabled.Value && EnableArmoredBlockDefense.Value,
            effectiveHealthMultiplier: ArmoredEffectiveHealthMultiplier.Value,
            includeReinforcedFoundations: IncludeReinforcedFoundations.Value,
            includeSolidTier3Foundations: IncludeSolidTier3Foundations.Value,
            globalAlertCooldownSeconds: GlobalAttackAlertCooldownSeconds.Value);

        lock (_cacheSync)
        {
            _cachedDefenseOptions = built;
        }

        return built;
    }
}
