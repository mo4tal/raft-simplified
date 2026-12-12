using System;

namespace RaftSimplified.CrewStatusHud.Runtime;

/// <summary>
/// Harici modların (<c>SeaChart</c>, <c>PlayerCompass</c>, <c>MobHealthBar</c>) sert derleme bağımlılığı olmadan
/// co-op ekip arkadaşlarının anlık can, baygınlık, kritik sağlık özetine ve aktif ekran uzayı kutularına
/// <c>Delegate.CreateDelegate</c> üzerinden <c>0 B/frame</c> erişebilmesi için köprü API.
/// </summary>
public static class CrewStatusExternalApi
{
    public const int MaxTrackedPlayers = 16;
    public const int MaxPublishedScreenBoxes = 8;

    private struct SummaryEntry
    {
        public ulong SteamId;
        public float HpNormalized;
        public bool IsDowned;
        public bool IsCritical;
    }

    private struct ScreenBoxEntry
    {
        public float CenterX;
        public float CenterY;
        public float Width;
        public float Height;
    }

    private static readonly SummaryEntry[] Entries = new SummaryEntry[MaxTrackedPlayers];
    private static readonly ScreenBoxEntry[] ScreenBoxes = new ScreenBoxEntry[MaxPublishedScreenBoxes];
    private static int _count;
    private static int _screenBoxCount;
    private static readonly object Sync = new();

    public static int ActiveScreenBoxCount => _screenBoxCount;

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

    /// <summary>
    /// <c>MobHealthBar</c> gibi ekran uzayı HUD modlarının co-op oyuncu barlarıyla üst üste binmesini önlemek için
    /// <c>1920x1080</c> referanslı kanvas koordinatlarında aktif ekip kutularını <c>0 B/frame</c> döndürür.
    /// </summary>
    public static bool TryGetActiveScreenBox(
        int index,
        out float centerX,
        out float centerY,
        out float width,
        out float height)
    {
        int count = _screenBoxCount;
        if ((uint)index >= (uint)count || (uint)index >= (uint)ScreenBoxes.Length)
        {
            centerX = 0f;
            centerY = 0f;
            width = 0f;
            height = 0f;
            return false;
        }

        ScreenBoxEntry box = ScreenBoxes[index];
        centerX = box.CenterX;
        centerY = box.CenterY;
        width = box.Width;
        height = box.Height;
        return true;
    }

    internal static void BeginPublishScreenBoxes()
    {
        _screenBoxCount = 0;
    }

    internal static void PublishScreenBox(float centerX, float centerY, float width, float height)
    {
        int idx = _screenBoxCount;
        if (idx >= MaxPublishedScreenBoxes)
        {
            return;
        }

        ScreenBoxes[idx] = new ScreenBoxEntry
        {
            CenterX = centerX,
            CenterY = centerY,
            Width = width,
            Height = height,
        };
        _screenBoxCount = idx + 1;
    }

    internal static void ClearScreenBoxes()
    {
        _screenBoxCount = 0;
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
        _screenBoxCount = 0;
        lock (Sync)
        {
            Array.Clear(Entries, 0, Entries.Length);
            _count = 0;
        }
    }
}
