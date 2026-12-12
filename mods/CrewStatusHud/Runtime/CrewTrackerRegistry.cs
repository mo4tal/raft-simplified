using System;
using System.Collections.Generic;
using RaftSimplified.CrewStatusHud.Core;
using UnityEngine;

namespace RaftSimplified.CrewStatusHud.Runtime;

/// <summary>
/// Tek bir izlenen co-op (veya 3. şahıs yerel) oyuncunun önbellekli bileşenleri ve canlı durumu.
/// </summary>
internal sealed class TrackedCrewMember
{
    public Network_Player Player = null!;
    public int EntityInstanceId;
    public ulong SteamId;
    public bool IsLocalPlayer;

    public PlayerStats? Stats;
    public Player? PlayerScript;
    public RessurectComponent? Ressurect;
    public BedComponent? Bed;
    public PersonController? Person;
    public ZiplinePlayer? Zipline;
    public CarryingComponent? Carrying;
    public ArmorHandler? Armor;
    public MeshRenderer? VanillaNameTagRenderer;

    public CrewInterpolatedState State = null!;
    public CrewDamageChipState PersistentChipState;
    public CrewVanillaHealthEstimator VanillaEstimator;
    public float SubBarsExpandFactor = 1f;
    public float FocusAlphaFactor = CrewStatusVisibilityEvaluator.DefaultBarOpacity;
    public bool HasInitializedRuntimeMotion;

    public string LastRawVisualName = string.Empty;
    public string LastRawCharName = string.Empty;
    public string CachedDisplayName = "Oyuncu";

    public int LastOcclusionCheckFrame = -999;
    public bool IsOccluded;
    public float OcclusionVisibility = 1f;
    public int StaggerSeed;

    public float JoinTimeUnscaled = -1f;
    public int HandshakeRetryCount;
}

/// <summary>
/// <c>FindObjectsOfType</c> taraması olmadan <see cref="Network_Player"/> yaşam döngüsünü ve
/// <c>[RSC|1|...]</c> senkron paketlerini yöneten sıfır-taramalı oyuncu kayıt defteri.
/// </summary>
internal sealed class CrewTrackerRegistry
{
    private const int MaxSyncStates = 32;

    private readonly List<TrackedCrewMember> _members = new(16);
    private readonly Dictionary<int, TrackedCrewMember> _byEntityId = new(16);
    private readonly Dictionary<ulong, CrewInterpolatedState> _syncStatesBySteamId = new(16);

    public int Count => _members.Count;
    public TrackedCrewMember this[int index] => _members[index];

    public void RegisterOrUpdatePlayer(Network_Player? player)
    {
        if (player == null)
        {
            return;
        }

        int entityId = player.GetInstanceID();
        if (entityId == 0)
        {
            return;
        }

        ulong steamId = player.steamID.Id;
        CrewInterpolatedState syncState = GetOrCreateSyncState(steamId);

        if (_byEntityId.TryGetValue(entityId, out TrackedCrewMember existing))
        {
            bool steamIdChanged = existing.SteamId != steamId;
            existing.Player = player;
            existing.SteamId = steamId;
            existing.IsLocalPlayer = player.IsLocalPlayer;
            existing.State = syncState;
            if (steamIdChanged && !syncState.HasSyncedTelemetry)
            {
                existing.JoinTimeUnscaled = -1f;
                existing.HandshakeRetryCount = 0;
            }

            CacheComponents(existing, player);
            RefreshDisplayName(existing);
            return;
        }

        var entry = new TrackedCrewMember
        {
            Player = player,
            EntityInstanceId = entityId,
            SteamId = steamId,
            IsLocalPlayer = player.IsLocalPlayer,
            State = syncState,
            OcclusionVisibility = 1f,
            StaggerSeed = entityId & 7,
        };

        CacheComponents(entry, player);
        RefreshDisplayName(entry);

        _members.Add(entry);
        _byEntityId[entityId] = entry;
    }

    public int UnregisterByEntityId(int entityId)
    {
        if (!_byEntityId.TryGetValue(entityId, out TrackedCrewMember member))
        {
            return 0;
        }

        _byEntityId.Remove(entityId);
        int idx = _members.IndexOf(member);
        if (idx >= 0)
        {
            int last = _members.Count - 1;
            if (idx != last)
            {
                _members[idx] = _members[last];
            }

            _members.RemoveAt(last);
        }

        if (!member.IsLocalPlayer && member.SteamId != 0uL)
        {
            _syncStatesBySteamId.Remove(member.SteamId);
            CrewStatusExternalApi.RemovePlayerSummary(member.SteamId);
        }

        return entityId;
    }

    public void RemoveBySteamId(ulong steamId)
    {
        if (steamId == 0uL)
        {
            return;
        }

        for (int i = _members.Count - 1; i >= 0; i--)
        {
            if (_members[i].SteamId == steamId)
            {
                int id = _members[i].EntityInstanceId;
                UnregisterByEntityId(id);
            }
        }

        _syncStatesBySteamId.Remove(steamId);
        CrewStatusExternalApi.RemovePlayerSummary(steamId);
    }

    public void RemoveAtSwapBack(int index)
    {
        if (index < 0 || index >= _members.Count)
        {
            return;
        }

        TrackedCrewMember member = _members[index];
        _byEntityId.Remove(member.EntityInstanceId);

        int last = _members.Count - 1;
        if (index != last)
        {
            _members[index] = _members[last];
        }

        _members.RemoveAt(last);

        if (!member.IsLocalPlayer && member.SteamId != 0uL)
        {
            CrewStatusExternalApi.RemovePlayerSummary(member.SteamId);
        }
    }

    public void BootstrapExistingPlayers()
    {
        Raft_Network? net = ComponentManager<Raft_Network>.Value;
        if (net != null)
        {
            Network_Player? local = net.GetLocalPlayer();
            if (local != null)
            {
                RegisterOrUpdatePlayer(local);
            }

            if (net.remoteUsers != null)
            {
                foreach (KeyValuePair<Network_UserId, Network_Player> kv in net.remoteUsers)
                {
                    if (kv.Value != null)
                    {
                        RegisterOrUpdatePlayer(kv.Value);
                    }
                }
            }
        }
        else
        {
            Network_Player? localOnly = ComponentManager<Network_Player>.Value;
            if (localOnly != null)
            {
                RegisterOrUpdatePlayer(localOnly);
            }
        }
    }

    public bool TryApplyIncomingSyncPacket(ulong senderSteamId, in CrewSyncMessage msg, float nowSeconds)
    {
        if (senderSteamId == 0uL)
        {
            return false;
        }

        CrewInterpolatedState state = GetOrCreateSyncState(senderSteamId);
        return state.TryApplySyncedPacket(in msg, nowSeconds);
    }

    public static CrewSyncSnapshot CaptureLiveSnapshot(TrackedCrewMember member)
    {
        PlayerStats? stats = member.Stats;
        float hp = (stats != null && stats.stat_health != null) ? stats.stat_health.NormalValue : 1f;
        float bonusHp = (stats != null && stats.stat_BonusHealth != null) ? stats.stat_BonusHealth.NormalValue : 0f;

        float thirst = 1f;
        float bonusThirst = 0f;
        if (stats != null && stats.stat_thirst != null)
        {
            if (stats.stat_thirst.Normal != null)
            {
                thirst = stats.stat_thirst.Normal.NormalValue;
            }

            if (stats.stat_thirst.Bonus != null)
            {
                bonusThirst = stats.stat_thirst.Bonus.NormalValue;
            }
        }

        float hunger = 1f;
        float bonusHunger = 0f;
        if (stats != null && stats.stat_hunger != null)
        {
            if (stats.stat_hunger.Normal != null)
            {
                hunger = stats.stat_hunger.Normal.NormalValue;
            }

            if (stats.stat_hunger.Bonus != null)
            {
                bonusHunger = stats.stat_hunger.Bonus.NormalValue;
            }
        }

        float oxygen = (stats != null && stats.stat_oxygen != null) ? stats.stat_oxygen.NormalValue : 1f;
        float armor = member.Armor != null ? member.Armor.DamageReduction : 0f;
        CrewStatusFlags flags = BuildFlagsFromMember(member);

        if ((flags & CrewStatusFlags.Dead) != 0)
        {
            hp = 0f;
        }

        return new CrewSyncSnapshot(hp, bonusHp, thirst, bonusThirst, hunger, bonusHunger, oxygen, armor, flags);
    }

    public void RefreshMemberTelemetry(TrackedCrewMember member, float deltaTime)
    {
        if (member.IsLocalPlayer)
        {
            CrewSyncSnapshot live = CaptureLiveSnapshot(member);
            member.State.ApplyLocalLiveSnapshot(in live);
            return;
        }

        if (member.Player != null)
        {
            ulong liveSteamId = member.Player.steamID.Id;
            if (liveSteamId != 0uL && liveSteamId != member.SteamId)
            {
                member.SteamId = liveSteamId;
                member.State = GetOrCreateSyncState(member.SteamId);
                if (!member.State.HasSyncedTelemetry)
                {
                    member.JoinTimeUnscaled = -1f;
                    member.HandshakeRetryCount = 0;
                }
            }
        }

        // Uzak oyuncularda ASLA member.Stats.IsDead (stat_health <= 0) kontrol edilmez;
        // Raft pasif remote HP yenilenmesini senkronlamadığı için hayattaki oyuncuda sahte BAYGIN üretir.
        bool isDead = member.PlayerScript != null && member.PlayerScript.IsDead;
        bool beingCarried = member.Ressurect != null && member.Ressurect.BeingCarried;
        bool sleeping = member.Bed != null && member.Bed.Sleeping;

        if (member.State.HasSyncedTelemetry)
        {
            member.State.Step(deltaTime);
            member.State.ObserveVanillaImmediateSignals(isDead, beingCarried, sleeping);
        }
        else
        {
            float rawHp = (member.Stats != null && member.Stats.stat_health != null)
                ? member.Stats.stat_health.NormalValue
                : 1f;
            float hp = member.VanillaEstimator.ObserveRawVanillaSample(
                rawHp,
                isDead,
                sleeping,
                Time.unscaledTime,
                deltaTime);

            bool carrying = (member.Ressurect != null && member.Ressurect.IsCarrying) ||
                            (member.Carrying != null && member.Carrying.IsCarrying);
            bool ziplining = member.Zipline != null && member.Zipline.IsAttachedToZipline;
            bool invulnerable = member.Stats != null && member.Stats.IsInvurnerable;

            member.State.ApplyVanillaFallback(hp, isDead, beingCarried, sleeping, carrying, ziplining, invulnerable);
        }

        if (member.SteamId != 0uL)
        {
            member.State.EvaluateSummary(out float hpNorm, out bool downed, out bool critical);
            CrewStatusExternalApi.UpsertPlayerSummary(member.SteamId, hpNorm, downed, critical);
        }
    }

    public void NotifyPlayerEntityDamaged(Network_Entity entity, float damage, float unscaledNow)
    {
        if (entity == null || damage <= 0f)
        {
            return;
        }

        for (int i = 0; i < _members.Count; i++)
        {
            TrackedCrewMember member = _members[i];
            if (ReferenceEquals(member.Stats, entity))
            {
                if (!member.IsLocalPlayer && !member.State.HasSyncedTelemetry)
                {
                    float maxHp = (member.Stats != null && member.Stats.stat_health != null && member.Stats.stat_health.Max > 0.01f)
                        ? member.Stats.stat_health.Max
                        : 100f;
                    member.VanillaEstimator.NotifyExplicitDamage(damage / maxHp, unscaledNow);
                }

                break;
            }
        }
    }

    public static void RefreshDisplayName(TrackedCrewMember member)
    {
        Network_Player player = member.Player;
        string rawVisual = player.visualName ?? string.Empty;
        string rawChar = player.characterSettings != null ? (player.characterSettings.Name ?? string.Empty) : string.Empty;

        if (string.Equals(member.LastRawVisualName, rawVisual, StringComparison.Ordinal) &&
            string.Equals(member.LastRawCharName, rawChar, StringComparison.Ordinal))
        {
            return;
        }

        member.LastRawVisualName = rawVisual;
        member.LastRawCharName = rawChar;

        if (!string.IsNullOrWhiteSpace(rawVisual))
        {
            member.CachedDisplayName = rawVisual.Trim();
        }
        else if (!string.IsNullOrWhiteSpace(rawChar))
        {
            member.CachedDisplayName = rawChar.Trim();
        }
        else
        {
            member.CachedDisplayName = "Oyuncu";
        }

        CrewFontProvider.TryPrewarmPlayerName(member.CachedDisplayName);
    }

    public static void SyncVanillaNameTagRenderer(TrackedCrewMember member, bool suppressVanilla)
    {
        if (member.IsLocalPlayer || member.Player == null)
        {
            return;
        }

        if (member.VanillaNameTagRenderer == null && member.Player.playerNameTextMesh != null)
        {
            member.VanillaNameTagRenderer = member.Player.playerNameTextMesh.GetComponent<MeshRenderer>();
        }

        if (member.VanillaNameTagRenderer != null)
        {
            bool desiredEnabled = !suppressVanilla;
            if (member.VanillaNameTagRenderer.enabled != desiredEnabled)
            {
                member.VanillaNameTagRenderer.enabled = desiredEnabled;
            }
        }
    }

    public void SyncAllVanillaNameTags(bool suppressVanilla)
    {
        for (int i = 0; i < _members.Count; i++)
        {
            SyncVanillaNameTagRenderer(_members[i], suppressVanilla);
        }
    }

    public void Clear()
    {
        SyncAllVanillaNameTags(suppressVanilla: false);
        _members.Clear();
        _byEntityId.Clear();
        _syncStatesBySteamId.Clear();
        CrewStatusExternalApi.ClearAll();
    }

    private CrewInterpolatedState GetOrCreateSyncState(ulong steamId)
    {
        if (steamId == 0uL)
        {
            return new CrewInterpolatedState();
        }

        if (_syncStatesBySteamId.TryGetValue(steamId, out CrewInterpolatedState existing))
        {
            return existing;
        }

        if (_syncStatesBySteamId.Count >= MaxSyncStates)
        {
            _syncStatesBySteamId.Clear();
        }

        var created = new CrewInterpolatedState();
        _syncStatesBySteamId[steamId] = created;
        return created;
    }

    private static void CacheComponents(TrackedCrewMember entry, Network_Player player)
    {
        entry.Stats = player.Stats != null ? player.Stats : player.GetComponent<PlayerStats>();
        entry.PlayerScript = player.PlayerScript != null ? player.PlayerScript : player.GetComponent<Player>();
        entry.Ressurect = player.RessurectComponent;
        entry.Bed = player.BedComponent;
        entry.Person = player.PersonController;
        entry.Zipline = player.ZiplinePlayer;
        entry.Carrying = player.CarryingComponent;
        if (entry.Armor == null)
        {
            entry.Armor = player.GetComponent<ArmorHandler>();
        }

        if (!player.IsLocalPlayer && entry.VanillaNameTagRenderer == null && player.playerNameTextMesh != null)
        {
            entry.VanillaNameTagRenderer = player.playerNameTextMesh.GetComponent<MeshRenderer>();
        }
    }

    private static CrewStatusFlags BuildFlagsFromMember(TrackedCrewMember member)
    {
        CrewStatusFlags flags = CrewStatusFlags.None;

        bool isDead = (member.PlayerScript != null && member.PlayerScript.IsDead) ||
                      (member.IsLocalPlayer && member.Stats != null && member.Stats.IsDead);
        if (isDead) flags |= CrewStatusFlags.Dead;

        if (member.Ressurect != null)
        {
            if (member.Ressurect.BeingCarried) flags |= CrewStatusFlags.BeingCarried;
            if (member.Ressurect.IsCarrying) flags |= CrewStatusFlags.Carrying;
        }

        if (member.Carrying != null && member.Carrying.IsCarrying)
        {
            flags |= CrewStatusFlags.Carrying;
        }

        if (member.Bed != null && member.Bed.Sleeping)
        {
            flags |= CrewStatusFlags.Sleeping;
        }

        bool underwater = member.Person != null &&
                          member.Person.SubmersionState != UltimateWater.SubmersionState.None;
        if (underwater)
        {
            flags |= CrewStatusFlags.Underwater;
        }

        PlayerStats? stats = member.Stats;
        if (stats != null)
        {
            bool consuming =
                (stats.stat_hunger != null &&
                 ((stats.stat_hunger.normalConsumable != null && stats.stat_hunger.normalConsumable.Consuming) ||
                  (stats.stat_hunger.bonusConsumable != null && stats.stat_hunger.bonusConsumable.Consuming))) ||
                (stats.stat_thirst != null &&
                 ((stats.stat_thirst.normalConsumable != null && stats.stat_thirst.normalConsumable.Consuming) ||
                  (stats.stat_thirst.bonusConsumable != null && stats.stat_thirst.bonusConsumable.Consuming)));
            if (consuming) flags |= CrewStatusFlags.Consuming;

            if (stats.IsInvurnerable || (member.IsLocalPlayer && GameModeValueManager.IsPlayerInvurnerable))
            {
                flags |= CrewStatusFlags.Invulnerable;
            }

            if (stats.hasDeathPrevention)
            {
                flags |= CrewStatusFlags.DeathPrevention;
            }

            if (stats.buffManager != null && stats.buffManager.BuffResult != null)
            {
                float estDmg = stats.buffManager.BuffResult.estimatedDamage;
                if (estDmg < -0.01f)
                {
                    flags |= CrewStatusFlags.Healing;
                }
                else if (estDmg > 0.01f)
                {
                    flags |= CrewStatusFlags.DamageOverTime;
                }
            }
        }

        if (member.Zipline != null && member.Zipline.IsAttachedToZipline)
        {
            flags |= CrewStatusFlags.Ziplining;
        }

        return flags;
    }
}
