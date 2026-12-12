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
/// <c>WorldGuid</c> yetkili anahtarıyla, bit-paketlenmiş keşif sisini, sal seyir izini ve pinleri
/// <c>Application.persistentDataPath/RaftSimplified/SeaChart/</c> altında atomik (.tmp + .bak)
/// olarak saklar. Hem Windows hem Linux Proton'da %100 uyumludur.
/// </summary>
internal static class SeaChartWorldStore
{
    private static readonly object Sync = new();
    private static string? _activeWorldKey;
    private static bool _loadedForCurrentWorld;
    private static bool _isAuthoritativeKey;
    private static Guid _currentWorldGuid;
    private static int _currentWorldGuidHash32;

    public static SeaChartWorldState ActiveState { get; } = new();
    public static bool IsLoadedForCurrentWorld => _loadedForCurrentWorld;
    public static Guid CurrentWorldGuid => _currentWorldGuid;
    public static int CurrentWorldGuidHash32 => _currentWorldGuidHash32;

    public static void ResetSession()
    {
        lock (Sync)
        {
            _activeWorldKey = null;
            _loadedForCurrentWorld = false;
            _isAuthoritativeKey = false;
            _currentWorldGuid = Guid.Empty;
            _currentWorldGuidHash32 = 0;
            ActiveState.ResetAll();
        }
    }

    public static void EnsureLoadedForCurrentWorld()
    {
        bool shouldSyncRecipe = false;
        bool recipeLearned = false;

        lock (Sync)
        {
            Guid worldGuid = SaveAndLoad.WorldGuid;
            bool isHost = Raft_Network.IsHost;
            ulong hostSteamId = ResolveHostSteamId();
            string? saveName = SaveAndLoad.CurrentGameFileName;

            string key = WorldKeyResolver.ResolveCanonicalKey(
                worldGuid,
                saveName,
                isHost,
                hostSteamId,
                out bool isAuth);

            int guidHash = WorldKeyResolver.ComputeWorldGuidHash32(worldGuid);

            if (_loadedForCurrentWorld && string.Equals(_activeWorldKey, key, StringComparison.Ordinal))
            {
                _currentWorldGuid = worldGuid;
                _currentWorldGuidHash32 = guidHash;
                return;
            }

            bool transitioningTempToAuth = _loadedForCurrentWorld && !_isAuthoritativeKey && isAuth;
            _activeWorldKey = key;
            _isAuthoritativeKey = isAuth;
            _loadedForCurrentWorld = true;
            _currentWorldGuid = worldGuid;
            _currentWorldGuidHash32 = guidHash;

            if (!transitioningTempToAuth)
            {
                ActiveState.ResetAll();
            }

            ActiveState.Waypoints.SetIdNamespaceSeed(ResolveLocalPinNamespaceSeed());
            ActiveState.Waypoints.ConfigureMaxPins(Plugin.Settings?.Cached.MaxPins ?? WaypointRegistry.DefaultMaxPins);

            bool foundCanonicalOnDisk = LoadOrMergeFromDiskLocked(
                key,
                mergeMonotonically: transitioningTempToAuth,
                expectedGuidForGuard: isAuth ? worldGuid : Guid.Empty);

            bool migratedLegacy = false;
            if (isAuth && (!foundCanonicalOnDisk || !ActiveState.ChartCrafted))
            {
                migratedLegacy = TryMigrateLegacyFilesLocked(key, worldGuid, saveName, isHost, hostSteamId);
            }

            if (transitioningTempToAuth || migratedLegacy)
            {
                FlushToDiskLocked(key);
            }

            shouldSyncRecipe = true;
            recipeLearned = ActiveState.RecipeLearned;
        }

        if (shouldSyncRecipe)
        {
            SeaChartRecipeRegistrar.SyncLearnedStateToMenu(recipeLearned);
        }
    }

    public static void SaveCurrentWorld()
    {
        lock (Sync)
        {
            Guid worldGuid = SaveAndLoad.WorldGuid;
            bool isHost = Raft_Network.IsHost;
            ulong hostSteamId = ResolveHostSteamId();
            string? saveName = SaveAndLoad.CurrentGameFileName;

            string resolvedKey = WorldKeyResolver.ResolveCanonicalKey(
                worldGuid,
                saveName,
                isHost,
                hostSteamId,
                out bool isAuth);

            if (!_loadedForCurrentWorld || string.IsNullOrEmpty(_activeWorldKey))
            {
                _activeWorldKey = resolvedKey;
                _isAuthoritativeKey = isAuth;
                _loadedForCurrentWorld = true;
                _currentWorldGuid = worldGuid;
                _currentWorldGuidHash32 = WorldKeyResolver.ComputeWorldGuidHash32(worldGuid);
            }
            else if (!_isAuthoritativeKey && isAuth)
            {
                // Geçici anahtardan yetkili WorldGuid anahtarına kayıpsız geçiş
                _activeWorldKey = resolvedKey;
                _isAuthoritativeKey = true;
                _currentWorldGuid = worldGuid;
                _currentWorldGuidHash32 = WorldKeyResolver.ComputeWorldGuidHash32(worldGuid);
                LoadOrMergeFromDiskLocked(resolvedKey, mergeMonotonically: true, expectedGuidForGuard: worldGuid);
            }

            FlushToDiskLocked(_activeWorldKey!);
        }
    }

    private static bool TryMigrateLegacyFilesLocked(
        string canonicalKey,
        Guid expectedWorldGuid,
        string? saveName,
        bool isHost,
        ulong hostSteamId)
    {
        List<string> candidates = WorldKeyResolver.BuildLegacyCandidateKeys(saveName, isHost, hostSteamId);
        bool anyMerged = false;

        for (int i = 0; i < candidates.Count; i++)
        {
            string candidateKey = candidates[i];
            if (string.Equals(candidateKey, canonicalKey, StringComparison.Ordinal))
            {
                continue;
            }

            if (LoadOrMergeFromDiskLocked(
                candidateKey,
                mergeMonotonically: true,
                expectedGuidForGuard: expectedWorldGuid,
                rejectConflictingGuid: true))
            {
                anyMerged = true;
            }
        }

        return anyMerged;
    }

    private static string GetWorldFilePath(string key)
    {
        string baseDir = Path.Combine(Application.persistentDataPath, "RaftSimplified", "SeaChart");
        return Path.Combine(baseDir, $"{key}.chart");
    }

    private static bool LoadOrMergeFromDiskLocked(
        string key,
        bool mergeMonotonically,
        Guid expectedGuidForGuard,
        bool rejectConflictingGuid = false)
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
                    return false;
                }
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);

            // Önce çakışan WorldGuid kontrolü: farklı dünyaya ait eski kayıt asla mevcut dünyaya sızamaz
            if (rejectConflictingGuid && expectedGuidForGuard != Guid.Empty)
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;

                    string k = line.Substring(0, eq).Trim();
                    if (string.Equals(k, "WorldGuid", StringComparison.Ordinal))
                    {
                        string v = line.Substring(eq + 1).Trim();
                        if (Guid.TryParse(v, out Guid fileGuid) &&
                            fileGuid != Guid.Empty &&
                            fileGuid != expectedGuidForGuard)
                        {
                            return false;
                        }

                        break;
                    }
                }
            }

            double originX = 0.0;
            double originZ = 0.0;
            int shiftGen = 0;
            bool hasOrigin = false;
            string? fogBase64 = null;
            string? trailWire = null;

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
                        if (mergeMonotonically)
                        {
                            if (v == "1") ActiveState.RecipeLearned = true;
                        }
                        else
                        {
                            ActiveState.RecipeLearned = v == "1";
                        }

                        break;
                    case "ChartCrafted":
                        if (mergeMonotonically)
                        {
                            if (v == "1")
                            {
                                ActiveState.ChartCrafted = true;
                                ActiveState.RecipeLearned = true;
                            }
                        }
                        else
                        {
                            ActiveState.ChartCrafted = v == "1";
                        }

                        break;
                    case "FirstIntro":
                        if (mergeMonotonically)
                        {
                            if (v == "1") ActiveState.FirstCraftIntroSeen = true;
                        }
                        else
                        {
                            ActiveState.FirstCraftIntroSeen = v == "1";
                        }

                        break;
                    case "OriginX":
                        if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out originX))
                        {
                            hasOrigin = true;
                        }

                        break;
                    case "OriginZ":
                        if (double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out originZ))
                        {
                            hasOrigin = true;
                        }

                        break;
                    case "ShiftGen":
                        int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out shiftGen);
                        break;
                    case "ZoomMode":
                        if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float zm))
                        {
                            if (!mergeMonotonically || MathF.Abs(ActiveState.MinimapZoomMode - 1f) < 0.01f)
                            {
                                ActiveState.MinimapZoomMode = zm;
                            }
                        }

                        break;
                    case "Fog":
                        fogBase64 = v;
                        break;
                    case "Trail":
                        trailWire = v;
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

            if (hasOrigin)
            {
                bool currentIsZero = ActiveState.Coordinates.ShiftGeneration == 0 &&
                                     Math.Abs(ActiveState.Coordinates.WorldOriginAbsX) < 0.001 &&
                                     Math.Abs(ActiveState.Coordinates.WorldOriginAbsZ) < 0.001;
                bool diskIsNonZero = shiftGen > 0 || Math.Abs(originX) >= 0.001 || Math.Abs(originZ) >= 0.001;

                if (!mergeMonotonically || (currentIsZero && diskIsNonZero))
                {
                    ActiveState.Coordinates.RestoreSavedOrigin(originX, originZ, shiftGen);
                }
            }

            if (!string.IsNullOrWhiteSpace(fogBase64) || !string.IsNullOrWhiteSpace(trailWire))
            {
                if (!mergeMonotonically || (ActiveState.Fog.RevealedCellCount == 0 && ActiveState.Fog.TrailCount == 0))
                {
                    if (!string.IsNullOrWhiteSpace(fogBase64)) ActiveState.Fog.DeserializeCompactBase64(fogBase64);
                    if (!string.IsNullOrWhiteSpace(trailWire)) ActiveState.Fog.DeserializeTrailCompact(trailWire);
                }
                else
                {
                    var diskFog = new FogOfWarGrid();
                    if (!string.IsNullOrWhiteSpace(fogBase64)) diskFog.DeserializeCompactBase64(fogBase64);
                    if (!string.IsNullOrWhiteSpace(trailWire)) diskFog.DeserializeTrailCompact(trailWire);
                    ActiveState.Fog.MergeFrom(diskFog);
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart dünya kaydı okunamadı: {ex.Message}");
            return false;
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

            var lines = new List<string>(26)
            {
                "# RaftSimplified SeaChart World Store v2",
            };

            if (_currentWorldGuid != Guid.Empty)
            {
                lines.Add($"WorldGuid={_currentWorldGuid:N}");
            }

            lines.Add($"RecipeLearned={(ActiveState.RecipeLearned ? 1 : 0)}");
            lines.Add($"ChartCrafted={(ActiveState.ChartCrafted ? 1 : 0)}");
            lines.Add($"FirstIntro={(ActiveState.FirstCraftIntroSeen ? 1 : 0)}");
            lines.Add(string.Format(CultureInfo.InvariantCulture, "OriginX={0:0.###}", ActiveState.Coordinates.WorldOriginAbsX));
            lines.Add(string.Format(CultureInfo.InvariantCulture, "OriginZ={0:0.###}", ActiveState.Coordinates.WorldOriginAbsZ));
            lines.Add(string.Format(CultureInfo.InvariantCulture, "ShiftGen={0}", ActiveState.Coordinates.ShiftGeneration));
            lines.Add(string.Format(CultureInfo.InvariantCulture, "ZoomMode={0:0}", ActiveState.MinimapZoomMode));
            lines.Add("Fog=" + ActiveState.Fog.SerializeCompactBase64());
            lines.Add("Trail=" + ActiveState.Fog.SerializeTrailCompact());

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

    private static ulong ResolveHostSteamId()
    {
        try
        {
            Raft_Network? net = ComponentManager<Raft_Network>.Value;
            if (net != null && net.HostID.IsValid())
            {
                return net.HostID.Id;
            }
        }
        catch
        {
            // Yoksay
        }

        return 0uL;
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
}
