using BepInEx.Configuration;
using RaftSimplified.RaftQoL.Core;
using UnityEngine;

namespace RaftSimplified.RaftQoL.Configuration;

internal sealed class RaftQoLConfig
{
    public ConfigEntry<bool> Enabled { get; }

    public ConfigEntry<bool> MergePickupNotifications { get; }
    public ConfigEntry<float> MinMergeableNotificationAlpha { get; }

    public ConfigEntry<bool> EnableArmoredBlockDefense { get; }
    public ConfigEntry<float> ArmoredEffectiveHealthMultiplier { get; }
    public ConfigEntry<bool> IncludeReinforcedFoundations { get; }
    public ConfigEntry<bool> IncludeSolidTier3Foundations { get; }
    public ConfigEntry<bool> BroadcastGlobalAttackAlerts { get; }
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
            "RaftQoL modunu etkinlestirir veya devre disi birakir.");

        MergePickupNotifications = config.Bind(
            "PickupNotifications",
            "MergePickupNotifications",
            true,
            "Varil, ag, kanca ve genel lootlama sirasinda +1 +1 +1 bildirimlerini tek satirda (+3, +5 vb.) birlestirir.");

        MinMergeableNotificationAlpha = config.Bind(
            "PickupNotifications",
            "MinMergeableNotificationAlpha",
            0.08f,
            new ConfigDescription(
                "Ekrandaki mevcut bildirimin birlestirilebilir kabul edilecegi minimum gorunurluk esigi.",
                new AcceptableValueRange<float>(0.01f, 0.95f)));

        EnableArmoredBlockDefense = config.Bind(
            "ArmoredDefense",
            "EnableArmoredBlockDefense",
            true,
            "Zirhlandirilmis ve guclendirilmis sal zeminlerinin saldiri altindayken 2 kat dayanikli olmasini saglar.");

        ArmoredEffectiveHealthMultiplier = config.Bind(
            "ArmoredDefense",
            "ArmoredEffectiveHealthMultiplier",
            2.0f,
            new ConfigDescription(
                "Zirhli/saglam sal zeminlerinin kopekbaligi vb. saldirilar karsisindaki efektif can carpani (2.0 = 2 kat can).",
                new AcceptableValueRange<float>(1.0f, 10.0f)));

        IncludeReinforcedFoundations = config.Bind(
            "ArmoredDefense",
            "IncludeReinforcedFoundations",
            true,
            "Metal zirhli temelleri (FoundationArmor / Block.Reinforced) kapsar.");

        IncludeSolidTier3Foundations = config.Bind(
            "ArmoredDefense",
            "IncludeSolidTier3Foundations",
            true,
            "Saglam ahsap temelleri ve gelismis toplama aglarini (Solid Foundation / Advanced Collection Net) kapsar.");

        BroadcastGlobalAttackAlerts = config.Bind(
            "ArmoredDefense",
            "BroadcastGlobalAttackAlerts",
            true,
            "Kopekbaligi sal temelini isirmaya basladiginda tum oyunculara soguma korumali global savunma uyarisi gonderir.");

        GlobalAttackAlertCooldownSeconds = config.Bind(
            "ArmoredDefense",
            "GlobalAttackAlertCooldownSeconds",
            22.0f,
            new ConfigDescription(
                "Global saldiri uyarilari arasindaki minimum bekleme suresi (saniye).",
                new AcceptableValueRange<float>(5.0f, 300.0f)));

        EnablePlayerInventorySortButton = config.Bind(
            "InventorySort",
            "EnablePlayerInventorySortButton",
            true,
            "Oyuncu envanterine (Tab) sandiklardaki vanilla gorunumlu Sirala (Sort) butonunu ekler.");

        TopUpHotbarStacksOnSort = config.Bind(
            "InventorySort",
            "TopUpHotbarStacksOnSort",
            true,
            "Siralama sirasinda hotbar'daki aletlerin yerini bozmadan yarim malzeme yiginlarini cantadan tamamlar.");

        IncludeHotbarInFullSort = config.Bind(
            "InventorySort",
            "IncludeHotbarInFullSort",
            false,
            "false (onerilen) ise hotbar duzeniniz korunur ve yalnizca canta slotlari siralanir.");

        InventorySortHotkey = config.Bind(
            "InventorySort",
            "InventorySortHotkey",
            KeyCode.None,
            "Envanter acikken istege bagli klavye siralama tusu (varsayilan None = yalnizca buton).");

        SortButtonOffsetX = config.Bind(
            "InventorySort",
            "SortButtonOffsetX",
            0f,
            "Oyuncu envanteri Sirala butonu icin ek X konum ince ayari (piksel).");

        SortButtonOffsetY = config.Bind(
            "InventorySort",
            "SortButtonOffsetY",
            0f,
            "Oyuncu envanteri Sirala butonu icin ek Y konum ince ayari (piksel).");
    }

    public ArmoredDefenseOptions BuildDefenseOptions()
    {
        return new ArmoredDefenseOptions(
            enabled: Enabled.Value && EnableArmoredBlockDefense.Value,
            effectiveHealthMultiplier: ArmoredEffectiveHealthMultiplier.Value,
            includeReinforcedFoundations: IncludeReinforcedFoundations.Value,
            includeSolidTier3Foundations: IncludeSolidTier3Foundations.Value,
            globalAlertCooldownSeconds: GlobalAttackAlertCooldownSeconds.Value);
    }
}
