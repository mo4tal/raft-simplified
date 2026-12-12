using System;

namespace RaftSimplified.SeaChart.Core;

/// <summary>
/// Minimap telemetri hapı, sürüklenme oku ve tam ekran istatistik paneli için tek kaynaklı
/// (Host yetkili + Client senkronize) anlık deniz telemetri özeti.
/// </summary>
public readonly struct SeaChartTelemetrySnapshot
{
    public SeaChartTelemetrySnapshot(
        bool isAnchored,
        float speedMetersPerSec,
        int speedTenths,
        bool hasDriftHeading,
        float driftHeadingDegrees,
        bool hasClockTime,
        int clockHour,
        int clockMinute,
        bool isFromAuthoritativeHost)
    {
        IsAnchored = isAnchored;
        SpeedMetersPerSec = speedMetersPerSec;
        SpeedTenths = speedTenths;
        HasDriftHeading = hasDriftHeading;
        DriftHeadingDegrees = driftHeadingDegrees;
        HasClockTime = hasClockTime;
        ClockHour = clockHour;
        ClockMinute = clockMinute;
        IsFromAuthoritativeHost = isFromAuthoritativeHost;
    }

    public bool IsAnchored { get; }
    public float SpeedMetersPerSec { get; }
    public int SpeedTenths { get; }
    public bool HasDriftHeading { get; }
    public float DriftHeadingDegrees { get; }
    public bool HasClockTime { get; }
    public int ClockHour { get; }
    public int ClockMinute { get; }
    public bool IsFromAuthoritativeHost { get; }

    public int ClockTotalMinutes => HasClockTime
        ? ((((ClockHour % 24) + 24) % 24) * 60) + Math.Clamp(ClockMinute, 0, 59)
        : -1;
}

/// <summary>
/// WorldShift'e duyarsız gerçek yer değiştirme hızı (<c>dAbsX/dt, dAbsZ/dt</c>),
/// hayalet ada çarpışma itmesi bastırma, Host fiziği füzyonu, Client <c>TELEM</c> paket
/// çözümlemesi ve akıllı yayın kısıtlama (0 B/frame) kinematik motoru.
/// </summary>
public sealed class SeaChartTelemetryKinematics
{
    public const float MinDisplacementWindowSeconds = 0.12f;
    public const float MaxDisplacementWindowSeconds = 0.60f;
    public const float EmaTauSeconds = 0.28f;
    public const float SpeedDeadzoneMetersPerSec = 0.08f;
    public const float DriftMinSpeedMetersPerSec = 0.14f;
    public const float PhantomCollisionSuppressSeconds = 0.35f;
    public const float RemoteTelemetryMaxAgeSeconds = 4.0f;
    public const float TelemetryBroadcastThrottleSeconds = 0.50f;
    public const float TelemetryHeartbeatSeconds = 2.50f;
    public const float BroadcastHeadingDeltaThresholdDeg = 6.0f;

    private bool _hasPrevSample;
    private double _prevAbsX;
    private double _prevAbsZ;
    private float _prevSampleTime;

    private bool _hasDispEstimate;
    private float _emaDispVx;
    private float _emaDispVz;
    private float _emaDispSpeed;
    private float _lowDispDurationSeconds;

    private bool _hasRemoteTelemetry;
    private float _remoteReceivedTime;
    private bool _remoteIsAnchored;
    private int _remoteSpeedTenths;
    private float _remoteDriftHeadingDeg;
    private int _remoteClockTotalMinutes = -1;

    private bool _hasBroadcastOnce;
    private float _lastBroadcastTime;
    private bool _lastBroadcastAnchored;
    private int _lastBroadcastSpeedTenths = int.MinValue;
    private float _lastBroadcastDriftDeg;

    public bool HasFreshRemoteTelemetry(float unscaledTime)
    {
        if (!_hasRemoteTelemetry || float.IsNaN(unscaledTime) || float.IsInfinity(unscaledTime))
        {
            return false;
        }

        float age = unscaledTime - _remoteReceivedTime;
        return age >= -0.5f && age <= RemoteTelemetryMaxAgeSeconds;
    }

    public void Reset()
    {
        _hasPrevSample = false;
        _prevAbsX = 0.0;
        _prevAbsZ = 0.0;
        _prevSampleTime = 0f;

        _hasDispEstimate = false;
        _emaDispVx = 0f;
        _emaDispVz = 0f;
        _emaDispSpeed = 0f;
        _lowDispDurationSeconds = 0f;

        _hasRemoteTelemetry = false;
        _remoteReceivedTime = 0f;
        _remoteIsAnchored = false;
        _remoteSpeedTenths = -1;
        _remoteDriftHeadingDeg = 0f;
        _remoteClockTotalMinutes = -1;

        _hasBroadcastOnce = false;
        _lastBroadcastTime = 0f;
        _lastBroadcastAnchored = false;
        _lastBroadcastSpeedTenths = int.MinValue;
        _lastBroadcastDriftDeg = 0f;
    }

    /// <summary>
    /// Host'tan gelen yetkili <c>[RSM|1|TELEM|...]</c> paketini önbelleğe alır.
    /// </summary>
    public void ApplyHostTelemetryPacket(
        int speedTenths,
        float driftHeadingDeg,
        int clockTotalMinutes,
        float unscaledTime)
    {
        if (float.IsNaN(unscaledTime) || float.IsInfinity(unscaledTime))
        {
            return;
        }

        _hasRemoteTelemetry = true;
        _remoteReceivedTime = unscaledTime;
        _remoteIsAnchored = speedTenths < 0;
        _remoteSpeedTenths = _remoteIsAnchored ? -1 : Math.Clamp(speedTenths, 0, 999);
        _remoteDriftHeadingDeg = IsometricProjectionMath.NormalizeAngle360(driftHeadingDeg);
        _remoteClockTotalMinutes = (clockTotalMinutes >= 0 && clockTotalMinutes <= 1439)
            ? clockTotalMinutes
            : -1;
    }

    /// <summary>
    /// Host veya tek oyunculu oturumda fizik hızı ile gerçek mutlak yer değiştirmeyi kaynaştırır;
    /// çapa inikken kesin <c>0.0 m/s</c>, adaya takılıp ilerleyememe durumunda hayalet itmeyi bastırır.
    /// </summary>
    public SeaChartTelemetrySnapshot UpdateHost(
        double raftAbsX,
        double raftAbsZ,
        float physVx,
        float physVz,
        bool isAnchored,
        float unscaledTime,
        bool hasClock,
        int clockHour,
        int clockMinute)
    {
        UpdateDisplacementSample(raftAbsX, raftAbsZ, unscaledTime);

        if (isAnchored)
        {
            _emaDispVx = 0f;
            _emaDispVz = 0f;
            _emaDispSpeed = 0f;
            return new SeaChartTelemetrySnapshot(
                isAnchored: true,
                speedMetersPerSec: 0f,
                speedTenths: -1,
                hasDriftHeading: false,
                driftHeadingDegrees: 0f,
                hasClockTime: hasClock,
                clockHour: clockHour,
                clockMinute: clockMinute,
                isFromAuthoritativeHost: true);
        }

        float safePhysVx = IsFinite(physVx) ? physVx : 0f;
        float safePhysVz = IsFinite(physVz) ? physVz : 0f;
        float physSpeed = MathF.Sqrt((safePhysVx * safePhysVx) + (safePhysVz * safePhysVz));

        float fusedVx;
        float fusedVz;
        float fusedSpeed;

        if (_hasDispEstimate && _lowDispDurationSeconds > PhantomCollisionSuppressSeconds)
        {
            // Adaya takılıp fizik motorunun hayalet hız ürettiği senaryoyu bastır
            fusedVx = 0f;
            fusedVz = 0f;
            fusedSpeed = 0f;
        }
        else if (_hasDispEstimate)
        {
            // Fizik tepkiselliği ile gerçek yer değiştirme kararlılığını kaynaştır
            fusedVx = (safePhysVx * 0.60f) + (_emaDispVx * 0.40f);
            fusedVz = (safePhysVz * 0.60f) + (_emaDispVz * 0.40f);
            fusedSpeed = MathF.Sqrt((fusedVx * fusedVx) + (fusedVz * fusedVz));
        }
        else
        {
            fusedVx = safePhysVx;
            fusedVz = safePhysVz;
            fusedSpeed = physSpeed;
        }

        if (fusedSpeed < SpeedDeadzoneMetersPerSec)
        {
            fusedSpeed = 0f;
            fusedVx = 0f;
            fusedVz = 0f;
        }

        int speedTenths = Math.Clamp((int)MathF.Round(fusedSpeed * 10f), 0, 999);
        bool hasDrift = SeaChartAtmosphereMath.TryComputeRaftDriftVector(
            fusedVx,
            fusedVz,
            isAnchored: false,
            DriftMinSpeedMetersPerSec,
            out float driftDeg,
            out _);

        return new SeaChartTelemetrySnapshot(
            isAnchored: false,
            speedMetersPerSec: fusedSpeed,
            speedTenths: speedTenths,
            hasDriftHeading: hasDrift,
            driftHeadingDegrees: driftDeg,
            hasClockTime: hasClock,
            clockHour: clockHour,
            clockMinute: clockMinute,
            isFromAuthoritativeHost: true);
    }

    /// <summary>
    /// İstemci tarafında taze Host <c>TELEM</c> paketini öncelikli kullanır; paket bayatlarsa veya
    /// gelmemişse <c>sqrt(max(0, networkVelocity))</c> + <c>networkPosition</c> yer değiştirme yedeğine düşer.
    /// </summary>
    public SeaChartTelemetrySnapshot UpdateClient(
        double raftAbsX,
        double raftAbsZ,
        float networkVelocitySqrMag,
        float fallbackDirX,
        float fallbackDirZ,
        bool localIsAnchored,
        float unscaledTime,
        bool hasLocalClock,
        int localClockHour,
        int localClockMinute)
    {
        UpdateDisplacementSample(raftAbsX, raftAbsZ, unscaledTime);

        if (HasFreshRemoteTelemetry(unscaledTime))
        {
            bool hasClock = _remoteClockTotalMinutes >= 0 || hasLocalClock;
            int hour = _remoteClockTotalMinutes >= 0 ? _remoteClockTotalMinutes / 60 : localClockHour;
            int minute = _remoteClockTotalMinutes >= 0 ? _remoteClockTotalMinutes % 60 : localClockMinute;

            if (_remoteIsAnchored)
            {
                return new SeaChartTelemetrySnapshot(
                    isAnchored: true,
                    speedMetersPerSec: 0f,
                    speedTenths: -1,
                    hasDriftHeading: false,
                    driftHeadingDegrees: 0f,
                    hasClockTime: hasClock,
                    clockHour: hour,
                    clockMinute: minute,
                    isFromAuthoritativeHost: true);
            }

            float remoteSpeed = _remoteSpeedTenths / 10f;
            bool hasDrift = remoteSpeed >= DriftMinSpeedMetersPerSec;
            return new SeaChartTelemetrySnapshot(
                isAnchored: false,
                speedMetersPerSec: remoteSpeed,
                speedTenths: _remoteSpeedTenths,
                hasDriftHeading: hasDrift,
                driftHeadingDegrees: hasDrift ? _remoteDriftHeadingDeg : 0f,
                hasClockTime: hasClock,
                clockHour: hour,
                clockMinute: minute,
                isFromAuthoritativeHost: true);
        }

        if (localIsAnchored)
        {
            return new SeaChartTelemetrySnapshot(
                isAnchored: true,
                speedMetersPerSec: 0f,
                speedTenths: -1,
                hasDriftHeading: false,
                driftHeadingDegrees: 0f,
                hasClockTime: hasLocalClock,
                clockHour: localClockHour,
                clockMinute: localClockMinute,
                isFromAuthoritativeHost: false);
        }

        // Message_Raft.Velocity sqrMagnitude olduğu için gerçek hız için karekök alınır
        float safeNetSqr = IsFinite(networkVelocitySqrMag) ? MathF.Max(0f, networkVelocitySqrMag) : 0f;
        float netSpeed = MathF.Sqrt(safeNetSqr);

        float fallbackSpeed;
        if (_hasDispEstimate && _lowDispDurationSeconds > PhantomCollisionSuppressSeconds)
        {
            fallbackSpeed = 0f;
        }
        else if (_hasDispEstimate && _emaDispSpeed >= SpeedDeadzoneMetersPerSec)
        {
            fallbackSpeed = netSpeed >= SpeedDeadzoneMetersPerSec
                ? (0.50f * netSpeed) + (0.50f * _emaDispSpeed)
                : _emaDispSpeed;
        }
        else
        {
            fallbackSpeed = netSpeed;
        }

        if (fallbackSpeed < SpeedDeadzoneMetersPerSec)
        {
            fallbackSpeed = 0f;
        }

        int speedTenths = Math.Clamp((int)MathF.Round(fallbackSpeed * 10f), 0, 999);
        float dirVx = (_hasDispEstimate && _emaDispSpeed >= DriftMinSpeedMetersPerSec)
            ? _emaDispVx
            : (IsFinite(fallbackDirX) ? fallbackDirX * fallbackSpeed : 0f);
        float dirVz = (_hasDispEstimate && _emaDispSpeed >= DriftMinSpeedMetersPerSec)
            ? _emaDispVz
            : (IsFinite(fallbackDirZ) ? fallbackDirZ * fallbackSpeed : 0f);

        float fallbackDriftDeg = 0f;
        bool hasFallbackDrift = fallbackSpeed >= DriftMinSpeedMetersPerSec &&
            SeaChartAtmosphereMath.TryComputeRaftDriftVector(
                dirVx,
                dirVz,
                isAnchored: false,
                0.05f,
                out fallbackDriftDeg,
                out _);

        return new SeaChartTelemetrySnapshot(
            isAnchored: false,
            speedMetersPerSec: fallbackSpeed,
            speedTenths: speedTenths,
            hasDriftHeading: hasFallbackDrift,
            driftHeadingDegrees: hasFallbackDrift ? fallbackDriftDeg : 0f,
            hasClockTime: hasLocalClock,
            clockHour: localClockHour,
            clockMinute: localClockMinute,
            isFromAuthoritativeHost: false);
    }

    /// <summary>
    /// Host'un çok oyunculu oturumda yeni <c>[RSM|1|TELEM]</c> paketi gönderip göndermemesi gerektiğini
    /// delta kısıtlaması (0.50 sn) ve kalp atışı (2.50 sn) kurallarına göre belirler.
    /// </summary>
    public bool ShouldHostBroadcastTelemetry(in SeaChartTelemetrySnapshot snapshot, float unscaledTime)
    {
        if (float.IsNaN(unscaledTime) || float.IsInfinity(unscaledTime))
        {
            return false;
        }

        bool shouldSend = false;
        if (!_hasBroadcastOnce)
        {
            shouldSend = true;
        }
        else
        {
            float elapsed = unscaledTime - _lastBroadcastTime;
            if (elapsed >= TelemetryHeartbeatSeconds)
            {
                shouldSend = true;
            }
            else if (elapsed >= TelemetryBroadcastThrottleSeconds)
            {
                bool anchorChanged = snapshot.IsAnchored != _lastBroadcastAnchored;
                bool speedChanged = snapshot.SpeedTenths != _lastBroadcastSpeedTenths;
                bool headingChanged = snapshot.HasDriftHeading &&
                    ComputeSmallestAngleDeltaDegrees(snapshot.DriftHeadingDegrees, _lastBroadcastDriftDeg) >= BroadcastHeadingDeltaThresholdDeg;
                shouldSend = anchorChanged || speedChanged || headingChanged;
            }
        }

        if (shouldSend)
        {
            _hasBroadcastOnce = true;
            _lastBroadcastTime = unscaledTime;
            _lastBroadcastAnchored = snapshot.IsAnchored;
            _lastBroadcastSpeedTenths = snapshot.SpeedTenths;
            _lastBroadcastDriftDeg = snapshot.HasDriftHeading ? snapshot.DriftHeadingDegrees : _lastBroadcastDriftDeg;
        }

        return shouldSend;
    }

    private void UpdateDisplacementSample(double absX, double absZ, float unscaledTime)
    {
        if (double.IsNaN(absX) || double.IsInfinity(absX) ||
            double.IsNaN(absZ) || double.IsInfinity(absZ) ||
            !IsFinite(unscaledTime))
        {
            return;
        }

        if (!_hasPrevSample)
        {
            _hasPrevSample = true;
            _prevAbsX = absX;
            _prevAbsZ = absZ;
            _prevSampleTime = unscaledTime;
            return;
        }

        float dt = unscaledTime - _prevSampleTime;
        if (dt < 0f || dt > MaxDisplacementWindowSeconds)
        {
            // Uzun duraklama / sahne geçişi sonrası sıçramayı sıfırla
            _prevAbsX = absX;
            _prevAbsZ = absZ;
            _prevSampleTime = unscaledTime;
            return;
        }

        if (dt < MinDisplacementWindowSeconds)
        {
            return;
        }

        float rawVx = (float)((absX - _prevAbsX) / dt);
        float rawVz = (float)((absZ - _prevAbsZ) / dt);
        float rawSpeed = MathF.Sqrt((rawVx * rawVx) + (rawVz * rawVz));

        _prevAbsX = absX;
        _prevAbsZ = absZ;
        _prevSampleTime = unscaledTime;

        if (rawSpeed < SpeedDeadzoneMetersPerSec)
        {
            _lowDispDurationSeconds += dt;
            rawVx = 0f;
            rawVz = 0f;
        }
        else
        {
            _lowDispDurationSeconds = 0f;
        }

        if (!_hasDispEstimate)
        {
            _emaDispVx = rawVx;
            _emaDispVz = rawVz;
            _hasDispEstimate = true;
        }
        else
        {
            float alpha = 1f - MathF.Exp(-dt / EmaTauSeconds);
            _emaDispVx += (rawVx - _emaDispVx) * alpha;
            _emaDispVz += (rawVz - _emaDispVz) * alpha;
        }

        _emaDispSpeed = MathF.Sqrt((_emaDispVx * _emaDispVx) + (_emaDispVz * _emaDispVz));
        if (_emaDispSpeed < SpeedDeadzoneMetersPerSec)
        {
            _emaDispSpeed = 0f;
            _emaDispVx = 0f;
            _emaDispVz = 0f;
        }
    }

    private static float ComputeSmallestAngleDeltaDegrees(float a, float b)
    {
        float diff = MathF.Abs(IsometricProjectionMath.NormalizeAngle360(a) - IsometricProjectionMath.NormalizeAngle360(b));
        return diff > 180f ? 360f - diff : diff;
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
}
