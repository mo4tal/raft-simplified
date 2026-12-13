using System;

namespace RaftSimplified.MobHealthBar.Core;

/// <summary>
/// RPG tarzı gecikmeli hasar izi (damage-chip), zümrüt-adaçayı iyileşme vurgusu,
/// kombo vuruş sayacı, darbe ölçek tepkisi ve birleşik darbe/iyileşme farkı (-45 ×3 / +15)
/// durum makinesi. Saf değer tipidir (heap tahsisatı yapmaz).
/// </summary>
public struct DamageChipState
{
    public const float DefaultHoldSeconds = 0.22f;
    public const float DefaultGlideSpeedPerSecond = 1.65f;
    public const float DefaultFlashDurationSeconds = 0.15f;
    public const float DefaultDeltaDisplaySeconds = 0.85f;
    public const float DefaultComboWindowSeconds = 1.85f;
    public const float DefaultImpactPopDurationSeconds = 0.14f;
    public const float DefaultHealGlideSpeedPerSecond = 1.55f;

    private const float RatioEpsilon = 0.0005f;
    private const float MaxSafeDeltaTime = 2.5f;

    private float _flashTimer;
    private float _flashDuration;
    private float _impactPopTimer;
    private float _impactPopDuration;
    private float _deltaTimer;
    private float _deltaDuration;
    private float _healDeltaTimer;
    private float _healDeltaDuration;
    private float _comboTimer;
    private float _lastRawHp;
    private bool _isInitialized;

    public float PrimaryRatio { get; private set; }

    public float ChipRatio { get; private set; }

    public float HealOriginRatio { get; private set; }

    public float HoldTimer { get; private set; }

    public int DisplayedDamageDelta { get; private set; }

    public int DisplayedHealDelta { get; private set; }

    public int DisplayedDamageTenths { get; private set; }

    public int DisplayedHealTenths { get; private set; }

    public int LastHitDamageTenths { get; private set; }

    public int ComboHitCount { get; private set; }

    public bool IsInitialized => _isInitialized;

    public bool IsCriticalLowHp => _isInitialized && PrimaryRatio > 0f && PrimaryRatio < 0.20f;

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
            if (_deltaDuration <= 0.0001f || _deltaTimer <= 0f || (DisplayedDamageTenths <= 0 && DisplayedDamageDelta <= 0))
            {
                return 0f;
            }

            float t = Math.Clamp(_deltaTimer / _deltaDuration, 0f, 1f);
            // Son %40 sürede yumuşak sönümleme
            return t >= 0.4f ? 1f : (t / 0.4f);
        }
    }

    public float HealAlpha
    {
        get
        {
            if (_healDeltaDuration <= 0.0001f || _healDeltaTimer <= 0f || (DisplayedHealTenths <= 0 && DisplayedHealDelta <= 0))
            {
                return 0f;
            }

            float t = Math.Clamp(_healDeltaTimer / _healDeltaDuration, 0f, 1f);
            return t >= 0.4f ? 1f : (t / 0.4f);
        }
    }

    public static float ComputeSafeRatio(float currentHp, float maxHp)
    {
        if (float.IsNaN(currentHp) || float.IsNaN(maxHp) || float.IsInfinity(maxHp) || maxHp <= 0f)
        {
            return 0f;
        }

        if (float.IsPositiveInfinity(currentHp))
        {
            return 1f;
        }

        if (currentHp <= 0f)
        {
            return 0f;
        }

        if (currentHp >= maxHp)
        {
            return 1f;
        }

        return currentHp / maxHp;
    }

    /// <summary>
    /// Yeni bir yaratık bağlandığında tüm iz durumunu anlık cana sıfırlar (hayalet iz kalmasını önler).
    /// </summary>
    public void BindInitial(float currentHp, float maxHp)
    {
        float ratio = ComputeSafeRatio(currentHp, maxHp);
        PrimaryRatio = ratio;
        ChipRatio = ratio;
        HealOriginRatio = ratio;
        HoldTimer = 0f;
        DisplayedDamageDelta = 0;
        DisplayedHealDelta = 0;
        DisplayedDamageTenths = 0;
        DisplayedHealTenths = 0;
        LastHitDamageTenths = 0;
        ComboHitCount = 0;
        _flashTimer = 0f;
        _flashDuration = DefaultFlashDurationSeconds;
        _impactPopTimer = 0f;
        _impactPopDuration = DefaultImpactPopDurationSeconds;
        _deltaTimer = 0f;
        _deltaDuration = DefaultDeltaDisplaySeconds;
        _healDeltaTimer = 0f;
        _healDeltaDuration = DefaultDeltaDisplaySeconds;
        _comboTimer = 0f;
        _lastRawHp = SanitizeHp(currentHp);
        _isInitialized = true;
    }

    /// <summary>
    /// Daha önce ekranda görünmeyen bir yaratığa vurulan ilk darbede (<c>Network_Entity.Damage</c> anında)
    /// vuruş öncesi candan başlatarak ilk vuruşun chip izini, parlamasını ve <c>-hasar</c> farkını eksiksiz üretir.
    /// </summary>
    public void PreSeedAndObserveDamage(
        float preHitHp,
        float postHitHp,
        float maxHp,
        float holdSeconds = DefaultHoldSeconds,
        float flashSeconds = DefaultFlashDurationSeconds,
        float deltaDisplaySeconds = DefaultDeltaDisplaySeconds)
    {
        float safePre = SanitizeHp(preHitHp);
        float safePost = SanitizeHp(postHitHp);
        if (!_isInitialized)
        {
            BindInitial(MathF.Max(safePre, safePost), maxHp);
        }

        ObserveHealth(safePost, maxHp, holdSeconds, flashSeconds, deltaDisplaySeconds);
    }

    /// <summary>
    /// Can değerindeki değişimi işler: hasarda ana bar anında düşer, altın/fildişi iz barı bekleyip kayar;
    /// iyileşmede ana bar yükselir, iz barı asla ana barın altında kalmaz ve iyileşme vurgusu + <c>+HP</c> üretilir.
    /// </summary>
    public void ObserveHealth(
        float currentHp,
        float maxHp,
        float holdSeconds = DefaultHoldSeconds,
        float flashSeconds = DefaultFlashDurationSeconds,
        float deltaDisplaySeconds = DefaultDeltaDisplaySeconds)
    {
        if (!_isInitialized)
        {
            BindInitial(currentHp, maxHp);
            return;
        }

        float safeCur = SanitizeHp(currentHp);
        float newRatio = ComputeSafeRatio(safeCur, maxHp);
        float oldRatio = PrimaryRatio;

        if (newRatio < oldRatio - RatioEpsilon)
        {
            // Hasar alındı: mevcut iz daha yüksekse (kombo darbesi) üst sınırı koru, değilse eski ana bar noktasından başlat
            if (ChipRatio < oldRatio)
            {
                ChipRatio = oldRatio;
            }

            PrimaryRatio = newRatio;
            HealOriginRatio = Math.Min(HealOriginRatio, PrimaryRatio);
            HoldTimer = Math.Max(0f, SanitizePositive(holdSeconds, DefaultHoldSeconds));

            float rawDrop = Math.Max(0f, _lastRawHp - Math.Max(0f, safeCur));
            int dropTenths = (int)MathF.Round(rawDrop * 10f);
            if (dropTenths <= 0 && rawDrop > 0.01f)
            {
                dropTenths = 1;
            }

            int dropInt = (int)MathF.Round(rawDrop);
            if (dropInt <= 0 && rawDrop > 0.05f)
            {
                dropInt = 1;
            }

            if (dropTenths > 0)
            {
                LastHitDamageTenths = dropTenths;
                if (_deltaTimer > 0f)
                {
                    DisplayedDamageTenths += dropTenths;
                    DisplayedDamageDelta += dropInt;
                }
                else
                {
                    DisplayedDamageTenths = dropTenths;
                    DisplayedDamageDelta = dropInt;
                }

                if (_comboTimer > 0f)
                {
                    ComboHitCount = Math.Min(16, ComboHitCount + 1);
                }
                else
                {
                    ComboHitCount = 1;
                }

                _comboTimer = DefaultComboWindowSeconds;
                _deltaDuration = Math.Max(0.05f, SanitizePositive(deltaDisplaySeconds, DefaultDeltaDisplaySeconds));
                _deltaTimer = _deltaDuration;
                _healDeltaTimer = 0f;
                DisplayedHealDelta = 0;
                DisplayedHealTenths = 0;
            }

            _flashDuration = Math.Max(0.02f, SanitizePositive(flashSeconds, DefaultFlashDurationSeconds));
            _flashTimer = _flashDuration;
            _impactPopDuration = DefaultImpactPopDurationSeconds;
            _impactPopTimer = DefaultImpactPopDurationSeconds;
        }
        else if (newRatio > oldRatio + RatioEpsilon)
        {
            // İyileşme / rejenerasyon
            if (HealOriginRatio > oldRatio || PrimaryRatio <= HealOriginRatio + RatioEpsilon)
            {
                HealOriginRatio = oldRatio;
            }

            PrimaryRatio = newRatio;
            if (ChipRatio < PrimaryRatio)
            {
                ChipRatio = PrimaryRatio;
                HoldTimer = 0f;
            }

            float rawGain = Math.Max(0f, Math.Max(0f, safeCur) - _lastRawHp);
            int gainTenths = (int)MathF.Round(rawGain * 10f);
            if (gainTenths <= 0 && rawGain > 0.01f)
            {
                gainTenths = 1;
            }

            int gainInt = (int)MathF.Round(rawGain);
            if (gainInt <= 0 && rawGain > 0.05f)
            {
                gainInt = 1;
            }

            if (gainTenths > 0)
            {
                if (_healDeltaTimer > 0f)
                {
                    DisplayedHealTenths += gainTenths;
                    DisplayedHealDelta += gainInt;
                }
                else
                {
                    DisplayedHealTenths = gainTenths;
                    DisplayedHealDelta = gainInt;
                }

                _healDeltaDuration = Math.Max(0.05f, SanitizePositive(deltaDisplaySeconds, DefaultDeltaDisplaySeconds));
                _healDeltaTimer = _healDeltaDuration;
            }
        }
        else
        {
            PrimaryRatio = newRatio;
            if (ChipRatio < PrimaryRatio)
            {
                ChipRatio = PrimaryRatio;
            }

            if (HealOriginRatio > PrimaryRatio)
            {
                HealOriginRatio = PrimaryRatio;
            }
        }

        _lastRawHp = Math.Max(0f, safeCur);
    }

    /// <summary>
    /// Kare süresine göre bekleme sayacını, gecikmeli iz kaymasını, iyileşme vurgusunu ve parlama sönümünü ilerletir.
    /// </summary>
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

        if (_comboTimer > 0f)
        {
            _comboTimer = Math.Max(0f, _comboTimer - dt);
            if (_comboTimer <= 0f)
            {
                ComboHitCount = 0;
            }
        }

        if (_deltaTimer > 0f)
        {
            _deltaTimer = Math.Max(0f, _deltaTimer - dt);
            if (_deltaTimer <= 0f)
            {
                DisplayedDamageDelta = 0;
                DisplayedDamageTenths = 0;
            }
        }

        if (_healDeltaTimer > 0f)
        {
            _healDeltaTimer = Math.Max(0f, _healDeltaTimer - dt);
            if (_healDeltaTimer <= 0f)
            {
                DisplayedHealDelta = 0;
                DisplayedHealTenths = 0;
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

        if (ChipRatio <= PrimaryRatio + RatioEpsilon)
        {
            ChipRatio = PrimaryRatio;
            HoldTimer = 0f;
            return;
        }

        float glideDt = dt;
        if (HoldTimer > 0f)
        {
            if (dt <= HoldTimer)
            {
                HoldTimer -= dt;
                return;
            }

            glideDt = dt - HoldTimer;
            HoldTimer = 0f;
        }

        float safeSpeed = SanitizePositive(glideSpeedPerSecond, DefaultGlideSpeedPerSecond);
        float gap = ChipRatio - PrimaryRatio;
        // Büyük hasar farklarında iz biraz daha akıcı yetişir, küçük farklarda sabit taban hızla takılmadan kapanır
        float stepAmount = (safeSpeed + gap * 2.2f) * glideDt;
        ChipRatio = Math.Max(PrimaryRatio, ChipRatio - stepAmount);
        if (ChipRatio <= PrimaryRatio + RatioEpsilon)
        {
            ChipRatio = PrimaryRatio;
        }
    }

    private static float SanitizeHp(float hp)
    {
        if (float.IsNaN(hp) || float.IsNegativeInfinity(hp))
        {
            return 0f;
        }

        if (float.IsPositiveInfinity(hp))
        {
            return float.MaxValue * 0.5f;
        }

        return hp;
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
