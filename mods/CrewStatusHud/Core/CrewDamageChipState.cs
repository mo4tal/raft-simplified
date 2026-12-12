using System;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// RPG tarzı gecikmeli fildişi hasar izi (<c>0.22s</c> bekleme + akıcı kayma), altın bonus kalkan hasar izi,
/// zümrüt-adaçayı iyileşme vurgusu, darbe ölçek tepkisi ve vuruş parlaması durum makinesi.
/// Saf değer tipidir (kare içi <c>0 B</c> tahsisat).
/// </summary>
public struct CrewDamageChipState
{
    public const float DefaultHoldSeconds = 0.22f;
    public const float DefaultGlideSpeedPerSecond = 1.65f;
    public const float DefaultFlashDurationSeconds = 0.15f;
    public const float DefaultImpactPopDurationSeconds = 0.14f;
    public const float DefaultDeltaDisplaySeconds = 0.80f;
    public const float DefaultRecentCombatHoldSeconds = 4.5f;
    public const float DefaultHealGlideSpeedPerSecond = 1.55f;

    private const float RatioEpsilon = 0.0005f;
    private const float MaxSafeDeltaTime = 2.5f;

    private float _flashTimer;
    private float _flashDuration;
    private float _impactPopTimer;
    private float _impactPopDuration;
    private float _deltaTimer;
    private float _deltaDuration;
    private float _bonusHoldTimer;
    private float _recentCombatTimer;
    private bool _isInitialized;

    public float PrimaryRatio { get; private set; }
    public float ChipRatio { get; private set; }
    public float HoldTimer { get; private set; }
    public float BonusPrimaryRatio { get; private set; }
    public float BonusChipRatio { get; private set; }
    public float HealOriginRatio { get; private set; }
    public int DisplayedSignedDelta { get; private set; }
    public bool IsInitialized => _isInitialized;

    public bool IsInRecentCombat => _recentCombatTimer > 0f;

    public float FlashNormalized =>
        (_flashDuration > 0.0001f && _flashTimer > 0f)
            ? Math.Clamp(_flashTimer / _flashDuration, 0f, 1f)
            : 0f;

    public float ImpactPopNormalized =>
        (_impactPopDuration > 0.0001f && _impactPopTimer > 0f)
            ? Math.Clamp(_impactPopTimer / _impactPopDuration, 0f, 1f)
            : 0f;

    public float HealHighlightAlpha =>
        (_isInitialized && PrimaryRatio > HealOriginRatio + RatioEpsilon)
            ? Math.Clamp((PrimaryRatio - HealOriginRatio) * 6f, 0.25f, 1f)
            : 0f;

    public float DeltaAlpha
    {
        get
        {
            if (_deltaDuration <= 0.0001f || _deltaTimer <= 0f || DisplayedSignedDelta == 0)
            {
                return 0f;
            }

            float t = Math.Clamp(_deltaTimer / _deltaDuration, 0f, 1f);
            return t >= 0.40f ? 1f : (t / 0.40f);
        }
    }

    public static float SanitizeRatio(float ratio)
    {
        if (float.IsNaN(ratio) || float.IsNegativeInfinity(ratio) || ratio <= 0f)
        {
            return 0f;
        }

        if (float.IsPositiveInfinity(ratio) || ratio >= 1f)
        {
            return 1f;
        }

        return ratio;
    }

    public void BindInitial(float normalizedHp)
    {
        BindInitial(normalizedHp, 0f);
    }

    public void BindInitial(float normalizedHp, float normalizedBonusHp)
    {
        float ratio = SanitizeRatio(normalizedHp);
        float bonus = SanitizeRatio(normalizedBonusHp);
        PrimaryRatio = ratio;
        ChipRatio = ratio;
        HealOriginRatio = ratio;
        BonusPrimaryRatio = bonus;
        BonusChipRatio = bonus;
        HoldTimer = 0f;
        _bonusHoldTimer = 0f;
        _flashTimer = 0f;
        _flashDuration = DefaultFlashDurationSeconds;
        _impactPopTimer = 0f;
        _impactPopDuration = DefaultImpactPopDurationSeconds;
        _deltaTimer = 0f;
        _deltaDuration = DefaultDeltaDisplaySeconds;
        _recentCombatTimer = 0f;
        DisplayedSignedDelta = 0;
        _isInitialized = true;
    }

    public void ObserveHealth(
        float normalizedHp,
        float holdSeconds = DefaultHoldSeconds,
        float flashSeconds = DefaultFlashDurationSeconds)
    {
        ObserveCompositeHealth(normalizedHp, BonusPrimaryRatio, holdSeconds, flashSeconds);
    }

    /// <summary>
    /// Taban can (<c>stat_health</c>) ve altın bonus kalkan (<c>stat_BonusHealth</c>) değişimlerini birlikte izler;
    /// bonus cana gelen darbelerde de kalkan izi, parlama, darbe popu, odak uyanması ve işaretli delta üretir.
    /// </summary>
    public void ObserveCompositeHealth(
        float baseHpRatio,
        float bonusHpRatio,
        float holdSeconds = DefaultHoldSeconds,
        float flashSeconds = DefaultFlashDurationSeconds,
        float deltaDisplaySeconds = DefaultDeltaDisplaySeconds)
    {
        if (!_isInitialized)
        {
            BindInitial(baseHpRatio, bonusHpRatio);
            return;
        }

        float newBase = SanitizeRatio(baseHpRatio);
        float newBonus = SanitizeRatio(bonusHpRatio);
        float oldBase = PrimaryRatio;
        float oldBonus = BonusPrimaryRatio;

        float safeHold = Math.Max(0f, SanitizePositive(holdSeconds, DefaultHoldSeconds));
        float safeFlash = Math.Max(0.02f, SanitizePositive(flashSeconds, DefaultFlashDurationSeconds));
        float safeDeltaDur = Math.Max(0.05f, SanitizePositive(deltaDisplaySeconds, DefaultDeltaDisplaySeconds));

        float totalDrop = 0f;
        float totalGain = 0f;

        if (newBase < oldBase - RatioEpsilon)
        {
            if (ChipRatio < oldBase)
            {
                ChipRatio = oldBase;
            }

            totalDrop += oldBase - newBase;
            PrimaryRatio = newBase;
            HealOriginRatio = Math.Min(HealOriginRatio, PrimaryRatio);
            HoldTimer = safeHold;
        }
        else if (newBase > oldBase + RatioEpsilon)
        {
            if (HealOriginRatio > oldBase || PrimaryRatio <= HealOriginRatio + RatioEpsilon)
            {
                HealOriginRatio = oldBase;
            }

            totalGain += newBase - oldBase;
            PrimaryRatio = newBase;
            if (ChipRatio < PrimaryRatio)
            {
                ChipRatio = PrimaryRatio;
                HoldTimer = 0f;
            }
        }
        else
        {
            PrimaryRatio = newBase;
            if (ChipRatio < PrimaryRatio)
            {
                ChipRatio = PrimaryRatio;
            }

            if (HealOriginRatio > PrimaryRatio)
            {
                HealOriginRatio = PrimaryRatio;
            }
        }

        if (newBonus < oldBonus - RatioEpsilon)
        {
            if (BonusChipRatio < oldBonus)
            {
                BonusChipRatio = oldBonus;
            }

            totalDrop += oldBonus - newBonus;
            BonusPrimaryRatio = newBonus;
            _bonusHoldTimer = safeHold;
        }
        else
        {
            if (newBonus > oldBonus + RatioEpsilon)
            {
                totalGain += newBonus - oldBonus;
            }

            BonusPrimaryRatio = newBonus;
            if (BonusChipRatio < BonusPrimaryRatio)
            {
                BonusChipRatio = BonusPrimaryRatio;
                _bonusHoldTimer = 0f;
            }
        }

        if (totalDrop > RatioEpsilon)
        {
            _flashDuration = safeFlash;
            _flashTimer = safeFlash;
            _impactPopDuration = DefaultImpactPopDurationSeconds;
            _impactPopTimer = DefaultImpactPopDurationSeconds;
            _recentCombatTimer = DefaultRecentCombatHoldSeconds;

            int dmgPts = (int)MathF.Round(totalDrop * 100f);
            if (dmgPts <= 0 && totalDrop >= 0.008f)
            {
                dmgPts = 1;
            }

            if (dmgPts > 0)
            {
                if (_deltaTimer > 0f && DisplayedSignedDelta < 0)
                {
                    DisplayedSignedDelta = Math.Max(-100, DisplayedSignedDelta - dmgPts);
                }
                else
                {
                    DisplayedSignedDelta = -Math.Min(100, dmgPts);
                }

                _deltaDuration = safeDeltaDur;
                _deltaTimer = safeDeltaDur;
            }
        }
        else if (totalGain >= 0.015f)
        {
            int healPts = (int)MathF.Round(totalGain * 100f);
            if (healPts > 0)
            {
                if (_deltaTimer > 0f && DisplayedSignedDelta > 0)
                {
                    DisplayedSignedDelta = Math.Min(100, DisplayedSignedDelta + healPts);
                }
                else
                {
                    DisplayedSignedDelta = Math.Min(100, healPts);
                }

                _deltaDuration = safeDeltaDur;
                _deltaTimer = safeDeltaDur;
            }
        }
    }

    public void Step(float deltaTime, float glideSpeedPerSecond = DefaultGlideSpeedPerSecond)
    {
        if (!_isInitialized || float.IsNaN(deltaTime) || deltaTime <= 0f)
        {
            return;
        }

        float dt = float.IsPositiveInfinity(deltaTime)
            ? MaxSafeDeltaTime
            : Math.Min(deltaTime, MaxSafeDeltaTime);

        if (_flashTimer > 0f)
        {
            _flashTimer = Math.Max(0f, _flashTimer - dt);
        }

        if (_impactPopTimer > 0f)
        {
            _impactPopTimer = Math.Max(0f, _impactPopTimer - dt);
        }

        if (_recentCombatTimer > 0f)
        {
            _recentCombatTimer = Math.Max(0f, _recentCombatTimer - dt);
        }

        if (_deltaTimer > 0f)
        {
            _deltaTimer = Math.Max(0f, _deltaTimer - dt);
            if (_deltaTimer <= 0f)
            {
                DisplayedSignedDelta = 0;
            }
        }

        float safeSpeed = SanitizePositive(glideSpeedPerSecond, DefaultGlideSpeedPerSecond);

        // Ana can hasar izi
        if (ChipRatio <= PrimaryRatio + RatioEpsilon)
        {
            ChipRatio = PrimaryRatio;
            HoldTimer = 0f;
        }
        else
        {
            float glideDt = dt;
            if (HoldTimer > 0f)
            {
                if (dt <= HoldTimer)
                {
                    HoldTimer -= dt;
                    glideDt = 0f;
                }
                else
                {
                    glideDt = dt - HoldTimer;
                    HoldTimer = 0f;
                }
            }

            if (glideDt > 0f)
            {
                float gap = ChipRatio - PrimaryRatio;
                float stepAmount = (safeSpeed + gap * 2.2f) * glideDt;
                ChipRatio = Math.Max(PrimaryRatio, ChipRatio - stepAmount);
                if (ChipRatio <= PrimaryRatio + RatioEpsilon)
                {
                    ChipRatio = PrimaryRatio;
                }
            }
        }

        // Bonus kalkan hasar izi
        if (BonusChipRatio <= BonusPrimaryRatio + RatioEpsilon)
        {
            BonusChipRatio = BonusPrimaryRatio;
            _bonusHoldTimer = 0f;
        }
        else
        {
            float bonusGlideDt = dt;
            if (_bonusHoldTimer > 0f)
            {
                if (dt <= _bonusHoldTimer)
                {
                    _bonusHoldTimer -= dt;
                    bonusGlideDt = 0f;
                }
                else
                {
                    bonusGlideDt = dt - _bonusHoldTimer;
                    _bonusHoldTimer = 0f;
                }
            }

            if (bonusGlideDt > 0f)
            {
                float gap = BonusChipRatio - BonusPrimaryRatio;
                float stepAmount = (safeSpeed + gap * 2.2f) * bonusGlideDt;
                BonusChipRatio = Math.Max(BonusPrimaryRatio, BonusChipRatio - stepAmount);
                if (BonusChipRatio <= BonusPrimaryRatio + RatioEpsilon)
                {
                    BonusChipRatio = BonusPrimaryRatio;
                }
            }
        }

        // İyileşme izi (HealOriginRatio -> PrimaryRatio)
        if (HealOriginRatio < PrimaryRatio - RatioEpsilon)
        {
            float healGap = PrimaryRatio - HealOriginRatio;
            float healStep = (DefaultHealGlideSpeedPerSecond + healGap * 1.8f) * dt;
            HealOriginRatio = Math.Min(PrimaryRatio, HealOriginRatio + healStep);
            if (PrimaryRatio - HealOriginRatio <= RatioEpsilon)
            {
                HealOriginRatio = PrimaryRatio;
            }
        }
        else
        {
            HealOriginRatio = PrimaryRatio;
        }
    }

    private static float SanitizePositive(float value, float fallback)
    {
        if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
        {
            return fallback;
        }

        return value;
    }
}
