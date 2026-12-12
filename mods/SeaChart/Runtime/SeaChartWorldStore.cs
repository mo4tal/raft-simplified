using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using RaftSimplified.SeaChart.Core;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

internal sealed class SeaChartWorldState
{
    public bool RecipeLearned { get; set; }
    public bool ChartCrafted { get; set; }
    public bool FirstCraftIntroSeen { get; set; }
    public AbsoluteSeaCoordinates Coordinates { get; } = new();
    public FogOfWarGrid Fog { get; } = new();
    public WaypointRegistry Waypoints { get; } = new();
    public float MinimapZoomMode { get; set; } = 1f; // 0:90m, 1:200m, 2:420m, -1:Gizli

    public void ResetAll()
    {
        RecipeLearned = false;
        ChartCrafted = false;
        FirstCraftIntroSeen = false;
        MinimapZoomMode = 1f;
        Coordinates.Reset();
        Fog.Reset();
        Waypoints.Reset();
    }
}

/// <summary>
/// Vanilla <c>.rgd</c> kayıt dosyasına SIFIR müdahaleyle her dünyaya ait harita açılma durumunu,
/// bit-paketlenmiş keşif sisini, sal seyir izini ve pinleri <c>Application.persistentDataPath/RaftSimplified/SeaChart/</c>
/// altında atomik (.tmp + .bak) olarak saklar. Hem Windows hem Linux Proton'da %100 uyumludur.
/// </summary>
internal static class SeaChartWorldStore
{
    private static readonly object Sync = new();
    private static string? _activeWorldKey;
    private static bool _loadedForCurrentWorld;

    public static SeaChartWorldState ActiveState { get; } = new();
    public static bool IsLoadedForCurrentWorld => _loadedForCurrentWorld;

    public static void ResetSession()
    {
        lock (Sync)
        {
            _activeWorldKey = null;
            _loadedForCurrentWorld = false;
            ActiveState.ResetAll();
        }
    }

    public static void EnsureLoadedForCurrentWorld()
    {
        bool loadedFresh = false;
        bool recipeLearned = false;
        lock (Sync)
        {
            string key = ResolveWorldKey();
            if (_loadedForCurrentWorld && string.Equals(_activeWorldKey, key, StringComparison.Ordinal))
            {
                return;
            }

            _activeWorldKey = key;
            _loadedForCurrentWorld = true;
            ActiveState.ResetAll();
            ActiveState.Waypoints.SetIdNamespaceSeed(ResolveLocalPinNamespaceSeed());
            ActiveState.Waypoints.ConfigureMaxPins(Plugin.Settings?.Cached.MaxPins ?? WaypointRegistry.DefaultMaxPins);

            LoadFromDiskLocked(key);
            loadedFresh = true;
            recipeLearned = ActiveState.RecipeLearned;
        }

        if (loadedFresh)
        {
            SeaChartRecipeRegistrar.SyncLearnedStateToMenu(recipeLearned);
        }
    }

    public static void SaveCurrentWorld()
    {
        lock (Sync)
        {
            if (!_loadedForCurrentWorld || string.IsNullOrEmpty(_activeWorldKey))
            {
                _activeWorldKey = ResolveWorldKey();
                _loadedForCurrentWorld = true;
            }

            FlushToDiskLocked(_activeWorldKey!);
        }
    }

    private static string ResolveWorldKey()
    {
        string rawName = !string.IsNullOrWhiteSpace(SaveAndLoad.CurrentGameFileName)
            ? SaveAndLoad.CurrentGameFileName
            : (Raft_Network.IsHost ? "local_host_world" : "coop_client_world");

        if (!Raft_Network.IsHost)
        {
            Raft_Network? net = ComponentManager<Raft_Network>.Value;
            if (net != null && net.HostID.IsValid())
            {
                rawName = $"{rawName}_{net.HostID.Id}";
            }
        }

        return SanitizeFileKey(rawName);
    }

    private static string GetWorldFilePath(string key)
    {
        string baseDir = Path.Combine(Application.persistentDataPath, "RaftSimplified", "SeaChart");
        return Path.Combine(baseDir, $"{key}.chart");
    }

    private static void LoadFromDiskLocked(string key)
    {
        try
        {
            string path = GetWorldFilePath(key);
            if (!File.Exists(path))
            {
                string bak = path + ".bak";
                if (File.Exists(bak))
                {
                    path = bak;
                }
                else
                {
                    return;
                }
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            double originX = 0.0;
            double originZ = 0.0;
            int shiftGen = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                int eq = line.IndexOf('=');
                if (eq <= 0)
                {
                    continue;
                }

                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim();

                switch (k)
                {
                    case "RecipeLearned":
                        ActiveState.RecipeLearned = v == "1";
                        break;
                    case "ChartCrafted":
                        ActiveState.ChartCrafted = v == "1";
                        break;
                    case "FirstIntro":
                        ActiveState.FirstCraftIntroSeen = v == "1";
                        break;
                    case "OriginX":
                        double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out originX);
                        break;
                    case "OriginZ":
                        double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out originZ);
                        break;
                    case "ShiftGen":
                        int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out shiftGen);
                        break;
                    case "ZoomMode":
                        if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float zm))
                        {
                            ActiveState.MinimapZoomMode = zm;
                        }

                        break;
                    case "Fog":
                        ActiveState.Fog.DeserializeCompactBase64(v);
                        break;
                    case "Trail":
                        ActiveState.Fog.DeserializeTrailCompact(v);
                        break;
                    case "Pin":
                    {
                        string[] parts = v.Split('|');
                        if (parts.Length >= 7 &&
                            int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) &&
                            double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double px) &&
                            double.TryParse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture, out double pz) &&
                            byte.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte icon) &&
                            byte.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte col) &&
                            int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int onCompass))
                        {
                            ActiveState.Waypoints.AddOrUpdate(
                                px,
                                pz,
                                parts[6],
                                (PinIconKind)Math.Clamp((int)icon, 0, 5),
                                col,
                                onCompass != 0,
                                forcedId: id);
                        }

                        break;
                    }
                }
            }

            ActiveState.Coordinates.RestoreSavedOrigin(originX, originZ, shiftGen);
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart dünya kaydı okunamadı: {ex.Message}");
        }
    }

    private static void FlushToDiskLocked(string key)
    {
        try
        {
            string path = GetWorldFilePath(key);
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var lines = new List<string>(24)
            {
                "# RaftSimplified SeaChart World Store v1",
                $"RecipeLearned={(ActiveState.RecipeLearned ? 1 : 0)}",
                $"ChartCrafted={(ActiveState.ChartCrafted ? 1 : 0)}",
                $"FirstIntro={(ActiveState.FirstCraftIntroSeen ? 1 : 0)}",
                string.Format(CultureInfo.InvariantCulture, "OriginX={0:0.###}", ActiveState.Coordinates.WorldOriginAbsX),
                string.Format(CultureInfo.InvariantCulture, "OriginZ={0:0.###}", ActiveState.Coordinates.WorldOriginAbsZ),
                string.Format(CultureInfo.InvariantCulture, "ShiftGen={0}", ActiveState.Coordinates.ShiftGeneration),
                string.Format(CultureInfo.InvariantCulture, "ZoomMode={0:0}", ActiveState.MinimapZoomMode),
                "Fog=" + ActiveState.Fog.SerializeCompactBase64(),
                "Trail=" + ActiveState.Fog.SerializeTrailCompact(),
            };

            IReadOnlyList<SeaChartPin> pins = ActiveState.Waypoints.Pins;
            for (int i = 0; i < pins.Count; i++)
            {
                SeaChartPin p = pins[i];
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "Pin={0}|{1:0.##}|{2:0.##}|{3}|{4}|{5}|{6}",
                    p.Id,
                    p.AbsX,
                    p.AbsZ,
                    (byte)p.Icon,
                    p.ColorIndex,
                    p.ShowOnCompass ? 1 : 0,
                    p.Label));
            }

            string tmp = path + ".tmp";
            string bak = path + ".bak";
            File.WriteAllLines(tmp, lines, Encoding.UTF8);
            if (File.Exists(path))
            {
                try
                {
                    File.Replace(tmp, path, bak, ignoreMetadataErrors: true);
                }
                catch
                {
                    File.Copy(path, bak, overwrite: true);
                    File.Delete(path);
                    File.Move(tmp, path);
                }
            }
            else
            {
                File.Move(tmp, path);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart dünya kaydı yazılamadı: {ex.Message}");
        }
    }

    private static ushort ResolveLocalPinNamespaceSeed()
    {
        try
        {
            Network_Player? local = ComponentManager<Network_Player>.Value;
            ulong rawId = local != null ? local.steamID.Id : 0uL;
            if (rawId == 0uL)
            {
                rawId = Steamworks.SteamUser.GetSteamID().m_SteamID;
            }

            if (rawId == 0uL)
            {
                return 0;
            }

            // 14-bit kalıcı tuzak; 0 değerinden kaçın ki tüm oyuncular yerel sıra 1'den çakışmasın
            ushort folded = (ushort)((rawId ^ (rawId >> 14) ^ (rawId >> 28)) & 0x3FFFu);
            return folded == 0 ? (ushort)1 : folded;
        }
        catch
        {
            return 1;
        }
    }

    private static string SanitizeFileKey(string raw)
    {
        char[] chars = raw.Trim().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            char c = chars[i];
            if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-'))
            {
                chars[i] = '_';
            }
        }

        string clean = new string(chars);
        return clean.Length > 72 ? clean.Substring(0, 72) : clean;
    }
}
