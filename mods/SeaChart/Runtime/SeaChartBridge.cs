using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RaftSimplified.SeaChart.Core;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// <c>BarrelLootBoost</c> sağ üst Toast bildirim köprüsü ve <c>PlayerCompass</c>
/// dış pin senkronizasyon köprüsüyle sert derleme bağımlılığı kurmadan etkileşir.
/// </summary>
internal static class SeaChartBridge
{
    private static bool _toastChecked;
    private static MethodInfo? _toastMethod;

    private static bool _compassChecked;
    private static MethodInfo? _compassUpsert;
    private static MethodInfo? _compassRemove;
    private static MethodInfo? _compassClear;

    public static void PushToast(
        string categoryTag,
        string title,
        string body,
        string accentHex = "#E8B960",
        int iconKind = 4,
        float durationSeconds = 5.5f,
        string? coalesceKey = null)
    {
        try
        {
            if (!_toastChecked)
            {
                _toastChecked = true;
                Type? t = AccessTools.TypeByName("RaftSimplified.BarrelLootBoost.Runtime.BarrelStatusUiController");
                _toastMethod = t?.GetMethod("EnqueueExternalToast", BindingFlags.Public | BindingFlags.Static);
            }

            _toastMethod?.Invoke(null, new object[]
            {
                categoryTag,
                title,
                body,
                accentHex,
                iconKind,
                durationSeconds,
                coalesceKey ?? string.Empty,
            });
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart toast köprüsü hatası: {ex.Message}");
        }
    }

    public static void SyncAllPinsToCompass(SeaChartWorldState state)
    {
        EnsureCompassMethods();
        if (_compassUpsert == null || _compassClear == null)
        {
            return;
        }

        try
        {
            _compassClear.Invoke(null, null);

            IReadOnlyList<SeaChartPin> pins = state.Waypoints.Pins;
            for (int i = 0; i < pins.Count; i++)
            {
                SeaChartPin pin = pins[i];
                if (!pin.ShowOnCompass)
                {
                    continue;
                }

                state.Coordinates.AbsoluteToUnity(pin.AbsX, pin.AbsZ, out float ux, out float uz);
                PinPaletteColor pal = WaypointRegistry.GetColor(pin.ColorIndex);
                var col = new Color32(pal.R, pal.G, pal.B, 255);

                _compassUpsert.Invoke(null, new object[]
                {
                    pin.Id,
                    ux,
                    2.5f,
                    uz,
                    pin.Label,
                    col,
                    (int)pin.Icon,
                });
            }
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"SeaChart pusula senkron hatası: {ex.Message}");
        }
    }

    public static void ClearCompassPins()
    {
        EnsureCompassMethods();
        try
        {
            _compassClear?.Invoke(null, null);
        }
        catch
        {
            // Yoksay
        }
    }

    private static void EnsureCompassMethods()
    {
        if (_compassChecked)
        {
            return;
        }

        _compassChecked = true;
        try
        {
            Type? t = AccessTools.TypeByName("RaftSimplified.PlayerCompass.Runtime.CompassExternalMarkerApi");
            if (t == null)
            {
                return;
            }

            _compassUpsert = t.GetMethod("UpsertPin", BindingFlags.Public | BindingFlags.Static);
            _compassRemove = t.GetMethod("RemovePin", BindingFlags.Public | BindingFlags.Static);
            _compassClear = t.GetMethod("ClearAllPins", BindingFlags.Public | BindingFlags.Static);
        }
        catch
        {
            // PlayerCompass yüklü değil
        }
    }
}
