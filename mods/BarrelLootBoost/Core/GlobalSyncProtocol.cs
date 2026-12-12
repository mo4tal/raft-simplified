using System;
using System.Globalization;

namespace RaftSimplified.BarrelLootBoost.Core;

public enum GlobalSyncEventKind
{
    StateSync = 0,
    StageUnlocked = 1,
    LoreUnlocked = 2,
    LegendaryLoot = 3,
    RaftAttackAlert = 4,
}

public sealed class GlobalSyncPayload
{
    public GlobalSyncEventKind Kind { get; }
    public ProgressionStage Stage { get; }
    public int SalvageXp { get; }
    public uint LoreMask { get; }
    public int ChapterId { get; }
    public bool IsArmoredBlock { get; }
    public int BlockHealthPercent { get; }
    public string DetailText { get; }

    public GlobalSyncPayload(
        GlobalSyncEventKind kind,
        ProgressionStage stage = ProgressionStage.Stage0_EarlyRaft,
        int salvageXp = 0,
        uint loreMask = 0u,
        int chapterId = 0,
        bool isArmoredBlock = false,
        int blockHealthPercent = 100,
        string? detailText = null)
    {
        Kind = kind;
        Stage = (ProgressionStage)Math.Clamp((int)stage, 0, 4);
        SalvageXp = Math.Max(0, salvageXp);
        LoreMask = loreMask;
        ChapterId = Math.Max(0, chapterId);
        IsArmoredBlock = isArmoredBlock;
        BlockHealthPercent = Math.Clamp(blockHealthPercent, 0, 100);
        DetailText = CleanField(detailText);
    }

    private static string CleanField(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return string.Empty;
        }

        return AsciiTurkish.Sanitize(raw!.Replace('|', '/').Replace(']', ')').Replace('\n', ' ').Replace('\r', ' ').Trim());
    }
}

/// <summary>
/// Vanilla Message_IngameChat uzerinden güvenli, desync yaratmayan cok oyunculu
/// ortak sal durumu, lore ve saldiri uyarisi senkronizasyon protokolu.
/// </summary>
public static class GlobalSyncProtocol
{
    public const string Prefix = "[RSG|1|";

    public static string Encode(GlobalSyncPayload payload)
    {
        if (payload == null)
        {
            throw new ArgumentNullException(nameof(payload));
        }

        string kindCode = payload.Kind switch
        {
            GlobalSyncEventKind.StateSync => "SYNC",
            GlobalSyncEventKind.StageUnlocked => "STAGE",
            GlobalSyncEventKind.LoreUnlocked => "LORE",
            GlobalSyncEventKind.LegendaryLoot => "LEGEND",
            GlobalSyncEventKind.RaftAttackAlert => "ATTACK",
            _ => "SYNC",
        };

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0}{1}|{2}|{3}|{4}|{5}|{6}|{7}|{8}]",
            Prefix,
            kindCode,
            (int)payload.Stage,
            payload.SalvageXp,
            payload.LoreMask,
            payload.ChapterId,
            payload.IsArmoredBlock ? 1 : 0,
            payload.BlockHealthPercent,
            payload.DetailText);
    }

    public static bool TryDecode(string? wireText, out GlobalSyncPayload? payload)
    {
        payload = null;
        if (string.IsNullOrEmpty(wireText))
        {
            return false;
        }

        string trimmed = wireText!.Trim();
        if (!trimmed.StartsWith(Prefix, StringComparison.Ordinal) ||
            !trimmed.EndsWith("]", StringComparison.Ordinal))
        {
            return false;
        }

        string inner = trimmed.Substring(Prefix.Length, trimmed.Length - Prefix.Length - 1);
        string[] parts = inner.Split('|');
        if (parts.Length < 8)
        {
            return false;
        }

        GlobalSyncEventKind kind;
        switch (parts[0])
        {
            case "SYNC":
                kind = GlobalSyncEventKind.StateSync;
                break;
            case "STAGE":
                kind = GlobalSyncEventKind.StageUnlocked;
                break;
            case "LORE":
                kind = GlobalSyncEventKind.LoreUnlocked;
                break;
            case "LEGEND":
                kind = GlobalSyncEventKind.LegendaryLoot;
                break;
            case "ATTACK":
                kind = GlobalSyncEventKind.RaftAttackAlert;
                break;
            default:
                return false;
        }

        if (!int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int stageInt) ||
            !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int xp) ||
            !uint.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint loreMask) ||
            !int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int chapterId) ||
            !int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int armoredInt) ||
            !int.TryParse(parts[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hpPct))
        {
            return false;
        }

        string detail = parts.Length == 8
            ? parts[7]
            : string.Join("/", parts, 7, parts.Length - 7);

        payload = new GlobalSyncPayload(
            kind: kind,
            stage: (ProgressionStage)Math.Clamp(stageInt, 0, 4),
            salvageXp: xp,
            loreMask: loreMask,
            chapterId: chapterId,
            isArmoredBlock: armoredInt != 0,
            blockHealthPercent: hpPct,
            detailText: detail);
        return true;
    }

    public static string FormatGlobalChatAnnouncement(GlobalSyncPayload payload, string? senderName = null)
    {
        if (payload == null)
        {
            return string.Empty;
        }

        string who = string.IsNullOrWhiteSpace(senderName) ? "Ekip" : AsciiTurkish.Sanitize(senderName!.Trim());

        switch (payload.Kind)
        {
            case GlobalSyncEventKind.StageUnlocked:
            {
                string stageName = ProgressionEvaluator.GetStageDisplayName(payload.Stage);
                string reason = string.IsNullOrEmpty(payload.DetailText) ? string.Empty : $" ({payload.DetailText})";
                return AsciiTurkish.Sanitize(
                    $"<color=#6BE3FF>[Sal Seviyesi]</color> Ekip yeni asamaya gecti -> <b>{stageName}</b>{reason}");
            }

            case GlobalSyncEventKind.LoreUnlocked:
            {
                LoreChapter? ch = LoreCatalog.GetById(payload.ChapterId);
                if (ch != null)
                {
                    return AsciiTurkish.Sanitize(
                        $"<color=#FFD27D>[Konvoy Kaydi #{ch.Id}/{LoreCatalog.TotalChapters}]</color> {who} muhurlu kayit buldu: " +
                        $"<b>{ch.Title}</b> - \"{ch.StoryText}\"");
                }

                return AsciiTurkish.Sanitize(
                    $"<color=#FFD27D>[Konvoy Kaydi #{payload.ChapterId}]</color> {who} yeni bir konvoy sisesi kesfetti!");
            }

            case GlobalSyncEventKind.LegendaryLoot:
            {
                string summary = string.IsNullOrEmpty(payload.DetailText) ? "Buyuk ikmal paketi" : payload.DetailText;
                return AsciiTurkish.Sanitize(
                    $"<color=#FFB84D>[Okyanus Ganimeti]</color> {who} Efsanevi Tufan Kasasi cikardi! ({summary})");
            }

            case GlobalSyncEventKind.RaftAttackAlert:
            {
                return payload.IsArmoredBlock
                    ? AsciiTurkish.Sanitize(
                        $"<color=#FF9E64>[Sal Savunma]</color> Kopekbaligi guclendirilmis zemine saldiriyor! (2x Zirh Korumasi | Can: %{payload.BlockHealthPercent})")
                    : AsciiTurkish.Sanitize(
                        $"<color=#FF7A7A>[Sal Savunma]</color> Dikkat: Kopekbaligi sal temelini isiriyor! (Can: %{payload.BlockHealthPercent})");
            }

            default:
                return string.Empty;
        }
    }
}
