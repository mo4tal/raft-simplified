using System.Text;

namespace RaftSimplified.BarrelLootBoost.Core;

/// <summary>
/// Raft'in oyun ici fontlarinda (TMP / Unity UI Font) kutu (□) olarak gorunen
/// Turkce ozel harfleri ve genis Unicode sembollerini temiz Ingilizce/ASCII
/// alfabesine donusturur.
/// </summary>
public static class AsciiTurkish
{
    public static string Sanitize(string? input)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        bool needsTransform = false;
        for (int i = 0; i < input!.Length; i++)
        {
            char c = input[i];
            if (c > 126 || (c < 32 && c != '\n' && c != '\r' && c != '\t'))
            {
                needsTransform = true;
                break;
            }
        }

        if (!needsTransform)
        {
            return input;
        }

        var sb = new StringBuilder(input.Length + 8);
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
                case 'â':
                case 'á':
                case 'à':
                case 'ä': sb.Append('a'); break;
                case 'Â':
                case 'Á':
                case 'À':
                case 'Ä': sb.Append('A'); break;
                case 'î':
                case 'í':
                case 'ì':
                case 'ï': sb.Append('i'); break;
                case 'Î':
                case 'Í':
                case 'Ì':
                case 'Ï': sb.Append('I'); break;
                case 'û':
                case 'ú':
                case 'ù': sb.Append('u'); break;
                case 'Û':
                case 'Ú':
                case 'Ù': sb.Append('U'); break;
                case 'ê':
                case 'é':
                case 'è':
                case 'ë': sb.Append('e'); break;
                case 'Ê':
                case 'É':
                case 'È':
                case 'Ë': sb.Append('E'); break;
                case 'ô':
                case 'ó':
                case 'ò': sb.Append('o'); break;
                case 'Ô':
                case 'Ó':
                case 'Ò': sb.Append('O'); break;
                case '→':
                case '➔':
                case '➜': sb.Append("->"); break;
                case '←': sb.Append("<-"); break;
                case '↔': sb.Append("<->"); break;
                case '—':
                case '–':
                case '−': sb.Append('-'); break;
                case '•':
                case '·':
                case '★':
                case '☆': sb.Append('*'); break;
                case '…': sb.Append("..."); break;
                case '“':
                case '”':
                case '«':
                case '»': sb.Append('"'); break;
                case '‘':
                case '’': sb.Append('\''); break;
                case '×': sb.Append('x'); break;
                case '✓':
                case '✔': sb.Append("OK"); break;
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

    public static bool IsPureAsciiPrintable(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return true;
        }

        for (int i = 0; i < text!.Length; i++)
        {
            char c = text[i];
            if (c == '\n' || c == '\r' || c == '\t')
            {
                continue;
            }

            if (c < 32 || c > 126)
            {
                return false;
            }
        }

        return true;
    }
}
