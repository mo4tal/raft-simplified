using System;
using System.Collections.Generic;
using System.Text;

namespace RaftSimplified.TurkishLocalization.Core;

/// <summary>
/// Kullanicinin BepInEx/config/ altinda UTF-8 TSV veya JSON formatinda ozel ceviri
/// eklemesine veya mevcut cevirileri gecersiz kilmasina olanak tanir.
/// Harici JSON kutuphanesi gerektirmez (netstandard2.1 saf C#).
/// </summary>
public static class TranslationOverrideSerializer
{
    public static Dictionary<string, string> ParseAuto(string? content, string? fileNameHint = null)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }

        string trimmed = StripUtf8Bom(content!).TrimStart();
        bool looksLikeJson =
            (fileNameHint != null && fileNameHint.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) ||
            trimmed.StartsWith("{", StringComparison.Ordinal);

        return looksLikeJson ? ParseJsonObject(trimmed) : ParseTsv(content!);
    }

    public static Dictionary<string, string> ParseTsv(string? tsvContent)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(tsvContent))
        {
            return result;
        }

        string clean = StripUtf8Bom(tsvContent!);
        string[] lines = clean.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            string trimmedStart = line.TrimStart();
            if (trimmedStart.StartsWith("#", StringComparison.Ordinal) ||
                trimmedStart.StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            int tabIndex = line.IndexOf('\t');
            if (tabIndex <= 0)
            {
                continue;
            }

            string key = line.Substring(0, tabIndex).Trim();
            if (key.Length == 0)
            {
                continue;
            }

            string rawVal = line.Substring(tabIndex + 1);
            if (rawVal.EndsWith("\r", StringComparison.Ordinal))
            {
                rawVal = rawVal.Substring(0, rawVal.Length - 1);
            }

            result[key] = UnescapeSequences(rawVal);
        }

        return result;
    }

    public static Dictionary<string, string> ParseJsonObject(string? jsonContent)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(jsonContent))
        {
            return result;
        }

        string src = StripUtf8Bom(jsonContent!);
        int idx = 0;
        SkipWhitespaceAndComments(src, ref idx);
        if (idx >= src.Length || src[idx] != '{')
        {
            return result;
        }

        idx++; // '{'
        while (idx < src.Length)
        {
            SkipWhitespaceAndComments(src, ref idx);
            if (idx >= src.Length || src[idx] == '}')
            {
                break;
            }

            if (src[idx] == ',')
            {
                idx++;
                continue;
            }

            if (!TryReadJsonString(src, ref idx, out string key))
            {
                break;
            }

            SkipWhitespaceAndComments(src, ref idx);
            if (idx >= src.Length || src[idx] != ':')
            {
                break;
            }

            idx++; // ':'
            SkipWhitespaceAndComments(src, ref idx);

            if (!TryReadJsonString(src, ref idx, out string val))
            {
                break;
            }

            if (!string.IsNullOrWhiteSpace(key))
            {
                result[key.Trim()] = val;
            }
        }

        return result;
    }

    public static string BuildSampleTemplateTsv()
    {
        return
            "# Raft Türkçe Yerelleştirme — Özel Çeviri Geçersiz Kılma Dosyası (UTF-8 TSV)\n" +
            "# Biçim: I2_Terim_Anahtarı<TAB>Türkçe_Metin\n" +
            "# Eşya ve yapı bloklarında Ad ve Açıklama '@' işareti ile ayrılır (Ad@Açıklama).\n" +
            "# Çok satırlı metinler için \\n kullanabilirsiniz. '#' ile başlayan satırlar yorumdur.\n" +
            "#\n" +
            "# Örnekler (etkinleştirmek için başındaki '#' işaretini kaldırın):\n" +
            "# Menu/NewWorld\tYeni Dünya\n" +
            "# Item/Plank\tKalas@Basit bir ahşap kalas.\n" +
            "# Game/PickUpX\t{[ItemX]} al\n";
    }

    public static string FormatTsv(IEnumerable<KeyValuePair<string, string>> entries)
    {
        if (entries == null)
        {
            throw new ArgumentNullException(nameof(entries));
        }

        var sb = new StringBuilder();
        sb.AppendLine("# Term\tTranslation");
        foreach (KeyValuePair<string, string> kv in entries)
        {
            if (string.IsNullOrWhiteSpace(kv.Key))
            {
                continue;
            }

            string escaped = (kv.Value ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace("\r\n", "\\n")
                .Replace("\n", "\\n")
                .Replace("\t", "\\t");
            sb.Append(kv.Key.Trim()).Append('\t').AppendLine(escaped);
        }

        return sb.ToString();
    }

    private static string StripUtf8Bom(string text)
    {
        return text.Length > 0 && text[0] == '\uFEFF' ? text.Substring(1) : text;
    }

    private static string UnescapeSequences(string raw)
    {
        if (raw.IndexOf('\\') < 0)
        {
            return raw;
        }

        var sb = new StringBuilder(raw.Length);
        for (int i = 0; i < raw.Length; i++)
        {
            char c = raw[i];
            if (c == '\\' && i + 1 < raw.Length)
            {
                char next = raw[i + 1];
                switch (next)
                {
                    case 'n':
                        sb.Append('\n');
                        i++;
                        continue;
                    case 'r':
                        sb.Append('\r');
                        i++;
                        continue;
                    case 't':
                        sb.Append('\t');
                        i++;
                        continue;
                    case '\\':
                        sb.Append('\\');
                        i++;
                        continue;
                    case '"':
                        sb.Append('"');
                        i++;
                        continue;
                }
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    private static void SkipWhitespaceAndComments(string src, ref int idx)
    {
        while (idx < src.Length)
        {
            char c = src[idx];
            if (char.IsWhiteSpace(c))
            {
                idx++;
                continue;
            }

            if (c == '/' && idx + 1 < src.Length && src[idx + 1] == '/')
            {
                idx += 2;
                while (idx < src.Length && src[idx] != '\n')
                {
                    idx++;
                }

                continue;
            }

            break;
        }
    }

    private static bool TryReadJsonString(string src, ref int idx, out string value)
    {
        value = string.Empty;
        if (idx >= src.Length || src[idx] != '"')
        {
            return false;
        }

        idx++; // '"'
        var sb = new StringBuilder();
        while (idx < src.Length)
        {
            char c = src[idx++];
            if (c == '"')
            {
                value = sb.ToString();
                return true;
            }

            if (c == '\\' && idx < src.Length)
            {
                char esc = src[idx++];
                switch (esc)
                {
                    case '"': sb.Append('"'); break;
                    case '\\': sb.Append('\\'); break;
                    case '/': sb.Append('/'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'n': sb.Append('\n'); break;
                    case 'r': sb.Append('\r'); break;
                    case 't': sb.Append('\t'); break;
                    case 'u':
                        if (idx + 4 <= src.Length &&
                            ushort.TryParse(
                                src.Substring(idx, 4),
                                System.Globalization.NumberStyles.HexNumber,
                                System.Globalization.CultureInfo.InvariantCulture,
                                out ushort codeUnit))
                        {
                            sb.Append((char)codeUnit);
                            idx += 4;
                        }
                        break;
                    default:
                        sb.Append(esc);
                        break;
                }
            }
            else
            {
                sb.Append(c);
            }
        }

        return false;
    }
}
