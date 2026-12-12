using System;
using System.Globalization;
using System.Text;

namespace RaftSimplified.TurkishLocalization.Core;

/// <summary>
/// Genel CultureInfo.CurrentCulture degerini ASLA degistirmeden, yalnizca kullaniciya
/// gosterilen arayuz metinlerinde Turkce i/İ ve ı/I buyuk-kucuk harf donusumlerini uygular.
/// Unity RichText etiketlerini (&lt;color=...&gt;, &lt;size=...&gt;) ve I2.Loc yer tutucularini
/// ({[ItemX]}, {0}, [HOLD]) oldugu gibi korur.
/// </summary>
public static class TurkishTextCasing
{
    private static readonly CultureInfo TrCulture = CultureInfo.GetCultureInfo("tr-TR");

    public static CultureInfo IsolatedTurkishCulture => TrCulture;

    public static string ToUpperDisplay(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        string src = text!;
        if (!NeedsUpperTransform(src))
        {
            return src;
        }

        var sb = new StringBuilder(src.Length);
        int i = 0;
        while (i < src.Length)
        {
            int protectedLen = GetProtectedTokenLength(src, i);
            if (protectedLen > 0)
            {
                sb.Append(src, i, protectedLen);
                i += protectedLen;
                continue;
            }

            sb.Append(MapCharUpperTurkish(src[i]));
            i++;
        }

        return sb.ToString();
    }

    public static string ToLowerDisplay(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        string src = text!;
        if (!NeedsLowerTransform(src))
        {
            return src;
        }

        var sb = new StringBuilder(src.Length);
        int i = 0;
        while (i < src.Length)
        {
            int protectedLen = GetProtectedTokenLength(src, i);
            if (protectedLen > 0)
            {
                sb.Append(src, i, protectedLen);
                i += protectedLen;
                continue;
            }

            sb.Append(MapCharLowerTurkish(src[i]));
            i++;
        }

        return sb.ToString();
    }

    public static string ToUpperFirstDisplay(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        string src = text!;
        if (!NeedsUpperFirstTransform(src))
        {
            return src;
        }

        var sb = new StringBuilder(src.Length);
        bool capitalizedFirst = false;
        int i = 0;

        while (i < src.Length)
        {
            int protectedLen = GetProtectedTokenLength(src, i);
            if (protectedLen > 0)
            {
                sb.Append(src, i, protectedLen);
                i += protectedLen;
                continue;
            }

            char c = src[i];
            if (!capitalizedFirst && char.IsLetter(c))
            {
                sb.Append(MapCharUpperTurkish(c));
                capitalizedFirst = true;
            }
            else
            {
                sb.Append(c);
            }

            i++;
        }

        return sb.ToString();
    }

    public static string ToTitleDisplay(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        string src = text!;
        if (!NeedsTitleTransform(src))
        {
            return src;
        }

        var sb = new StringBuilder(src.Length);
        bool startOfWord = true;
        int i = 0;

        while (i < src.Length)
        {
            int protectedLen = GetProtectedTokenLength(src, i);
            if (protectedLen > 0)
            {
                sb.Append(src, i, protectedLen);
                i += protectedLen;
                startOfWord = false;
                continue;
            }

            char c = src[i];
            if (char.IsLetterOrDigit(c))
            {
                sb.Append(startOfWord ? MapCharUpperTurkish(c) : MapCharLowerTurkish(c));
                startOfWord = false;
            }
            else
            {
                sb.Append(c);
                if (char.IsWhiteSpace(c) || c == '-' || c == '/' || c == ':' || c == '(' || c == '[')
                {
                    startOfWord = true;
                }
            }

            i++;
        }

        return sb.ToString();
    }

    public static char MapCharUpperTurkish(char c)
    {
        return c switch
        {
            'i' => 'İ',
            'ı' => 'I',
            'ç' => 'Ç',
            'ğ' => 'Ğ',
            'ö' => 'Ö',
            'ş' => 'Ş',
            'ü' => 'Ü',
            'â' => 'Â',
            'î' => 'Î',
            'û' => 'Û',
            _ => char.ToUpper(c, TrCulture),
        };
    }

    public static char MapCharLowerTurkish(char c)
    {
        return c switch
        {
            'İ' => 'i',
            'I' => 'ı',
            'Ç' => 'ç',
            'Ğ' => 'ğ',
            'Ö' => 'ö',
            'Ş' => 'ş',
            'Ü' => 'ü',
            'Â' => 'â',
            'Î' => 'î',
            'Û' => 'û',
            _ => char.ToLower(c, TrCulture),
        };
    }

    private static bool NeedsUpperTransform(string src)
    {
        int i = 0;
        while (i < src.Length)
        {
            int protectedLen = GetProtectedTokenLength(src, i);
            if (protectedLen > 0)
            {
                i += protectedLen;
                continue;
            }

            char c = src[i];
            if (char.IsLower(c) && MapCharUpperTurkish(c) != c)
            {
                return true;
            }

            i++;
        }

        return false;
    }

    private static bool NeedsLowerTransform(string src)
    {
        int i = 0;
        while (i < src.Length)
        {
            int protectedLen = GetProtectedTokenLength(src, i);
            if (protectedLen > 0)
            {
                i += protectedLen;
                continue;
            }

            char c = src[i];
            if (char.IsUpper(c) && MapCharLowerTurkish(c) != c)
            {
                return true;
            }

            i++;
        }

        return false;
    }

    private static bool NeedsUpperFirstTransform(string src)
    {
        int i = 0;
        while (i < src.Length)
        {
            int protectedLen = GetProtectedTokenLength(src, i);
            if (protectedLen > 0)
            {
                i += protectedLen;
                continue;
            }

            char c = src[i];
            if (char.IsLetter(c))
            {
                return MapCharUpperTurkish(c) != c;
            }

            i++;
        }

        return false;
    }

    private static bool NeedsTitleTransform(string src)
    {
        bool startOfWord = true;
        int i = 0;

        while (i < src.Length)
        {
            int protectedLen = GetProtectedTokenLength(src, i);
            if (protectedLen > 0)
            {
                i += protectedLen;
                startOfWord = false;
                continue;
            }

            char c = src[i];
            if (char.IsLetterOrDigit(c))
            {
                char mapped = startOfWord ? MapCharUpperTurkish(c) : MapCharLowerTurkish(c);
                if (mapped != c)
                {
                    return true;
                }

                startOfWord = false;
            }
            else if (char.IsWhiteSpace(c) || c == '-' || c == '/' || c == ':' || c == '(' || c == '[')
            {
                startOfWord = true;
            }

            i++;
        }

        return false;
    }

    /// <summary>
    /// RichText (&lt;color=#fff&gt;, &lt;/b&gt;, &lt;size=14&gt;), I2 parametresi ({[ItemX]}),
    /// string.Format parametresi ({0}, {1:0.0}) ve sabit sistem belirteci ([HOLD], [i2nt])
    /// dizilerini harf donusumunden korur.
    /// </summary>
    private static int GetProtectedTokenLength(string src, int index)
    {
        char c = src[index];

        // 1) I2.Loc {[ParamName]} veya {0} yer tutuculari
        if (c == '{')
        {
            if (index + 2 < src.Length && src[index + 1] == '[')
            {
                int close = src.IndexOf("]}", index + 2, StringComparison.Ordinal);
                if (close > index)
                {
                    return (close + 2) - index;
                }
            }
            else
            {
                int closeBrace = src.IndexOf('}', index + 1);
                if (closeBrace > index + 1 && closeBrace - index <= 24)
                {
                    bool validFormatPlaceholder = true;
                    for (int k = index + 1; k < closeBrace; k++)
                    {
                        char inner = src[k];
                        if (!char.IsDigit(inner) && inner != ':' && inner != '.' && inner != '#' && inner != '0' && inner != ',' && inner != '-')
                        {
                            validFormatPlaceholder = false;
                            break;
                        }
                    }

                    if (validFormatPlaceholder)
                    {
                        return (closeBrace + 1) - index;
                    }
                }
            }
        }

        // 2) Unity RichText etiketleri: <color=...>, </color>, <b>, </b>, <i>, </i>, <size=...>, <sprite=...>
        if (c == '<' && index + 2 < src.Length)
        {
            char next = src[index + 1];
            if (char.IsLetter(next) || next == '/' || next == '#')
            {
                int closeAngle = src.IndexOf('>', index + 2);
                if (closeAngle > index && closeAngle - index <= 48)
                {
                    return (closeAngle + 1) - index;
                }
            }
        }

        // 3) I2 / Raft kontrol etiketleri: [HOLD], [i2nt], [/i2nt], [i2s_...]
        if (c == '[')
        {
            if (StartsWithAt(src, index, "[HOLD]"))
            {
                return 6;
            }

            if (StartsWithAt(src, index, "[i2nt]"))
            {
                return 6;
            }

            if (StartsWithAt(src, index, "[/i2nt]"))
            {
                return 7;
            }

            if (StartsWithAt(src, index, "[i2s_"))
            {
                int closeBracket = src.IndexOf(']', index + 5);
                if (closeBracket > index)
                {
                    return (closeBracket + 1) - index;
                }
            }
        }

        return 0;
    }

    private static bool StartsWithAt(string src, int index, string token)
    {
        if (index + token.Length > src.Length)
        {
            return false;
        }

        return string.CompareOrdinal(src, index, token, 0, token.Length) == 0;
    }
}
