using System;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// RPG tarzı gecikmeli fildişi hasar izi (<c>0.22s</c> bekleme + akıcı kayma) ve vuruş parlaması
/// durum makinesi. Saf değer tipidir (kare içi <c>0 B</c> tahsisat).
/// </summary>
public struct CrewDamageChipState
{
    public const float DefaultHoldSeconds = 0.22f;
    public const float DefaultGlideSpeedPerSecond = 1.65f;
    public const float DefaultFlashDurationSeconds = 0.15f;

    private const float RatioEpsilon = 0.0005f;
    private const float MaxSafeDeltaTime = 2.5f;

    private float _flashTimer;
    private float _flashDuration;
    private bool _isInitialized;

    public float PrimaryRatio { get; private set; }
    public float ChipRatio { get; private set; }
    public float HoldTimer { get; private set; }
    public bool IsInitialized => _isInitialized;

    public float FlashNormalized =>
        (_flashDuration > 0.0001f && _flashTimer > 0f)
            ? Math.Clamp(_flashTimer / _flashDuration, 0f, 1f)
            : 0f;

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
        float ratio = SanitizeRatio(normalizedHp);
        PrimaryRatio = ratio;
        ChipRatio = ratio;
        HoldTimer = 0f;
        _flashTimer = 0f;
        _flashDuration = DefaultFlashDurationSeconds;
        _isInitialized = true;
    }

    public void ObserveHealth(
        float normalizedHp,
        float holdSeconds = DefaultHoldSeconds,
        float flashSeconds = DefaultFlashDurationSeconds)
    {
        if (!_isInitialized)
        {
            BindInitial(normalizedHp);
            return;
        }

        float newRatio = SanitizeRatio(normalizedHp);
        float oldRatio = PrimaryRatio;

        if (newRatio < oldRatio - RatioEpsilon)
        {
            if (ChipRatio < oldRatio)
            {
                ChipRatio = oldRatio;
            }

            PrimaryRatio = newRatio;
            HoldTimer = Math.Max(0f, SanitizePositive(holdSeconds, DefaultHoldSeconds));
            _flashDuration = Math.Max(0.02f, SanitizePositive(flashSeconds, DefaultFlashDurationSeconds));
            _flashTimer = _flashDuration;
        }
        else
        {
            PrimaryRatio = newRatio;
            if (ChipRatio < PrimaryRatio)
            {
                ChipRatio = PrimaryRatio;
                HoldTimer = 0f;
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
        float stepAmount = (safeSpeed + gap * 2.2f) * glideDt;
        ChipRatio = Math.Max(PrimaryRatio, ChipRatio - stepAmount);
        if (ChipRatio <= PrimaryRatio + RatioEpsilon)
        {
            ChipRatio = PrimaryRatio;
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
