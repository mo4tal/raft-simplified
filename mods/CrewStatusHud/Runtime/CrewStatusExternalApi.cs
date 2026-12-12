using System;

namespace RaftSimplified.CrewStatusHud.Runtime;

/// <summary>
/// Harici modların (<c>SeaChart</c>, <c>PlayerCompass</c>) sert derleme bağımlılığı olmadan
/// co-op ekip arkadaşlarının anlık can, baygınlık ve kritik sağlık özetine
/// <c>Delegate.CreateDelegate</c> üzerinden <c>0 B/frame</c> erişebilmesi için köprü API.
/// </summary>
public static class CrewStatusExternalApi
{
    public const int MaxTrackedPlayers = 16;

    private struct SummaryEntry
    {
        public ulong SteamId;
        public float HpNormalized;
        public bool IsDowned;
        public bool IsCritical;
    }

    private static readonly SummaryEntry[] Entries = new SummaryEntry[MaxTrackedPlayers];
    private static int _count;
    private static readonly object Sync = new();

    public static bool TryGetPlayerSummary(ulong steamId, out float hpNormalized, out bool isDowned, out bool isCritical)
    {
        if (steamId == 0uL)
        {
            hpNormalized = 1f;
            isDowned = false;
            isCritical = false;
            return false;
        }

        lock (Sync)
        {
            for (int i = 0; i < _count; i++)
            {
                if (Entries[i].SteamId == steamId)
                {
                    hpNormalized = Entries[i].HpNormalized;
                    isDowned = Entries[i].IsDowned;
                    isCritical = Entries[i].IsCritical;
                    return true;
                }
            }
        }

        hpNormalized = 1f;
        isDowned = false;
        isCritical = false;
        return false;
    }

    internal static void UpsertPlayerSummary(ulong steamId, float hpNormalized, bool isDowned, bool isCritical)
    {
        if (steamId == 0uL)
        {
            return;
        }

        float clampedHp = isDowned ? 0f : Math.Clamp(hpNormalized, 0f, 1f);
        lock (Sync)
        {
            for (int i = 0; i < _count; i++)
            {
                if (Entries[i].SteamId == steamId)
                {
                    Entries[i].HpNormalized = clampedHp;
                    Entries[i].IsDowned = isDowned;
                    Entries[i].IsCritical = isCritical;
                    return;
                }
            }

            if (_count >= MaxTrackedPlayers)
            {
                return;
            }

            Entries[_count++] = new SummaryEntry
            {
                SteamId = steamId,
                HpNormalized = clampedHp,
                IsDowned = isDowned,
                IsCritical = isCritical,
            };
        }
    }

    internal static void RemovePlayerSummary(ulong steamId)
    {
        if (steamId == 0uL)
        {
            return;
        }

        lock (Sync)
        {
            for (int i = 0; i < _count; i++)
            {
                if (Entries[i].SteamId == steamId)
                {
                    int last = _count - 1;
                    if (i != last)
                    {
                        Entries[i] = Entries[last];
                    }

                    Entries[last] = default;
                    _count--;
                    return;
                }
            }
        }
    }

    internal static void ClearAll()
    {
        lock (Sync)
        {
            Array.Clear(Entries, 0, Entries.Length);
            _count = 0;
        }
    }
}
