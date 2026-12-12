using System;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// Ağ paketleri arası yumuşak değer interpolasyonu ve modsuz arkadaş için doğrulanabilir vanilla yedek durum deposu.
/// </summary>
public sealed class CrewInterpolatedState
{
    public const float DefaultLerpSpeed = 14f;
    public const float SyncStaleTimeoutSeconds = 18f;

    private bool _hasSequence;
    private ushort _lastSequence;
    private float _lastPacketTime = -1f;
    private bool _hasTarget;
    private CrewSyncSnapshot _target;
    private bool _hasObservedVanillaSignals;
    private bool _lastVanillaPlayerDead;
    private bool _lastVanillaBeingCarried;
    private bool _lastVanillaSleeping;

    public CrewTelemetrySource TelemetrySource { get; private set; } = CrewTelemetrySource.None;
    public bool HasSyncedTelemetry => TelemetrySource == CrewTelemetrySource.Synced;

    public float Hp { get; private set; } = 1f;
    public float BonusHp { get; private set; }
    public float Thirst { get; private set; } = 1f;
    public float BonusThirst { get; private set; }
    public float Hunger { get; private set; } = 1f;
    public float BonusHunger { get; private set; }
    public float Oxygen { get; private set; } = 1f;
    public float Armor { get; private set; }
    public CrewStatusFlags Flags { get; private set; }

    public ushort LastAcceptedSequence => _lastSequence;

    public bool TryApplySyncedPacket(in CrewSyncMessage msg, float nowSeconds)
    {
        if (msg.Kind != CrewSyncPacketKind.State)
        {
            return false;
        }

        // Uzun sessizlik sonrası (örn. arkadaş düşüp yeniden bağlandığında) ilk paketi kabul et
        bool expiredSilence = _lastPacketTime >= 0f && (nowSeconds - _lastPacketTime) > SyncStaleTimeoutSeconds;
        if (_hasSequence && !expiredSilence && !CrewSyncProtocol.IsNewerSequence(msg.Sequence, _lastSequence))
        {
            return false;
        }

        _hasSequence = true;
        _lastSequence = msg.Sequence;
        _lastPacketTime = nowSeconds;

        bool firstSyncBind = TelemetrySource != CrewTelemetrySource.Synced || !_hasTarget;
        bool deadTransition = (Flags & CrewStatusFlags.Dead) != (msg.Snapshot.Flags & CrewStatusFlags.Dead);

        _target = msg.Snapshot;
        _hasTarget = true;
        TelemetrySource = CrewTelemetrySource.Synced;
        Flags = msg.Snapshot.Flags;

        // Baygınlık geçişinde veya ilk senkron paketinde anında oturt
        if (firstSyncBind || deadTransition)
        {
            SnapToTarget();
        }
        else
        {
            // Ani hasarlarda hasar barı anında tepki versin, geri kalan statlar paketler arası yumuşak aksın
            if (msg.Snapshot.Hp < Hp - 0.015f)
            {
                Hp = msg.Snapshot.Hp;
            }
        }

        return true;
    }

    public void ApplyLocalLiveSnapshot(in CrewSyncSnapshot snapshot)
    {
        _target = snapshot;
        _hasTarget = true;
        TelemetrySource = CrewTelemetrySource.Synced;
        Flags = snapshot.Flags;
        SnapToTarget();
    }

    /// <summary>
    /// Modsuz arkadaşlar için asla sahte açlık/susuzluk/nefes uydurmaz; yalnızca doğrulanabilir vanilla
    /// <c>Stats.stat_health</c>, <c>PlayerScript.IsDead</c>, <c>RessurectComponent.BeingCarried</c> ve <c>BedComponent.Sleeping</c> bilgilerini uygular.
    /// </summary>
    public void ApplyVanillaFallback(
        float healthNormalized,
        bool isDead,
        bool beingCarried,
        bool sleeping,
        bool carrying = false,
        bool ziplining = false,
        bool invulnerable = false)
    {
        if (TelemetrySource == CrewTelemetrySource.Synced)
        {
            return;
        }

        float safeHp = isDead ? 0f : CrewDamageChipState.SanitizeRatio(healthNormalized);
        CrewStatusFlags flags = CrewStatusFlags.None;
        if (isDead) flags |= CrewStatusFlags.Dead;
        if (beingCarried) flags |= CrewStatusFlags.BeingCarried;
        if (carrying) flags |= CrewStatusFlags.Carrying;
        if (sleeping) flags |= CrewStatusFlags.Sleeping;
        if (ziplining) flags |= CrewStatusFlags.Ziplining;
        if (invulnerable) flags |= CrewStatusFlags.Invulnerable;

        TelemetrySource = CrewTelemetrySource.VanillaFallback;
        Hp = safeHp;
        BonusHp = 0f;
        Thirst = 1f;
        BonusThirst = 0f;
        Hunger = 1f;
        BonusHunger = 0f;
        Oxygen = 1f;
        Armor = 0f;
        Flags = flags;
        _hasTarget = false;
        _hasObservedVanillaSignals = true;
        _lastVanillaPlayerDead = isDead;
        _lastVanillaBeingCarried = beingCarried;
        _lastVanillaSleeping = sleeping;
    }

    /// <summary>
    /// Senkronlu telemetri aktifken vanilla anlık geçiş sinyallerini kilitlemeden (non-latching) gözlemler.
    /// Senkron paketler (<c>[RSC|1|S]</c>) her zaman otoriter kalır; ancak yerel <c>Player.IsDead</c>
    /// <c>true -&gt; false</c> geçişi yaptığında (yatakta dirilme / yeniden doğma) bir sonraki paket beklenmeden
    /// baygınlık ve taşınma bayrakları anında temizlenir ve <c>BeingCarried</c> geçişleri canlı yansıtılır.
    /// </summary>
    public void ObserveVanillaImmediateSignals(bool vanillaPlayerDead, bool vanillaBeingCarried, bool vanillaSleeping)
    {
        bool prevDead = _hasObservedVanillaSignals && _lastVanillaPlayerDead;
        bool prevCarried = _hasObservedVanillaSignals && _lastVanillaBeingCarried;
        bool prevSleeping = _hasObservedVanillaSignals && _lastVanillaSleeping;

        _hasObservedVanillaSignals = true;
        _lastVanillaPlayerDead = vanillaPlayerDead;
        _lastVanillaBeingCarried = vanillaBeingCarried;
        _lastVanillaSleeping = vanillaSleeping;

        if (TelemetrySource != CrewTelemetrySource.Synced)
        {
            return;
        }

        CrewStatusFlags liveFlags = Flags;

        // Canlanma geçişi (true -> false): paket gecikmesini beklemeden BAYGIN / Taşınıyor bayrağını temizle
        if (prevDead && !vanillaPlayerDead)
        {
            liveFlags &= ~(CrewStatusFlags.Dead | CrewStatusFlags.BeingCarried);
            if (Hp <= 0.001f)
            {
                Hp = 0.25f;
            }

            if (_hasTarget)
            {
                float targetHp = _target.Hp <= 0.001f ? 0.25f : _target.Hp;
                _target = new CrewSyncSnapshot(
                    targetHp,
                    _target.BonusHp,
                    _target.Thirst,
                    _target.BonusThirst,
                    _target.Hunger,
                    _target.BonusHunger,
                    _target.Oxygen,
                    _target.Armor,
                    liveFlags);
            }
        }

        // Taşınma geçişlerini kilitlenmeden (non-latching) canlı yansıt
        if (!prevCarried && vanillaBeingCarried)
        {
            liveFlags |= CrewStatusFlags.BeingCarried;
        }
        else if (prevCarried && !vanillaBeingCarried)
        {
            liveFlags &= ~CrewStatusFlags.BeingCarried;
        }

        // Uyku sonlanması (true -> false) anında temizlensin; asla kilitlenmesin
        if (prevSleeping && !vanillaSleeping)
        {
            liveFlags &= ~CrewStatusFlags.Sleeping;
        }

        Flags = liveFlags;
    }

    public void Step(float deltaTime, float lerpSpeed = DefaultLerpSpeed)
    {
        if (TelemetrySource != CrewTelemetrySource.Synced || !_hasTarget)
        {
            return;
        }

        if (float.IsNaN(deltaTime) || deltaTime <= 0f)
        {
            return;
        }

        float t = Math.Clamp(Math.Max(1f, lerpSpeed) * Math.Min(deltaTime, 0.25f), 0f, 1f);
        Hp = MoveSmooth(Hp, _target.Hp, t);
        BonusHp = MoveSmooth(BonusHp, _target.BonusHp, t);
        Thirst = MoveSmooth(Thirst, _target.Thirst, t);
        BonusThirst = MoveSmooth(BonusThirst, _target.BonusThirst, t);
        Hunger = MoveSmooth(Hunger, _target.Hunger, t);
        BonusHunger = MoveSmooth(BonusHunger, _target.BonusHunger, t);
        Oxygen = MoveSmooth(Oxygen, _target.Oxygen, t);
        Armor = MoveSmooth(Armor, _target.Armor, t);
    }

    public void EvaluateSummary(out float hpNormalized, out bool isDowned, out bool isCritical)
    {
        isDowned = (Flags & CrewStatusFlags.Dead) != 0;
        hpNormalized = isDowned ? 0f : Math.Clamp(Hp, 0f, 1f);
        isCritical = !isDowned && (hpNormalized < CrewStatusVisibilityEvaluator.WellBeingLimit ||
                                   (HasSyncedTelemetry && Oxygen < CrewStatusVisibilityEvaluator.WellBeingLimit));
    }

    public void Reset()
    {
        _hasSequence = false;
        _lastSequence = 0;
        _lastPacketTime = -1f;
        _hasTarget = false;
        _target = default;
        _hasObservedVanillaSignals = false;
        _lastVanillaPlayerDead = false;
        _lastVanillaBeingCarried = false;
        _lastVanillaSleeping = false;
        TelemetrySource = CrewTelemetrySource.None;
        Hp = 1f;
        BonusHp = 0f;
        Thirst = 1f;
        BonusThirst = 0f;
        Hunger = 1f;
        BonusHunger = 0f;
        Oxygen = 1f;
        Armor = 0f;
        Flags = CrewStatusFlags.None;
    }

    private void SnapToTarget()
    {
        Hp = _target.Hp;
        BonusHp = _target.BonusHp;
        Thirst = _target.Thirst;
        BonusThirst = _target.BonusThirst;
        Hunger = _target.Hunger;
        BonusHunger = _target.BonusHunger;
        Oxygen = _target.Oxygen;
        Armor = _target.Armor;
    }

    private static float MoveSmooth(float current, float target, float t)
    {
        if (MathF.Abs(current - target) <= 0.0005f)
        {
            return target;
        }

        return current + (target - current) * t;
    }
}
