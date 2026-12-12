using System;
using System.Reflection;
using HarmonyLib;
using RaftSimplified.SeaChart.Core;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// İsteğe bağlı <c>CrewStatusHud</c> modunun <c>CrewStatusExternalApi.TryGetPlayerSummary</c> metodunu
/// tek seferlik <see cref="Delegate.CreateDelegate"/> önbelleğiyle (0 B/frame) bağlar;
/// kurulu değilse vanilla <see cref="Network_Player"/> sağlık/baygınlık verisine düşer.
/// </summary>
internal static class CrewEmergencyBridge
{
    private const float VanillaCriticalHealthThreshold = 0.15f;
    private const int LabelCacheCapacity = 16;

    private delegate bool TryGetPlayerSummaryDelegate(
        ulong steamId,
        out float hpNormalized,
        out bool isDowned,
        out bool isCritical);

    private struct CachedEmergencyLabelSlot
    {
        public ulong SteamId;
        public bool GlyphSupported;
        public string? BaseName;
        public string? FormattedLabel;
    }

    private static bool _bindAttempted;
    private static TryGetPlayerSummaryDelegate? _externalTryGetSummary;
    private static readonly CachedEmergencyLabelSlot[] LabelCache = new CachedEmergencyLabelSlot[LabelCacheCapacity];
    private static int _labelCacheCount;

    public static bool TryResolveRemotePlayerState(
        Network_Player? remote,
        out float hpNormalized,
        out bool isDowned,
        out bool isCritical)
    {
        if (remote == null)
        {
            hpNormalized = 1f;
            isDowned = false;
            isCritical = false;
            return false;
        }

        EnsureDelegateBound();
        ulong steamId = remote.steamID.Id;
        if (_externalTryGetSummary != null &&
            steamId != 0 &&
            _externalTryGetSummary(steamId, out hpNormalized, out isDowned, out isCritical))
        {
            return true;
        }

        bool vanillaDead = remote.PlayerScript != null && remote.PlayerScript.IsDead;
        float vanillaHp = (remote.Stats != null && remote.Stats.stat_health != null)
            ? Mathf.Clamp01(remote.Stats.stat_health.NormalValue)
            : (vanillaDead ? 0f : 1f);

        // Co-op başlangıcında henüz senkronlanmamış/bayat 0 HP değerini asla baygın (downed) veya kritik sayma
        if (!vanillaDead && vanillaHp <= 0f)
        {
            vanillaHp = 1f;
        }

        hpNormalized = vanillaHp;
        isDowned = vanillaDead;
        isCritical = !isDowned && vanillaHp <= VanillaCriticalHealthThreshold;
        return true;
    }

    public static string GetCachedEmergencyLabel(ulong steamId, string? baseName, bool supportsWarningGlyph)
    {
        string safeName = string.IsNullOrWhiteSpace(baseName) ? "Arkadaş" : baseName!;
        for (int i = 0; i < _labelCacheCount; i++)
        {
            ref CachedEmergencyLabelSlot slot = ref LabelCache[i];
            if (slot.SteamId == steamId &&
                slot.GlyphSupported == supportsWarningGlyph &&
                string.Equals(slot.BaseName, safeName, StringComparison.Ordinal))
            {
                return slot.FormattedLabel!;
            }
        }

        string formatted = SeaChartAtmosphereMath.FormatEmergencyPlayerLabel(safeName, supportsWarningGlyph);
        if (_labelCacheCount < LabelCacheCapacity)
        {
            LabelCache[_labelCacheCount++] = new CachedEmergencyLabelSlot
            {
                SteamId = steamId,
                GlyphSupported = supportsWarningGlyph,
                BaseName = safeName,
                FormattedLabel = formatted,
            };
        }
        else
        {
            // Sabit halka yuvasını güncelle (sınırsız büyüme yok)
            LabelCache[0] = new CachedEmergencyLabelSlot
            {
                SteamId = steamId,
                GlyphSupported = supportsWarningGlyph,
                BaseName = safeName,
                FormattedLabel = formatted,
            };
        }

        return formatted;
    }

    public static void ResetSession()
    {
        Array.Clear(LabelCache, 0, LabelCache.Length);
        _labelCacheCount = 0;
    }

    private static void EnsureDelegateBound()
    {
        if (_bindAttempted)
        {
            return;
        }

        _bindAttempted = true;
        try
        {
            Type? apiType = AccessTools.TypeByName("RaftSimplified.CrewStatusHud.Runtime.CrewStatusExternalApi");
            MethodInfo? method = apiType?.GetMethod(
                "TryGetPlayerSummary",
                BindingFlags.Public | BindingFlags.Static,
                binder: null,
                types: new[]
                {
                    typeof(ulong),
                    typeof(float).MakeByRefType(),
                    typeof(bool).MakeByRefType(),
                    typeof(bool).MakeByRefType(),
                },
                modifiers: null);

            if (method != null && method.ReturnType == typeof(bool))
            {
                _externalTryGetSummary = (TryGetPlayerSummaryDelegate?)Delegate.CreateDelegate(
                    typeof(TryGetPlayerSummaryDelegate),
                    method,
                    throwOnBindFailure: false);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart CrewStatusHud köprüsü bağlanamadı (vanilla yedek aktif): {ex.Message}");
            _externalTryGetSummary = null;
        }
    }
}
