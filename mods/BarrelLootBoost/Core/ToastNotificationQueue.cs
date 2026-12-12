using System;
using System.Collections.Generic;

namespace RaftSimplified.BarrelLootBoost.Core;

public enum ToastIconKind
{
    ConvoyScroll = 0,
    LegendaryStar = 1,
    ArmorShield = 2,
    StageCompass = 3,
    SeaChartMap = 4,
    MasteryBadge = 5,
}

public sealed class ToastNotificationItem
{
    public long SequenceId { get; }
    public string CategoryTag { get; set; }
    public string Title { get; set; }
    public string Body { get; set; }
    public string AccentHex { get; set; }
    public ToastIconKind IconKind { get; set; }
    public float DurationSeconds { get; set; }
    public float RemainingSeconds { get; set; }
    public float ElapsedSeconds { get; set; }
    public string CoalesceKey { get; set; }
    public int RepeatCount { get; set; }

    public ToastNotificationItem(
        long sequenceId,
        string categoryTag,
        string title,
        string body,
        string accentHex,
        ToastIconKind iconKind,
        float durationSeconds,
        string coalesceKey)
    {
        SequenceId = sequenceId;
        CategoryTag = categoryTag;
        Title = title;
        Body = body;
        AccentHex = accentHex;
        IconKind = iconKind;
        DurationSeconds = Math.Max(1.5f, durationSeconds);
        RemainingSeconds = DurationSeconds;
        ElapsedSeconds = 0f;
        CoalesceKey = coalesceKey;
        RepeatCount = 1;
    }

    public float NormalizedRemaining =>
        DurationSeconds > 0.001f ? Math.Clamp(RemainingSeconds / DurationSeconds, 0f, 1f) : 0f;
}

/// <summary>
/// Sağ üst bildirim yığını için sıfır oyun-bağımlılıklı, akıllı birleştirmeli (coalescing)
/// ve öncelik korumalı geçici bildirim kuyruğu yöneticisi.
/// </summary>
public sealed class ToastNotificationQueue
{
    public const int DefaultMaxVisible = 3;
    public const int MaxPendingBacklog = 12;

    private readonly List<ToastNotificationItem> _active = new(DefaultMaxVisible);
    private readonly List<ToastNotificationItem> _pending = new(MaxPendingBacklog);
    private readonly int _maxVisible;
    private long _nextSequenceId;

    public ToastNotificationQueue(int maxVisible = DefaultMaxVisible)
    {
        _maxVisible = Math.Clamp(maxVisible, 1, 5);
    }

    public int ActiveCount => _active.Count;

    public int PendingCount => _pending.Count;

    public IReadOnlyList<ToastNotificationItem> ActiveItems => _active;

    public ToastNotificationItem Enqueue(
        string categoryTag,
        string title,
        string body,
        string accentHex = "#E8B960",
        ToastIconKind iconKind = ToastIconKind.ConvoyScroll,
        float durationSeconds = 5.5f,
        string? coalesceKey = null)
    {
        string safeTag = SanitizeSingleLine(categoryTag, 38, "BİLDİRİM");
        string safeTitle = SanitizeSingleLine(title, 62, "Bilgi");
        string safeBody = SanitizeBody(body, 170);
        string safeAccent = NormalizeHexColor(accentHex);
        float safeDuration = Math.Clamp(float.IsNaN(durationSeconds) ? 5.5f : durationSeconds, 2.0f, 15.0f);
        string key = string.IsNullOrWhiteSpace(coalesceKey) ? string.Empty : coalesceKey!.Trim();

        if (key.Length > 0)
        {
            for (int i = 0; i < _active.Count; i++)
            {
                ToastNotificationItem existing = _active[i];
                if (string.Equals(existing.CoalesceKey, key, StringComparison.Ordinal))
                {
                    existing.CategoryTag = safeTag;
                    existing.Title = safeTitle;
                    existing.Body = safeBody;
                    existing.AccentHex = safeAccent;
                    existing.IconKind = iconKind;
                    existing.DurationSeconds = safeDuration;
                    existing.RemainingSeconds = safeDuration;
                    existing.ElapsedSeconds = Math.Min(existing.ElapsedSeconds, 0.22f);
                    existing.RepeatCount++;
                    return existing;
                }
            }

            for (int i = 0; i < _pending.Count; i++)
            {
                ToastNotificationItem existing = _pending[i];
                if (string.Equals(existing.CoalesceKey, key, StringComparison.Ordinal))
                {
                    existing.CategoryTag = safeTag;
                    existing.Title = safeTitle;
                    existing.Body = safeBody;
                    existing.AccentHex = safeAccent;
                    existing.IconKind = iconKind;
                    existing.DurationSeconds = safeDuration;
                    existing.RemainingSeconds = safeDuration;
                    existing.RepeatCount++;
                    return existing;
                }
            }
        }

        var item = new ToastNotificationItem(
            ++_nextSequenceId,
            safeTag,
            safeTitle,
            safeBody,
            safeAccent,
            iconKind,
            safeDuration,
            key);

        if (_active.Count < _maxVisible)
        {
            _active.Add(item);
        }
        else
        {
            if (_pending.Count >= MaxPendingBacklog)
            {
                _pending.RemoveAt(0);
            }

            _pending.Add(item);
        }

        return item;
    }

    public bool Tick(float deltaSeconds, bool pauseDecay = false)
    {
        if (float.IsNaN(deltaSeconds) || deltaSeconds <= 0f)
        {
            return false;
        }

        bool changed = false;
        float dt = Math.Min(deltaSeconds, 0.25f);

        for (int i = _active.Count - 1; i >= 0; i--)
        {
            ToastNotificationItem item = _active[i];
            item.ElapsedSeconds += dt;
            if (!pauseDecay)
            {
                item.RemainingSeconds -= dt;
                if (item.RemainingSeconds <= 0f)
                {
                    _active.RemoveAt(i);
                    changed = true;
                }
            }
        }

        while (_active.Count < _maxVisible && _pending.Count > 0)
        {
            ToastNotificationItem next = _pending[0];
            _pending.RemoveAt(0);
            next.ElapsedSeconds = 0f;
            _active.Add(next);
            changed = true;
        }

        return changed;
    }

    public void Clear()
    {
        _active.Clear();
        _pending.Clear();
    }

    private static string SanitizeSingleLine(string? raw, int maxLen, string fallback)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return fallback;
        }

        string cleaned = raw!.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return cleaned.Length > maxLen ? cleaned.Substring(0, maxLen - 1) + "…" : cleaned;
    }

    private static string SanitizeBody(string? raw, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        string cleaned = raw!.Replace('\r', ' ').Replace('\n', ' ').Trim();
        return cleaned.Length > maxLen ? cleaned.Substring(0, maxLen - 1) + "…" : cleaned;
    }

    private static string NormalizeHexColor(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return "#E8B960";
        }

        string trimmed = hex!.Trim();
        if (!trimmed.StartsWith("#", StringComparison.Ordinal))
        {
            trimmed = "#" + trimmed;
        }

        return (trimmed.Length == 7 || trimmed.Length == 9) ? trimmed : "#E8B960";
    }
}
