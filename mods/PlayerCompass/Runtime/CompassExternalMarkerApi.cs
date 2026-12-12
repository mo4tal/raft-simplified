using System;
using UnityEngine;

namespace RaftSimplified.PlayerCompass.Runtime;

/// <summary>
/// Harici modların (örn. SeaChart parşömen haritası) kendi pinlerini
/// sert derleme bağımlılığı gerektirmeden üst HUD pusulasına aktarabilmesi için
/// sıfır tahsisli (0 B/frame) statik işaretçi köprüsü.
/// </summary>
public static class CompassExternalMarkerApi
{
    public const int MaxCustomPins = 16;

    internal struct ExternalPinEntry
    {
        public int PinId;
        public float WorldX;
        public float WorldY;
        public float WorldZ;
        public string Label;
        public Color32 Color;
        public byte IconKind;
        public bool Active;
    }

    private static readonly ExternalPinEntry[] _pins = new ExternalPinEntry[MaxCustomPins];
    private static int _activeCount;
    private static readonly object _sync = new();

    /// <summary>
    /// Tek bir harita pinini pusulaya ekler veya konum/etiket/rengini günceller.
    /// </summary>
    public static void UpsertPin(int pinId, float worldX, float worldY, float worldZ, string label, Color32 color, int iconKind)
    {
        string safeLabel = string.IsNullOrWhiteSpace(label) ? "Pin" : label.Trim();
        byte clampedIcon = (byte)Math.Clamp(iconKind, 0, 5);

        lock (_sync)
        {
            for (int i = 0; i < _activeCount; i++)
            {
                if (_pins[i].PinId == pinId)
                {
                    _pins[i].WorldX = worldX;
                    _pins[i].WorldY = worldY;
                    _pins[i].WorldZ = worldZ;
                    _pins[i].Label = safeLabel;
                    _pins[i].Color = color;
                    _pins[i].IconKind = clampedIcon;
                    _pins[i].Active = true;
                    return;
                }
            }

            if (_activeCount >= MaxCustomPins)
            {
                return;
            }

            _pins[_activeCount++] = new ExternalPinEntry
            {
                PinId = pinId,
                WorldX = worldX,
                WorldY = worldY,
                WorldZ = worldZ,
                Label = safeLabel,
                Color = color,
                IconKind = clampedIcon,
                Active = true,
            };
        }
    }

    /// <summary>
    /// Verilen kimliğe sahip pini pusuladan kaldırır.
    /// </summary>
    public static void RemovePin(int pinId)
    {
        lock (_sync)
        {
            for (int i = 0; i < _activeCount; i++)
            {
                if (_pins[i].PinId == pinId)
                {
                    int last = _activeCount - 1;
                    if (i != last)
                    {
                        _pins[i] = _pins[last];
                    }

                    _pins[last] = default;
                    _activeCount--;
                    return;
                }
            }
        }
    }

    /// <summary>
    /// Tüm harici harita pinlerini temizler (ör. ana menüye çıkıldığında).
    /// </summary>
    public static void ClearAllPins()
    {
        lock (_sync)
        {
            Array.Clear(_pins, 0, _pins.Length);
            _activeCount = 0;
        }
    }

    /// <summary>
    /// Raft kayan dünya merkezi (WorldShiftManager) kaydığında bir sonraki senkronizasyona
    /// kadar tek karelik kayma olmaması için harici pin koordinatlarını telafi eder.
    /// </summary>
    internal static void ApplyWorldShift(float shiftX, float shiftZ)
    {
        lock (_sync)
        {
            for (int i = 0; i < _activeCount; i++)
            {
                _pins[i].WorldX -= shiftX;
                _pins[i].WorldZ -= shiftZ;
            }
        }
    }

    internal static int CopySnapshot(ExternalPinEntry[] destBuffer)
    {
        lock (_sync)
        {
            int count = Math.Min(_activeCount, destBuffer.Length);
            for (int i = 0; i < count; i++)
            {
                destBuffer[i] = _pins[i];
            }

            return count;
        }
    }
}
