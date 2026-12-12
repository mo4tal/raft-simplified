using System;
using System.Collections.Generic;

namespace RaftSimplified.SeaChart.Core;

/// <summary>
/// Tek oyunculu ve co-op oturumlarında kararlı <c>WorldGuid</c> tabanlı dünya anahtarı,
/// 31-bit FNV-1a özet (wire protokolü doğrulaması) ve v1.2.1 geriye dönük göç adaylarını
/// üreten saf C# (Unity bağımsız) çözümleyici.
/// </summary>
public static class WorldKeyResolver
{
    public const string GuidKeyPrefix = "world_";
    public const int MaxKeyLength = 72;

    /// <summary>
    /// <paramref name="worldGuid"/> doluysa yetkili <c>world_&lt;guidN&gt;</c> anahtarını,
    /// boşsa (<see cref="Guid.Empty"/>) geçici temizlenmiş anahtarı döndürür.
    /// </summary>
    public static string ResolveCanonicalKey(
        Guid worldGuid,
        string? currentGameFileName,
        bool isHost,
        ulong hostSteamId,
        out bool isAuthoritativeGuidKey)
    {
        if (worldGuid != Guid.Empty)
        {
            isAuthoritativeGuidKey = true;
            return string.Concat(GuidKeyPrefix, worldGuid.ToString("N"));
        }

        isAuthoritativeGuidKey = false;
        string rawName = !string.IsNullOrWhiteSpace(currentGameFileName)
            ? currentGameFileName!
            : (isHost ? "local_host_world" : "coop_client_world");

        if (!isHost && hostSteamId != 0uL)
        {
            rawName = $"{rawName}_{hostSteamId}";
        }

        return SanitizeFileKey(rawName);
    }

    /// <summary>
    /// <see cref="Guid.Empty"/> için <c>0</c>, aksi halde deterministik ve sıfır olmayan
    /// 31-bit FNV-1a tamsayı özetini (<c>1..int.MaxValue</c>) döndürür.
    /// </summary>
    public static int ComputeWorldGuidHash32(Guid worldGuid)
    {
        if (worldGuid == Guid.Empty)
        {
            return 0;
        }

        byte[] bytes = worldGuid.ToByteArray();
        uint hash = 2166136261u;
        for (int i = 0; i < bytes.Length; i++)
        {
            hash ^= bytes[i];
            hash *= 16777619u;
        }

        int masked = (int)(hash & 0x7FFFFFFFu);
        return masked == 0 ? 1 : masked;
    }

    /// <summary>
    /// Eski v1.2.1 <c>.chart</c> kayıtlarını tek seferlik güvenli göç için sıralı ve tekrarsız
    /// aday dosya anahtarları olarak üretir.
    /// </summary>
    public static List<string> BuildLegacyCandidateKeys(
        string? currentGameFileName,
        bool isHost,
        ulong hostSteamId)
    {
        var result = new List<string>(5);
        bool hasSaveName = !string.IsNullOrWhiteSpace(currentGameFileName);

        if (isHost)
        {
            if (hasSaveName)
            {
                AddUnique(result, SanitizeFileKey(currentGameFileName!));
                if (hostSteamId != 0uL)
                {
                    AddUnique(result, SanitizeFileKey($"{currentGameFileName}_{hostSteamId}"));
                }
            }

            AddUnique(result, "local_host_world");
            if (hostSteamId != 0uL)
            {
                AddUnique(result, SanitizeFileKey($"coop_client_world_{hostSteamId}"));
            }

            AddUnique(result, "coop_client_world");
        }
        else
        {
            if (hasSaveName)
            {
                if (hostSteamId != 0uL)
                {
                    AddUnique(result, SanitizeFileKey($"{currentGameFileName}_{hostSteamId}"));
                }

                AddUnique(result, SanitizeFileKey(currentGameFileName!));
            }

            if (hostSteamId != 0uL)
            {
                AddUnique(result, SanitizeFileKey($"coop_client_world_{hostSteamId}"));
            }

            AddUnique(result, "coop_client_world");
            AddUnique(result, "local_host_world");
        }

        return result;
    }

    public static string SanitizeFileKey(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return "unknown_world";
        }

        char[] chars = raw!.Trim().ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            char c = chars[i];
            if (!(char.IsLetterOrDigit(c) || c == '_' || c == '-'))
            {
                chars[i] = '_';
            }
        }

        string clean = new string(chars);
        if (clean.Length == 0)
        {
            return "unknown_world";
        }

        return clean.Length > MaxKeyLength ? clean.Substring(0, MaxKeyLength) : clean;
    }

    private static void AddUnique(List<string> list, string candidate)
    {
        if (string.IsNullOrEmpty(candidate))
        {
            return;
        }

        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], candidate, StringComparison.Ordinal))
            {
                return;
            }
        }

        list.Add(candidate);
    }
}
