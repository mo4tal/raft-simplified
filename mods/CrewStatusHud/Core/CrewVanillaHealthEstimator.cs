using System;

namespace RaftSimplified.CrewStatusHud.Core;

/// <summary>
/// Modsuz (<see cref="CrewTelemetrySource.VanillaFallback"/>) co-op ekip arkadaşları için
/// pasif can yenilenmesi tahmincisi. Raft, uzak oyuncuların aldığı <c>Network_Entity.Damage</c>
/// darbelerini senkronlarken pasif <c>Stat_Health.Regenerate()</c> artışını senkronlamadığı için
/// ham uzak HP zamanla kalıcı olarak kritik düşük değerlerde takılı kalır. Bu saf değer tipi,
/// gerçek hasar düşüşlerini koruyup çatışma dışı pasif iyileşmeyi ve yatakta dirilmeyi yumuşakça modelleyerek
/// sahte kritik takılmayı ve <c>0 -> 100</c> sıçramasını ortadan kaldırır (<c>0 B</c>).
/// </summary>
public struct CrewVanillaHealthEstimator
{
    public const float OutOfCombatRegenDelaySeconds = 10.0f;
    public const float SleepingRegenDelaySeconds = 2.0f;
    public const float PassiveRegenPerSecond = 0.028f;
    public const float SleepingRegenPerSecond = 0.080f;
    public const float DefaultReviveHpFloor = 0.50f;

    private const float DamageDropEpsilon = 0.004f;
    private const float MaxSafeDeltaTime = 0.5f;

    private bool _initialized;
    private float _lastRawHp;
    private bool _lastIsDead;
    private float _lastDamageTimeSeconds;

    public float EstimatedHp { get; private set; }

    public bool IsInitialized => _initialized;

    public void Reset()
    {
        _initialized = false;
        _lastRawHp = 1f;
        _lastIsDead = false;
        _lastDamageTimeSeconds = -9999f;
        EstimatedHp = 1f;
    }

    public void NotifyExplicitDamage(float normalizedDamage, float nowSeconds)
    {
        if (float.IsNaN(normalizedDamage) || float.IsInfinity(normalizedDamage) || normalizedDamage <= 0f)
        {
            return;
        }

        if (!_initialized)
        {
            _initialized = true;
            EstimatedHp = 1f;
            _lastRawHp = 1f;
            _lastIsDead = false;
        }

        float clampedDmg = Math.Clamp(normalizedDamage, 0f, 1f);
        EstimatedHp = Math.Max(0.02f, EstimatedHp - clampedDmg);
        // Network_Entity.Damage sonrası ham uzak stat_health de aynı miktar düşmüş olacağından
        // hemen sonraki ObserveRawVanillaSample çağrısında aynı darbenin çift sayılmasını önle.
        _lastRawHp = Math.Max(0f, _lastRawHp - clampedDmg);
        _lastDamageTimeSeconds = SanitizeTime(nowSeconds);
    }

    public float ObserveRawVanillaSample(
        float rawNormalizedHp,
        bool isDead,
        bool isSleeping,
        float nowSeconds,
        float deltaTime)
    {
        float safeRaw = CrewDamageChipState.SanitizeRatio(rawNormalizedHp);
        float safeNow = SanitizeTime(nowSeconds);
        float safeDt = (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime <= 0f)
            ? 0f
            : Math.Min(deltaTime, MaxSafeDeltaTime);

        if (!_initialized)
        {
            _initialized = true;
            _lastRawHp = safeRaw;
            _lastIsDead = isDead;
            _lastDamageTimeSeconds = -9999f;
            EstimatedHp = isDead ? 0f : (safeRaw <= 0.001f ? 1.0f : safeRaw);
            return EstimatedHp;
        }

        if (isDead)
        {
            EstimatedHp = 0f;
            _lastRawHp = safeRaw;
            _lastIsDead = true;
            return 0f;
        }

        // Baygınlıktan dirilme geçişi (true -> false)
        if (_lastIsDead)
        {
            _lastIsDead = false;
            float revivedBase = safeRaw > 0.05f ? safeRaw : DefaultReviveHpFloor;
            EstimatedHp = Math.Clamp(MathF.Max(EstimatedHp, revivedBase), DefaultReviveHpFloor, 1.0f);
            _lastRawHp = safeRaw;
            return EstimatedHp;
        }

        // Gerçek ağ hasarı tespiti: ham uzak can bir önceki örneğe göre düştüyse aynı farkı uygula
        if (safeRaw < _lastRawHp - DamageDropEpsilon)
        {
            float drop = _lastRawHp - safeRaw;
            EstimatedHp = Math.Max(0.02f, EstimatedHp - drop);
            _lastDamageTimeSeconds = safeNow;
        }
        else if (safeRaw > _lastRawHp + DamageDropEpsilon)
        {
            // Oyun içi iyileşme / yeniden doğma senkronu ham canı yükselttiyse takip et
            EstimatedHp = Math.Max(EstimatedHp, safeRaw);
        }

        _lastRawHp = safeRaw;

        // Çatışma dışında veya uyurken pasif yenilenmeyi yumuşakça modelle
        if (safeDt > 0f && EstimatedHp < 1f)
        {
            float elapsedSinceDamage = safeNow - _lastDamageTimeSeconds;
            if (elapsedSinceDamage < 0f)
            {
                elapsedSinceDamage = OutOfCombatRegenDelaySeconds;
            }

            float requiredDelay = isSleeping ? SleepingRegenDelaySeconds : OutOfCombatRegenDelaySeconds;
            if (elapsedSinceDamage >= requiredDelay)
            {
                float rate = isSleeping ? SleepingRegenPerSecond : PassiveRegenPerSecond;
                EstimatedHp = Math.Min(1f, EstimatedHp + rate * safeDt);
            }
        }

        return EstimatedHp;
    }

    private static float SanitizeTime(float t)
    {
        return (float.IsNaN(t) || float.IsInfinity(t)) ? 0f : t;
    }
}
