using System.Text;

namespace RaftSimplified.RaftQoL.Core;

public static class AsciiText
{
    /// <summary>
    /// Hedef UI fontu Türkçe Unicode karakterleri destekliyorsa doğal Türkçe metni olduğu gibi korur;
    /// desteklemiyorsa kutu (□) karakter oluşmaması için temiz okunaklı ASCII Türkçeye dönüştürür.
    /// </summary>
    public static string FormatForDisplay(string? input, bool supportsTurkishUnicode)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        return supportsTurkishUnicode ? input! : Sanitize(input);
    }

    public static string Sanitize(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        // Hızlı yol: Metin zaten tamamen standart yazdırılabilir ASCII ise 0 Bayt tahsis ile doğrudan döndür
        bool allAscii = true;
        for (int i = 0; i < input!.Length; i++)
        {
            char c = input[i];
            if (!((c >= 32 && c <= 126) || c == '\n' || c == '\r' || c == '\t'))
            {
                allAscii = false;
                break;
            }
        }

        if (allAscii)
        {
            return input;
        }

        var sb = new StringBuilder(input.Length + 4);
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            switch (c)
            {
                case 'ç': sb.Append('c'); break;
                case 'Ç': sb.Append('C'); break;
                case 'ğ': sb.Append('g'); break;
                case 'Ğ': sb.Append('G'); break;
                case 'ı': sb.Append('i'); break;
                case 'İ': sb.Append('I'); break;
                case 'ö': sb.Append('o'); break;
                case 'Ö': sb.Append('O'); break;
                case 'ş': sb.Append('s'); break;
                case 'Ş': sb.Append('S'); break;
                case 'ü': sb.Append('u'); break;
                case 'Ü': sb.Append('U'); break;
                case 'â': sb.Append('a'); break;
                case 'Â': sb.Append('A'); break;
                case 'î': sb.Append('i'); break;
                case 'Î': sb.Append('I'); break;
                case 'û': sb.Append('u'); break;
                case 'Û': sb.Append('U'); break;
                case '→': sb.Append("->"); break;
                case '—':
                case '–': sb.Append('-'); break;
                case '•': sb.Append('*'); break;
                case '…': sb.Append("..."); break;
                case '“':
                case '”':
                case '«':
                case '»': sb.Append('"'); break;
                case '‘':
                case '’': sb.Append('\''); break;
                case '✓':
                case '✔': sb.Append("OK"); break;
                case '×': sb.Append('x'); break;
                case '\u00A0': sb.Append(' '); break;
                default:
                    if ((c >= 32 && c <= 126) || c == '\n' || c == '\r' || c == '\t')
                    {
                        sb.Append(c);
                    }
                    break;
            }
        }

        return sb.ToString();
    }
}
