using System;
using System.Collections.Generic;

namespace RaftSimplified.SeaChart.Core;

public enum PinIconKind : byte
{
    Flag = 0,
    Anchor = 1,
    Star = 2,
    Danger = 3,
    Radar = 4,
    Compass = 5,
}

public readonly struct PinPaletteColor
{
    public PinPaletteColor(string nameTr, byte r, byte g, byte b)
    {
        NameTr = nameTr;
        R = r;
        G = g;
        B = b;
    }

    public string NameTr { get; }
    public byte R { get; }
    public byte G { get; }
    public byte B { get; }
}

public sealed class SeaChartPin
{
    public int Id { get; set; }
    public double AbsX { get; set; }
    public double AbsZ { get; set; }
    public string Label { get; set; } = "İşaret";
    public PinIconKind Icon { get; set; }
    public byte ColorIndex { get; set; }
    public bool ShowOnCompass { get; set; } = true;
}

/// <summary>
/// Harita üzerindeki kalıcı denizci pinlerini, renk/ikon paletini ve yakın pin yakalamayı yöneten
/// saf C# kayıt defteri (maksimum 12 pin, sıfır tahsisli okuma).
/// </summary>
public sealed class WaypointRegistry
{
    public const int DefaultMaxPins = 12;

    public static readonly PinPaletteColor[] Palette =
    {
        new("Mercan Kızılı", 232, 86, 72),
        new("Kehribar Altını", 245, 194, 78),
        new("Turkuaz Akıntı", 82, 212, 224),
        new("Zümrüt Ada", 118, 214, 126),
        new("Parşömen Fildişi", 244, 234, 206),
        new("Kraliyet Moru", 198, 138, 240),
    };

    private readonly List<SeaChartPin> _pins = new(DefaultMaxPins);
    private int _nextId = 1;
    private int _maxPins = DefaultMaxPins;

    public int Count => _pins.Count;
    public int MaxPins => _maxPins;
    public int Version { get; private set; }
    public IReadOnlyList<SeaChartPin> Pins => _pins;

    public void ConfigureMaxPins(int maxPins)
    {
        _maxPins = Math.Clamp(maxPins, 1, 16);
    }

    public void Reset()
    {
        _pins.Clear();
        _nextId = 1;
        Version++;
    }

    public SeaChartPin? AddOrUpdate(
        double absX,
        double absZ,
        string? label,
        PinIconKind icon = PinIconKind.Flag,
        byte colorIndex = 0,
        bool showOnCompass = true,
        int? forcedId = null)
    {
        if (double.IsNaN(absX) || double.IsNaN(absZ))
        {
            return null;
        }

        string safeLabel = SanitizeLabel(label, icon);
        byte safeColor = (byte)(colorIndex % Palette.Length);

        if (forcedId.HasValue)
        {
            for (int i = 0; i < _pins.Count; i++)
            {
                if (_pins[i].Id == forcedId.Value)
                {
                    _pins[i].AbsX = absX;
                    _pins[i].AbsZ = absZ;
                    _pins[i].Label = safeLabel;
                    _pins[i].Icon = icon;
                    _pins[i].ColorIndex = safeColor;
                    _pins[i].ShowOnCompass = showOnCompass;
                    Version++;
                    return _pins[i];
                }
            }
        }

        if (_pins.Count >= _maxPins)
        {
            // Kapasite doluysa en eski pini değiştirme yerine reddet (kullanıcı silip açabilir veya uzaktan seçer)
            return null;
        }

        int id = forcedId ?? _nextId++;
        if (id >= _nextId)
        {
            _nextId = id + 1;
        }

        var pin = new SeaChartPin
        {
            Id = id,
            AbsX = absX,
            AbsZ = absZ,
            Label = safeLabel,
            Icon = icon,
            ColorIndex = safeColor,
            ShowOnCompass = showOnCompass,
        };

        _pins.Add(pin);
        Version++;
        return pin;
    }

    public bool RemoveById(int id)
    {
        for (int i = 0; i < _pins.Count; i++)
        {
            if (_pins[i].Id == id)
            {
                _pins.RemoveAt(i);
                Version++;
                return true;
            }
        }

        return false;
    }

    public SeaChartPin? FindNearestWithin(double absX, double absZ, double maxDistanceMeters)
    {
        double bestSq = maxDistanceMeters * maxDistanceMeters;
        SeaChartPin? best = null;
        for (int i = 0; i < _pins.Count; i++)
        {
            SeaChartPin p = _pins[i];
            double dx = p.AbsX - absX;
            double dz = p.AbsZ - absZ;
            double sq = (dx * dx) + (dz * dz);
            if (sq <= bestSq)
            {
                bestSq = sq;
                best = p;
            }
        }

        return best;
    }

    public bool ToggleCompassVisibility(int id)
    {
        for (int i = 0; i < _pins.Count; i++)
        {
            if (_pins[i].Id == id)
            {
                _pins[i].ShowOnCompass = !_pins[i].ShowOnCompass;
                Version++;
                return _pins[i].ShowOnCompass;
            }
        }

        return false;
    }

    public static PinPaletteColor GetColor(byte index) => Palette[index % Palette.Length];

    public static string SanitizeLabel(string? raw, PinIconKind icon)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return icon switch
            {
                PinIconKind.Anchor => "Demir Noktası",
                PinIconKind.Star => "Hazine",
                PinIconKind.Danger => "Tehlike",
                PinIconKind.Radar => "Sinyal",
                PinIconKind.Compass => "Rota",
                _ => "İşaret",
            };
        }

        string clean = raw!.Replace('|', '/').Replace(']', ')').Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ').Trim();
        return clean.Length > 26 ? clean.Substring(0, 26) : clean;
    }
}
