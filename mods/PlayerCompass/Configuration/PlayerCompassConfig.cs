using BepInEx.Configuration;
using UnityEngine;

namespace RaftSimplified.PlayerCompass.Configuration;

internal sealed class PlayerCompassConfig
{
    public ConfigEntry<bool> Enabled { get; }
    public ConfigEntry<KeyCode> ToggleCompassKey { get; }
    public ConfigEntry<bool> UseTurkishDirections { get; }
    public ConfigEntry<bool> HideWhenMenuOpen { get; }

    public ConfigEntry<float> CompassScale { get; }
    public ConfigEntry<float> CompassWidth { get; }
    public ConfigEntry<float> TopOffset { get; }
    public ConfigEntry<float> VisibleAngleSpan { get; }
    public ConfigEntry<float> CompassOpacity { get; }
    public ConfigEntry<bool> ShowBackdropStrip { get; }
    public ConfigEntry<bool> ShowMinorFiveDegreeTicks { get; }

    public ConfigEntry<bool> ShowPlayerMarkers { get; }
    public ConfigEntry<bool> ShowRaftMarker { get; }
    public ConfigEntry<float> RaftShowDistanceMeters { get; }
    public ConfigEntry<bool> ShowReceiverMarker { get; }
    public ConfigEntry<bool> ClampOffscreenWaypoints { get; }
    public ConfigEntry<KeyCode> QuickPingKey { get; }
    public ConfigEntry<float> QuickPingMaxDistance { get; }

    public PlayerCompassConfig(ConfigFile config)
    {
        Enabled = config.Bind(
            "General",
            "Enabled",
            true,
            "Oyuncu pusulası (PlayerCompass) modunu etkinleştirir veya devre dışı bırakır.");

        ToggleCompassKey = config.Bind(
            "General",
            "ToggleCompassKey",
            KeyCode.F7,
            "Oyun içinde pusula şeridini anlık açıp kapatma kısayolu (varsayılan F7).");

        UseTurkishDirections = config.Bind(
            "General",
            "UseTurkishDirections",
            true,
            "true ise ana yönleri Türkçe (K, KD, D, GD, G, GB, B, KB) ve hedef adlarını Türkçe (Sal, İşaret, Radyo Kulesi vb.) gösterir; false ise İngilizce (N, NE, E, SE, S, SW, W, NW) kullanır.");

        HideWhenMenuOpen = config.Bind(
            "General",
            "HideWhenMenuOpen",
            false,
            "true ise envanter veya yapı menüsü açıldığında pusulayı gizler (Pause ve ara sahnelerde her zaman otomatik gizlenir).");

        CompassScale = config.Bind(
            "Appearance",
            "CompassScale",
            1.0f,
            new ConfigDescription(
                "Pusula HUD ölçek çarpanı (1.0 = 1080p/1440p/4K otomatik CanvasScaler referans boyutu).",
                new AcceptableValueRange<float>(0.70f, 1.60f)));

        CompassWidth = config.Bind(
            "Appearance",
            "CompassWidth",
            740f,
            new ConfigDescription(
                "1920x1080 referans çözünürlükte yatay pusula şeridi genişliği (piksel).",
                new AcceptableValueRange<float>(460f, 1200f)));

        TopOffset = config.Bind(
            "Appearance",
            "TopOffset",
            14f,
            new ConfigDescription(
                "Ekranın üst kenarından pusula derece göstergesine bırakılan dikey boşluk (piksel).",
                new AcceptableValueRange<float>(4f, 160f)));

        VisibleAngleSpan = config.Bind(
            "Appearance",
            "VisibleAngleSpan",
            195f,
            new ConfigDescription(
                "Pusula şeridinde aynı anda görünen toplam yatay açı aralığı (derece).",
                new AcceptableValueRange<float>(120f, 300f)));

        CompassOpacity = config.Bind(
            "Appearance",
            "CompassOpacity",
            0.96f,
            new ConfigDescription(
                "Pusula genel görünürlük (opaklık) düzeyi.",
                new AcceptableValueRange<float>(0.25f, 1.0f)));

        ShowBackdropStrip = config.Bind(
            "Appearance",
            "ShowBackdropStrip",
            true,
            "Parlak öğle gökyüzü ve deniz parlaması önünde okunabilirliği koruyan ultra-hafif sıcak ahşap/kömür vinyet şeridi gösterir.");

        ShowMinorFiveDegreeTicks = config.Bind(
            "Appearance",
            "ShowMinorFiveDegreeTicks",
            true,
            "15 derecelik ana etiketlerin arasında zarif 5 derecelik ara kadran çizgilerini gösterir.");

        ShowPlayerMarkers = config.Bind(
            "Waypoints",
            "ShowPlayerMarkers",
            true,
            "Co-op takım arkadaşlarının adını ve anlık mesafesini (örn. Ahmet / 24m) şeridin altında gösterir.");

        ShowRaftMarker = config.Bind(
            "Waypoints",
            "ShowRaftMarker",
            true,
            "Saldan ayrılıp adaya veya su altına gittiğinizde Sal yönünü ve mesafesini otomatik gösterir; salın üzerindeyken kalabalık yapmaması için gizlenir.");

        RaftShowDistanceMeters = config.Bind(
            "Waypoints",
            "RaftShowDistanceMeters",
            20f,
            new ConfigDescription(
                "Saldan ayrıldığınızda 'Sal' işaretleyicisinin görünür olacağı eşik mesafe (metre). Titreşimi önlemek için %80 mesafede yumuşakça kapanır.",
                new AcceptableValueRange<float>(8f, 150f)));

        ShowReceiverMarker = config.Bind(
            "Waypoints",
            "ShowReceiverMarker",
            true,
            "Salınızda elektrikli ve anten sinyali aktif bir Alıcı (Reciever) çalışıyorsa kilitlenen hikâye hedefini veya en yakın radar sinyalini pusulada gösterir.");

        ClampOffscreenWaypoints = config.Bind(
            "Waypoints",
            "ClampOffscreenWaypoints",
            false,
            "true ise görüş açısı (şerit) dışındaki hedefleri pusulanın sol/sağ ucuna sabitler; false ise yalnızca şerit açısına giren hedefleri yumuşak kenar sönümlemesiyle gösterir.");

        QuickPingKey = config.Bind(
            "Waypoints",
            "QuickPingKey",
            KeyCode.None,
            "Baktığınız noktaya kişisel hedef işareti (ping) koyma/kaldırma tuşu (varsayılan None = kapalı; örn. Mouse2 veya G atanabilir. Çekiç inşa modunda çakışmayı otomatik önler).");

        QuickPingMaxDistance = config.Bind(
            "Waypoints",
            "QuickPingMaxDistance",
            1500f,
            new ConfigDescription(
                "Kişisel hedef işaretleme (Quick-Ping) maksimum menzili (metre).",
                new AcceptableValueRange<float>(50f, 4000f)));
    }
}
