using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using RaftSimplified.BarrelLootBoost.Core;
using UnityEngine;

namespace RaftSimplified.BarrelLootBoost.Runtime;

/// <summary>
/// Vanilla .rgd kayit dosyalarina hic dokunmadan her dunya icin Kurtarma XP ve
/// acilan Ufuk Konvoyu Lore bolumlerini yan dosyada atomik olarak saklar.
/// </summary>
internal static class WorldProgressStore
{
    private sealed class WorldRecord
    {
        public int TotalBarrels;
        public int SalvageXp;
        public uint LoreMask;
    }

    private static readonly object Sync = new();
    private static readonly Dictionary<string, WorldRecord> Records = new(StringComparer.OrdinalIgnoreCase);
    private static bool _loadedFromDisk;
    private static string _activeWorldKey = string.Empty;
    private static Guid _cachedWorldGuid = Guid.Empty;
    private static string _cachedWorldGuidKey = string.Empty;
    private static string _cachedRawFileName = string.Empty;
    private static string _cachedSanitizedFileName = string.Empty;

    public static string ResolveCurrentWorldKey()
    {
        try
        {
            Guid currentGuid = SaveAndLoad.WorldGuid;
            if (currentGuid != Guid.Empty)
            {
                if (currentGuid == _cachedWorldGuid && _cachedWorldGuidKey.Length > 0)
                {
                    return _cachedWorldGuidKey;
                }

                string formatted = currentGuid.ToString("N");
                _cachedWorldGuid = currentGuid;
                _cachedWorldGuidKey = formatted;
                return formatted;
            }

            string rawName = SaveAndLoad.CurrentGameFileName;
            if (!string.IsNullOrWhiteSpace(rawName))
            {
                if (string.Equals(rawName, _cachedRawFileName, StringComparison.Ordinal) &&
                    _cachedSanitizedFileName.Length > 0)
                {
                    return _cachedSanitizedFileName;
                }

                string clean = SanitizeKey(rawName);
                _cachedRawFileName = rawName;
                _cachedSanitizedFileName = clean;
                return clean;
            }
        }
        catch
        {
            // Sahne henüz yüklenmemişse güvenli varsayılana düş.
        }

        return "default_world";
    }

    public static void EnsureActiveWorldLoaded(BarrelRollTracker tracker)
    {
        string key = ResolveCurrentWorldKey();
        if (_loadedFromDisk && string.Equals(_activeWorldKey, key, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        lock (Sync)
        {
            EnsureDiskLoadedLocked();
            if (string.Equals(_activeWorldKey, key, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            _activeWorldKey = key;
            if (Records.TryGetValue(key, out WorldRecord? rec) && rec != null)
            {
                tracker.RestorePersistentProgress(rec.TotalBarrels, rec.SalvageXp, rec.LoreMask);
            }
        }
    }

    public static void SaveCurrentProgress(BarrelRollTracker tracker)
    {
        string key = ResolveCurrentWorldKey();
        RollStatsSnapshot snap = tracker.GetSnapshot();

        lock (Sync)
        {
            EnsureDiskLoadedLocked();
            _activeWorldKey = key;
            if (!Records.TryGetValue(key, out WorldRecord? rec) || rec == null)
            {
                rec = new WorldRecord();
                Records[key] = rec;
            }

            rec.TotalBarrels = Math.Max(rec.TotalBarrels, snap.TotalBarrels);
            rec.SalvageXp = Math.Max(rec.SalvageXp, snap.SalvageXp);
            rec.LoreMask |= snap.UnlockedLoreMask;

            FlushToDiskLocked();
        }
    }

    public static void ResetActiveWorldProgress(BarrelRollTracker tracker)
    {
        string key = ResolveCurrentWorldKey();
        lock (Sync)
        {
            EnsureDiskLoadedLocked();
            Records.Remove(key);
            FlushToDiskLocked();
        }

        tracker.Reset(preserveWorldProgress: false);
    }

    public static void ResetSessionKey()
    {
        lock (Sync)
        {
            _activeWorldKey = string.Empty;
            _cachedWorldGuid = Guid.Empty;
            _cachedWorldGuidKey = string.Empty;
            _cachedRawFileName = string.Empty;
            _cachedSanitizedFileName = string.Empty;
        }
    }

    private static string GetStoreFilePath()
    {
        string root = Application.persistentDataPath;
        if (string.IsNullOrWhiteSpace(root))
        {
            root = BepInEx.Paths.ConfigPath;
        }

        return Path.Combine(root, "RaftSimplified_ConvoyProgress.tsv");
    }

    private static void EnsureDiskLoadedLocked()
    {
        if (_loadedFromDisk)
        {
            return;
        }

        _loadedFromDisk = true;
        try
        {
            string path = GetStoreFilePath();
            if (!File.Exists(path))
            {
                return;
            }

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                string[] cols = line.Split('\t');
                if (cols.Length < 4)
                {
                    continue;
                }

                string key = SanitizeKey(cols[0]);
                if (key.Length == 0)
                {
                    continue;
                }

                if (int.TryParse(cols[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int barrels) &&
                    int.TryParse(cols[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int xp) &&
                    uint.TryParse(cols[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint mask))
                {
                    Records[key] = new WorldRecord
                    {
                        TotalBarrels = Math.Max(0, barrels),
                        SalvageXp = Math.Max(0, xp),
                        LoreMask = mask,
                    };
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Dunya ilerleme dosyasi okunamadi: {ex.Message}");
        }
    }

    private static void FlushToDiskLocked()
    {
        try
        {
            string path = GetStoreFilePath();
            string? dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var lines = new List<string>(Records.Count + 1)
            {
                "# WorldKey\tTotalBarrels\tSalvageXp\tLoreMask",
            };

            foreach (KeyValuePair<string, WorldRecord> kv in Records)
            {
                lines.Add(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}\t{1}\t{2}\t{3}",
                    kv.Key,
                    kv.Value.TotalBarrels,
                    kv.Value.SalvageXp,
                    kv.Value.LoreMask));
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
            Plugin.Log?.LogDebug($"Dunya ilerleme dosyasi yazilamadi: {ex.Message}");
        }
    }

    private static string SanitizeKey(string raw)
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

        return new string(chars);
    }
}
