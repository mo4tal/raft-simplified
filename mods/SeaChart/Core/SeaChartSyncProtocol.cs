using System;
using System.Globalization;
using System.Text;

namespace RaftSimplified.SeaChart.Core;

public enum SeaChartSyncKind : byte
{
    LearnRecipe = 0,
    CraftChart = 1,
    PinUpsert = 2,
    PinDelete = 3,
    StateSnapshot = 4,
    StateRequest = 5,
    TelemetrySync = 6,
}

public sealed class SeaChartSyncMessage
{
    public SeaChartSyncKind Kind { get; set; }
    public bool RecipeLearned { get; set; }
    public bool ChartCrafted { get; set; }
    public int PinId { get; set; }
    public double AbsX { get; set; }
    public double AbsZ { get; set; }
    public byte IconKind { get; set; }
    public byte ColorIndex { get; set; }
    public string Label { get; set; } = string.Empty;
    public double WorldOriginX { get; set; }
    public double WorldOriginZ { get; set; }
}

/// <summary>
/// Co-op oturumlarında tarif öğrenme, harita üretimi, pin ekleme/silme ve mutlak dünya kökeni
/// senkronizasyonu için sıfır .rgd mutasyonlu saf ASCII tel protokolü (<c>[RSM|1|...]</c>).
/// </summary>
public static class SeaChartSyncProtocol
{
    public const string Prefix = "[RSM|1|";

    public static string Encode(SeaChartSyncMessage msg)
    {
        if (msg == null) throw new ArgumentNullException(nameof(msg));

        string kindCode = msg.Kind switch
        {
            SeaChartSyncKind.LearnRecipe => "LEARN",
            SeaChartSyncKind.CraftChart => "CRAFT",
            SeaChartSyncKind.PinUpsert => "PIN_ADD",
            SeaChartSyncKind.PinDelete => "PIN_DEL",
            SeaChartSyncKind.StateRequest => "REQ",
            SeaChartSyncKind.TelemetrySync => "TELEM",
            _ => "STATE",
        };

        string cleanLabel = SanitizeAsciiWire(msg.Label);
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0}{1}|{2}|{3}|{4}|{5:0.##}|{6:0.##}|{7}|{8}|{9:0.##}|{10:0.##}|{11}]",
            Prefix,
            kindCode,
            msg.RecipeLearned ? 1 : 0,
            msg.ChartCrafted ? 1 : 0,
            msg.PinId,
            msg.AbsX,
            msg.AbsZ,
            msg.IconKind,
            msg.ColorIndex,
            msg.WorldOriginX,
            msg.WorldOriginZ,
            cleanLabel);
    }

    public static bool TryDecode(string? raw, out SeaChartSyncMessage? msg)
    {
        msg = null;
        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        string trimmed = raw!.Trim();
        if (!trimmed.StartsWith(Prefix, StringComparison.Ordinal) ||
            !trimmed.EndsWith("]", StringComparison.Ordinal))
        {
            return false;
        }

        string inner = trimmed.Substring(Prefix.Length, trimmed.Length - Prefix.Length - 1);
        string[] parts = inner.Split('|');
        if (parts.Length < 11)
        {
            return false;
        }

        SeaChartSyncKind kind = parts[0] switch
        {
            "LEARN" => SeaChartSyncKind.LearnRecipe,
            "CRAFT" => SeaChartSyncKind.CraftChart,
            "PIN_ADD" => SeaChartSyncKind.PinUpsert,
            "PIN_DEL" => SeaChartSyncKind.PinDelete,
            "STATE" => SeaChartSyncKind.StateSnapshot,
            "REQ" => SeaChartSyncKind.StateRequest,
            "TELEM" => SeaChartSyncKind.TelemetrySync,
            _ => (SeaChartSyncKind)255,
        };
        if ((byte)kind == 255)
        {
            return false;
        }

        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int learnedFlag) ||
            !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int craftedFlag) ||
            !int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int pinId) ||
            !double.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out double absX) ||
            !double.TryParse(parts[5], NumberStyles.Float, CultureInfo.InvariantCulture, out double absZ) ||
            !byte.TryParse(parts[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte iconKind) ||
            !byte.TryParse(parts[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out byte colorIndex) ||
            !double.TryParse(parts[8], NumberStyles.Float, CultureInfo.InvariantCulture, out double originX) ||
            !double.TryParse(parts[9], NumberStyles.Float, CultureInfo.InvariantCulture, out double originZ))
        {
            return false;
        }

        string label = parts.Length == 11 ? parts[10] : string.Join("/", parts, 10, parts.Length - 10);
        msg = new SeaChartSyncMessage
        {
            Kind = kind,
            RecipeLearned = learnedFlag != 0,
            ChartCrafted = craftedFlag != 0,
            PinId = pinId,
            AbsX = absX,
            AbsZ = absZ,
            IconKind = iconKind,
            ColorIndex = colorIndex,
            WorldOriginX = originX,
            WorldOriginZ = originZ,
            Label = label,
        };
        return true;
    }

    public static string SanitizeAsciiWire(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var sb = new StringBuilder(text!.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            sb.Append(c switch
            {
                'ç' => 'c',
                'Ç' => 'C',
                'ğ' => 'g',
                'Ğ' => 'G',
                'ı' => 'i',
                'İ' => 'I',
                'ö' => 'o',
                'Ö' => 'O',
                'ş' => 's',
                'Ş' => 'S',
                'ü' => 'u',
                'Ü' => 'U',
                '|' or ']' => '/',
                _ when c >= 32 && c <= 126 => c,
                _ => ' ',
            });
        }

        return sb.ToString().Trim();
    }
}
