using System;
using System.Collections.Generic;

namespace RaftSimplified.RaftQoL.Core;

public sealed class ArmoredDefenseOptions
{
    public bool Enabled { get; }
    public float EffectiveHealthMultiplier { get; }
    public bool IncludeReinforcedFoundations { get; }
    public bool IncludeSolidTier3Foundations { get; }
    public float GlobalAlertCooldownSeconds { get; }

    public ArmoredDefenseOptions(
        bool enabled = true,
        float effectiveHealthMultiplier = 2.0f,
        bool includeReinforcedFoundations = true,
        bool includeSolidTier3Foundations = true,
        float globalAlertCooldownSeconds = 22.0f)
    {
        Enabled = enabled;
        EffectiveHealthMultiplier = (float.IsNaN(effectiveHealthMultiplier) ||
                                     float.IsInfinity(effectiveHealthMultiplier) ||
                                     effectiveHealthMultiplier < 1.0f)
            ? 1.0f
            : Math.Min(effectiveHealthMultiplier, 10.0f);
        IncludeReinforcedFoundations = includeReinforcedFoundations;
        IncludeSolidTier3Foundations = includeSolidTier3Foundations;
        GlobalAlertCooldownSeconds = Math.Max(0f, globalAlertCooldownSeconds);
    }

    public static ArmoredDefenseOptions CreateDefault() => new();
}

/// <summary>
/// Zirhlandirilmis (Block.Reinforced / FoundationArmor) ve guclendirilmis saglam ahsap
/// (Solid Foundation / Advanced Collection Net: 382, 383, 387, 503) zeminlerin saldiri
/// altindayken RGD_Block kayit dosyasini bozmadan TAM 2.0x (veya ayarlanan carpan kadar)
/// efektif cana sahip olmasini saglayan kesirli hasar biriktirici motor.
/// </summary>
public sealed class ArmoredDefenseEngine
{
    // Raft Assembly-CSharp.dll dogrulanmis Solid Tier3 temel ve gelismis toplama agi indeksleri:
    // 382: Foundation_Tier3 (Solid foundation)
    // 383, 387: Foundation_Triangular_Tier3 (+ Mirrored)
    // 503: CollectionNet (Advanced collection net)
    private static readonly HashSet<int> SolidArmoredBlockIndices = new()
    {
        382,
        383,
        387,
        503,
    };

    private readonly object _sync = new();
    private readonly int _maxTrackedBlocks;
    private readonly Dictionary<int, float> _fractionalRemainders = new();
    private readonly Queue<int> _order = new();
    private float _lastAlertTimestamp = -9999f;

    public ArmoredDefenseEngine(int maxTrackedBlocks = 512)
    {
        _maxTrackedBlocks = Math.Max(16, maxTrackedBlocks);
    }

    public static bool IsArmoredOrFortifiedBlock(
        bool isReinforced,
        int buildableUniqueIndex,
        ArmoredDefenseOptions options)
    {
        if (options == null || !options.Enabled)
        {
            return false;
        }

        if (options.IncludeReinforcedFoundations && isReinforced)
        {
            return true;
        }

        if (options.IncludeSolidTier3Foundations && SolidArmoredBlockIndices.Contains(buildableUniqueIndex))
        {
            return true;
        }

        return false;
    }

    /// <summary>
    /// Gelen ham saldiri hasarini efektif can carpanina boler ve kesirli kalani blok bazinda saklar.
    /// Ornek: 100 canli blokta kopekbaligi 5 vururken 2.0x carpanda sirayla 2, 3, 2, 3... hasar uygular;
    /// boylece blok tam 200 ham hasara (20 yerine 40 isiriga = tam 2.000x cana) dayanir.
    /// </summary>
    public int ComputeMitigatedDamage(
        int blockInstanceId,
        int incomingDamage,
        bool isReinforced,
        int buildableUniqueIndex,
        ArmoredDefenseOptions options)
    {
        if (incomingDamage <= 0 || options == null || !options.Enabled)
        {
            return incomingDamage;
        }

        if (options.EffectiveHealthMultiplier <= 1.0001f ||
            !IsArmoredOrFortifiedBlock(isReinforced, buildableUniqueIndex, options))
        {
            return incomingDamage;
        }

        lock (_sync)
        {
            if (!_fractionalRemainders.TryGetValue(blockInstanceId, out float carry))
            {
                carry = 0f;
                while (_fractionalRemainders.Count >= _maxTrackedBlocks && _order.Count > 0)
                {
                    int evicted = _order.Dequeue();
                    _fractionalRemainders.Remove(evicted);
                }

                // Onarılan bloklardan kalan eski kuyruk girdileri birikmişse sınırla
                if (_order.Count > _maxTrackedBlocks * 2)
                {
                    _order.Clear();
                    foreach (int activeId in _fractionalRemainders.Keys)
                    {
                        _order.Enqueue(activeId);
                    }
                }

                _order.Enqueue(blockInstanceId);
            }

            float exactScaled = (incomingDamage / options.EffectiveHealthMultiplier) + carry;
            int integerDamage = (int)Math.Floor(exactScaled + 1e-5f);
            float nextCarry = Math.Max(0f, exactScaled - integerDamage);
            _fractionalRemainders[blockInstanceId] = nextCarry;
            return integerDamage;
        }
    }

    public void ClearBlockState(int blockInstanceId)
    {
        lock (_sync)
        {
            _fractionalRemainders.Remove(blockInstanceId);
        }
    }

    public bool TryAcquireAttackAlertSlot(float currentUnscaledTime, float cooldownSeconds)
    {
        lock (_sync)
        {
            if (currentUnscaledTime - _lastAlertTimestamp < Math.Max(0f, cooldownSeconds))
            {
                return false;
            }

            _lastAlertTimestamp = currentUnscaledTime;
            return true;
        }
    }

    public void ResetAll()
    {
        lock (_sync)
        {
            _fractionalRemainders.Clear();
            _order.Clear();
            _lastAlertTimestamp = -9999f;
        }
    }
}
