using System;

namespace RaftSimplified.MobHealthBar.Core;

/// <summary>
/// RPG tarzı gecikmeli hasar izi (damage-chip), vuruş parlaması (flash) ve birleşik darbe farkı (-15)
/// durum makinesi. Saf değer tipidir (heap tahsisatı yapmaz).
/// </summary>
public struct DamageChipState
{
    public const float DefaultHoldSeconds = 0.22f;
    public const float DefaultGlideSpeedPerSecond = 1.65f;
    public const float DefaultFlashDurationSeconds = 0.15f;
    public const float DefaultDeltaDisplaySeconds = 0.75f;

    private const float RatioEpsilon = 0.0005f;
    private const float MaxSafeDeltaTime = 2.5f;

    private float _flashTimer;
    private float _flashDuration;
    private float _deltaTimer;
    private float _deltaDuration;
    private float _lastRawHp;
    private bool _isInitialized;

    public float PrimaryRatio { get; private set; }

    public float ChipRatio { get; private set; }

    public float HoldTimer { get; private set; }

    public int DisplayedDamageDelta { get; private set; }

    public bool IsInitialized => _isInitialized;

    public float FlashNormalized =>
        (_flashDuration > 0.0001f && _flashTimer > 0f)
            ? Math.Clamp(_flashTimer / _flashDuration, 0f, 1f)
            : 0f;

    public float DeltaAlpha
    {
        get
        {
            if (_deltaDuration <= 0.0001f || _deltaTimer <= 0f || DisplayedDamageDelta <= 0)
            {
                return 0f;
            }

            float t = Math.Clamp(_deltaTimer / _deltaDuration, 0f, 1f);
            // Son %40 sürede yumuşak sönümleme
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
        HoldTimer = 0f;
        DisplayedDamageDelta = 0;
        _flashTimer = 0f;
        _flashDuration = DefaultFlashDurationSeconds;
        _deltaTimer = 0f;
        _deltaDuration = DefaultDeltaDisplaySeconds;
        _lastRawHp = SanitizeHp(currentHp);
        _isInitialized = true;
    }

    /// <summary>
    /// Can değerindeki değişimi işler: hasarda ana bar anında düşer, altın/fildişi iz barı bekleyip kayar;
    /// iyileşmede ana bar yükselir ve iz barı asla ana barın altında kalmaz.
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
            HoldTimer = Math.Max(0f, SanitizePositive(holdSeconds, DefaultHoldSeconds));

            float rawDrop = Math.Max(0f, _lastRawHp - Math.Max(0f, safeCur));
            int dropInt = (int)MathF.Round(rawDrop);
            if (dropInt <= 0 && rawDrop > 0.05f)
            {
                dropInt = 1;
            }

            if (dropInt > 0)
            {
                if (_deltaTimer > 0f)
                {
                    DisplayedDamageDelta += dropInt;
                }
                else
                {
                    DisplayedDamageDelta = dropInt;
                }

                _deltaDuration = Math.Max(0.05f, SanitizePositive(deltaDisplaySeconds, DefaultDeltaDisplaySeconds));
                _deltaTimer = _deltaDuration;
            }

            _flashDuration = Math.Max(0.02f, SanitizePositive(flashSeconds, DefaultFlashDurationSeconds));
            _flashTimer = _flashDuration;
        }
        else if (newRatio > oldRatio + RatioEpsilon)
        {
            // İyileşme / rejenerasyon
            PrimaryRatio = newRatio;
            if (ChipRatio < PrimaryRatio)
            {
                ChipRatio = PrimaryRatio;
                HoldTimer = 0f;
            }
        }
        else
        {
            PrimaryRatio = newRatio;
            if (ChipRatio < PrimaryRatio)
            {
                ChipRatio = PrimaryRatio;
            }
        }

        _lastRawHp = Math.Max(0f, safeCur);
    }

    /// <summary>
    /// Kare süresine göre bekleme sayacını, gecikmeli iz kaymasını ve parlama sönümünü ilerletir.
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

        if (_deltaTimer > 0f)
        {
            _deltaTimer = Math.Max(0f, _deltaTimer - dt);
            if (_deltaTimer <= 0f)
            {
                DisplayedDamageDelta = 0;
            }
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
