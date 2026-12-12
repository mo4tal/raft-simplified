using System;

namespace RaftSimplified.SeaChart.Core;

/// <summary>
/// Küçük HUD minimap için kullanıcı tarafından seçilebilen görünüm kipi.
/// </summary>
public enum MinimapDisplayMode
{
    Strategic = 0,
    Semi3D = 1,
}

/// <summary>
/// Dinamik Yarı-3D otopilot yönetmeninin oyuncunun çevre ve hareket durumuna göre sınıflandırdığı bağlam.
/// </summary>
public enum Semi3DContextKind : byte
{
    RaftDeck = 0,
    OpenSeaSailing = 1,
    SurfaceSwim = 2,
    UnderwaterDive = 3,
    IslandExploration = 4,
    HighAltitude = 5,
}

/// <summary>
/// <see cref="Semi3DDynamicDirector.Update"/> çağrısına her karede tahsissiz (0 B/frame) aktarılan durum girdileri.
/// <para>
/// Açı sözleşmeleri:
/// <list type="bullet">
/// <item><see cref="LookYawDeg"/>: Yatay bakış yönü (Kuzey +Z = 0°, Doğu +X = 90°, Güney -Z = 180°, Batı -X = 270°).</item>
/// <item><see cref="LookPitchDeg"/>: Dikey kamera eğimi <c>[-89°, +89°]</c>; <b>pozitif = aşağı (zemine/suya) bakış</b>, <b>negatif = yukarı (gökyüzüne) bakış</b>.</item>
/// </list>
/// </para>
/// </summary>
public readonly struct Semi3DDirectorInput
{
    public Semi3DDirectorInput(
        double playerAbsX,
        double playerAbsZ,
        float playerWorldY,
        float seaLevelY,
        float lookYawDeg,
        float lookPitchDeg,
        bool rotateWithHeading,
        bool isOnRaft,
        bool isInWater,
        bool isSubmerged,
        bool isSprinting,
        bool isMoving,
        float raftDistMeters,
        float raftSpeedMps,
        bool hasRaftDrift,
        float raftDriftHeadingDeg,
        float basePresetRangeMeters,
        float configuredBasePitchDeg,
        float unscaledTime)
    {
        PlayerAbsX = playerAbsX;
        PlayerAbsZ = playerAbsZ;
        PlayerWorldY = playerWorldY;
        SeaLevelY = seaLevelY;
        LookYawDeg = lookYawDeg;
        LookPitchDeg = lookPitchDeg;
        RotateWithHeading = rotateWithHeading;
        IsOnRaft = isOnRaft;
        IsInWater = isInWater;
        IsSubmerged = isSubmerged;
        IsSprinting = isSprinting;
        IsMoving = isMoving;
        RaftDistMeters = raftDistMeters;
        RaftSpeedMps = raftSpeedMps;
        HasRaftDrift = hasRaftDrift;
        RaftDriftHeadingDeg = raftDriftHeadingDeg;
        BasePresetRangeMeters = basePresetRangeMeters;
        ConfiguredBasePitchDeg = configuredBasePitchDeg;
        UnscaledTime = unscaledTime;
    }

    public double PlayerAbsX { get; }
    public double PlayerAbsZ { get; }
    public float PlayerWorldY { get; }
    public float SeaLevelY { get; }
    public float LookYawDeg { get; }
    public float LookPitchDeg { get; }
    public bool RotateWithHeading { get; }
    public bool IsOnRaft { get; }
    public bool IsInWater { get; }
    public bool IsSubmerged { get; }
    public bool IsSprinting { get; }
    public bool IsMoving { get; }
    public float RaftDistMeters { get; }
    public float RaftSpeedMps { get; }
    public bool HasRaftDrift { get; }
    public float RaftDriftHeadingDeg { get; }
    public float BasePresetRangeMeters { get; }
    public float ConfiguredBasePitchDeg { get; }
    public float UnscaledTime { get; }
}

/// <summary>
/// <see cref="Semi3DDynamicDirector"/> tarafından üretilen, kamera renderı ve 1:1 piksel kilitli
/// minimap katmanları tarafından ortak kullanılan sıfır tahsisli poz çıktısı.
/// </summary>
public readonly struct Semi3DDirectorPose
{
    public Semi3DDirectorPose(
        Semi3DContextKind context,
        float cameraYawDeg,
        float cameraPitchDeg,
        float effectiveOrthoHalfMeters,
        float focusOffsetWorldX,
        float focusOffsetWorldY,
        float focusOffsetWorldZ,
        float horizonBankDeg,
        float fovConePerspectiveScaleY,
        float waterSurfaceOpacity,
        float dynamicNearClipMeters,
        float underwaterBlend01,
        float altitudeBlend01,
        int depthOrAltitudeMetersRounded)
    {
        Context = context;
        CameraYawDeg = cameraYawDeg;
        CameraPitchDeg = cameraPitchDeg;
        EffectiveOrthoHalfMeters = effectiveOrthoHalfMeters;
        FocusOffsetWorldX = focusOffsetWorldX;
        FocusOffsetWorldY = focusOffsetWorldY;
        FocusOffsetWorldZ = focusOffsetWorldZ;
        HorizonBankDeg = horizonBankDeg;
        FovConePerspectiveScaleY = fovConePerspectiveScaleY;
        WaterSurfaceOpacity = waterSurfaceOpacity;
        DynamicNearClipMeters = dynamicNearClipMeters;
        UnderwaterBlend01 = underwaterBlend01;
        AltitudeBlend01 = altitudeBlend01;
        DepthOrAltitudeMetersRounded = depthOrAltitudeMetersRounded;
    }

    public Semi3DContextKind Context { get; }
    public float CameraYawDeg { get; }
    public float CameraPitchDeg { get; }
    public float EffectiveOrthoHalfMeters { get; }
    public float FocusOffsetWorldX { get; }
    public float FocusOffsetWorldY { get; }
    public float FocusOffsetWorldZ { get; }
    public float HorizonBankDeg { get; }
    public float FovConePerspectiveScaleY { get; }
    public float WaterSurfaceOpacity { get; }
    public float DynamicNearClipMeters { get; }
    public float UnderwaterBlend01 { get; }
    public float AltitudeBlend01 { get; }
    public int DepthOrAltitudeMetersRounded { get; }
}

/// <summary>
/// Küçük HUD minimap için tamamen eller serbest, kare hızından bağımsız (üstel EMA)
/// dinamik Yarı-3D otopilot kamera yönetmeni (0 B/frame, Unity bağımlılığı yok).
/// </summary>
public sealed class Semi3DDynamicDirector
{
    private const float Deg2Rad = MathF.PI / 180f;
    private const float Rad2Deg = 180f / MathF.PI;
    private const float CameraBackoffMeters = 220f;
    private const float MaxHorizonBankDeg = 4.5f;
    private const float MaxCourseLeadDeg = 18f;
    private const float MinOrthoHalfMeters = 28f;
    private const float MaxOrthoHalfMeters = 420f;
    private const float MinNearClipMeters = 1.0f;
    private const float MaxNearClipMeters = 520.0f;
    private const float MinUnderwaterClearanceMeters = 5.5f;
    private const float MaxValidDtSeconds = 0.75f;
    private const float MaxPlausibleSpeedMps = 40f;

    private bool _initialized;
    private double _prevAbsX;
    private double _prevAbsZ;
    private float _prevTime;

    private float _velEmaX;
    private float _velEmaZ;

    private float _smoothedYawDeg;
    private float _smoothedPitchDeg = 48f;
    private float _smoothedOrthoHalfMeters = 108f;
    private float _smoothedFocusOffsetX;
    private float _smoothedFocusOffsetZ;
    private float _smoothedFocusWorldY;
    private float _smoothedBankDeg;
    private float _smoothedWaterOpacity = 0.80f;
    private float _smoothedNearClip = MinNearClipMeters;
    private float _smoothedUnderwaterBlend;
    private float _smoothedAltitudeBlend;

    public void Reset()
    {
        _initialized = false;
        _prevAbsX = 0.0;
        _prevAbsZ = 0.0;
        _prevTime = 0f;
        _velEmaX = 0f;
        _velEmaZ = 0f;
        _smoothedYawDeg = 0f;
        _smoothedPitchDeg = 48f;
        _smoothedOrthoHalfMeters = 108f;
        _smoothedFocusOffsetX = 0f;
        _smoothedFocusOffsetZ = 0f;
        _smoothedFocusWorldY = 0f;
        _smoothedBankDeg = 0f;
        _smoothedWaterOpacity = 0.80f;
        _smoothedNearClip = MinNearClipMeters;
        _smoothedUnderwaterBlend = 0f;
        _smoothedAltitudeBlend = 0f;
    }

    public Semi3DDirectorPose Update(in Semi3DDirectorInput input)
    {
        double absX = SanitizeDouble(input.PlayerAbsX, _initialized ? _prevAbsX : 0.0);
        double absZ = SanitizeDouble(input.PlayerAbsZ, _initialized ? _prevAbsZ : 0.0);
        float playerY = SanitizeFloat(input.PlayerWorldY, 0f);
        float seaLevelY = SanitizeFloat(input.SeaLevelY, 0f);
        float lookYawDeg = IsometricProjectionMath.NormalizeAngle360(SanitizeFloat(input.LookYawDeg, 0f));
        float lookPitchDeg = Math.Clamp(SanitizeFloat(input.LookPitchDeg, 0f), -89f, 89f);
        float raftDist = MathF.Max(0f, SanitizeFloat(input.RaftDistMeters, 0f));
        float raftSpeed = Math.Clamp(SanitizeFloat(input.RaftSpeedMps, 0f), 0f, 30f);
        float raftDriftHeading = IsometricProjectionMath.NormalizeAngle360(SanitizeFloat(input.RaftDriftHeadingDeg, lookYawDeg));
        float basePresetRange = Math.Clamp(SanitizeFloat(input.BasePresetRangeMeters, 200f), 40f, 600f);
        float configuredBasePitch = Math.Clamp(
            SanitizeFloat(input.ConfiguredBasePitchDeg, 52f),
            IsometricProjectionMath.MinPitchDegrees,
            IsometricProjectionMath.MaxPitchDegrees);
        float now = SanitizeFloat(input.UnscaledTime, _initialized ? _prevTime : 0f);

        float dt = _initialized ? (now - _prevTime) : 0f;
        bool resetKinematics = !_initialized || dt < 0f || dt > MaxValidDtSeconds;

        if (resetKinematics)
        {
            _velEmaX = 0f;
            _velEmaZ = 0f;
        }
        else if (dt > 0.0001f)
        {
            double dx = absX - _prevAbsX;
            double dz = absZ - _prevAbsZ;
            float instVx = (float)(dx / dt);
            float instVz = (float)(dz / dt);
            float instSpeedSq = (instVx * instVx) + (instVz * instVz);

            if (float.IsNaN(instSpeedSq) || float.IsInfinity(instSpeedSq) ||
                instSpeedSq > (MaxPlausibleSpeedMps * MaxPlausibleSpeedMps))
            {
                // WorldShift veya ışınlanma sıçramasında hız EMA'sı temizlenir
                _velEmaX = 0f;
                _velEmaZ = 0f;
            }
            else
            {
                float alphaVel = ExpAlpha(dt, 0.22f);
                _velEmaX += (instVx - _velEmaX) * alphaVel;
                _velEmaZ += (instVz - _velEmaZ) * alphaVel;
            }
        }

        _prevAbsX = absX;
        _prevAbsZ = absZ;
        _prevTime = now;

        float playerSpeed = MathF.Sqrt((_velEmaX * _velEmaX) + (_velEmaZ * _velEmaZ));
        if (playerSpeed < 0.08f || !IsFinite(playerSpeed))
        {
            playerSpeed = 0f;
        }

        float depth = playerY - seaLevelY; // negatif: su altı, pozitif: su üstü / rakım
        Semi3DContextKind context = ClassifyContext(
            depth,
            input.IsOnRaft,
            input.IsInWater,
            input.IsSubmerged,
            raftDist,
            raftSpeed);

        // 1) Hedef kamera yaw (RotateWithHeading açıkken bakış + hızlı seyirde ±18° rota ön-takibi)
        float targetYawDeg = ComputeTargetYaw(
            lookYawDeg,
            input.RotateWithHeading,
            context,
            input.IsOnRaft,
            input.HasRaftDrift,
            raftDriftHeading,
            raftSpeed,
            playerSpeed);

        // 2) Hedef kamera pitch (bağlama göre + oyuncunun dikey bakış açısından ±4° modülasyon)
        float targetPitchDeg = ComputeTargetPitch(
            context,
            depth,
            raftSpeed,
            lookPitchDeg,
            configuredBasePitch);

        // 3) Hedef ortografik yarı menzil (bağlam ölçeği x preset, [28m..420m])
        float targetOrthoHalf = ComputeTargetOrthoHalfMeters(context, basePresetRange, raftSpeed);

        // 4) İleri bakış ofseti (bakış + hareket yönü füzyonu; kadranın %65-70'i önümüzü gösterir)
        ComputeTargetForwardLookAhead(
            lookYawDeg,
            context,
            input.IsMoving,
            input.IsSprinting,
            input.HasRaftDrift,
            raftDriftHeading,
            raftSpeed,
            playerSpeed,
            _initialized ? _smoothedOrthoHalfMeters : targetOrthoHalf,
            out float targetOffsetX,
            out float targetOffsetZ);

        // 5) Su yüzeyi opaklığı (-0.3m .. -2.2m arasında 0.80 -> 0.00 kesintisiz erime)
        float depthBelowSea = -depth;
        float waterFadeT = Clamp01((depthBelowSea - 0.3f) / (2.2f - 0.3f));
        float targetWaterOpacity = input.IsSubmerged ? 0f : (0.80f * (1f - waterFadeT));

        // 6) Su altı / yüksek rakım görsel geçiş katsayıları
        float targetUnderwaterBlend = (input.IsSubmerged || depth < -0.4f)
            ? Clamp01(input.IsSubmerged ? MathF.Max(0.75f, depthBelowSea / 4.0f) : (depthBelowSea - 0.4f) / 3.6f)
            : 0f;
        float targetAltitudeBlend = (!input.IsInWater && depth > 4.0f)
            ? Clamp01((depth - 4.0f) / 16.0f)
            : 0f;

        if (!_initialized)
        {
            _initialized = true;
            _smoothedYawDeg = targetYawDeg;
            _smoothedPitchDeg = targetPitchDeg;
            _smoothedOrthoHalfMeters = targetOrthoHalf;
            _smoothedFocusOffsetX = targetOffsetX;
            _smoothedFocusOffsetZ = targetOffsetZ;
            _smoothedFocusWorldY = playerY;
            _smoothedBankDeg = 0f;
            _smoothedWaterOpacity = targetWaterOpacity;
            _smoothedUnderwaterBlend = targetUnderwaterBlend;
            _smoothedAltitudeBlend = targetAltitudeBlend;
            _smoothedNearClip = ComputeTargetNearClip(depthBelowSea, _smoothedPitchDeg, _smoothedOrthoHalfMeters);
        }
        else if (dt > 0.0001f && !resetKinematics)
        {
            float prevYaw = _smoothedYawDeg;
            float yawAlpha = ExpAlpha(dt, input.RotateWithHeading ? 0.14f : 0.18f);
            float yawStep = ShortestAngleDeltaDeg(_smoothedYawDeg, targetYawDeg) * yawAlpha;
            _smoothedYawDeg = IsometricProjectionMath.NormalizeAngle360(_smoothedYawDeg + yawStep);

            float yawRateDegPerSec = ShortestAngleDeltaDeg(prevYaw, _smoothedYawDeg) / dt;
            float targetBank = input.RotateWithHeading
                ? Math.Clamp(-yawRateDegPerSec * 0.025f, -MaxHorizonBankDeg, MaxHorizonBankDeg)
                : 0f;
            _smoothedBankDeg += (targetBank - _smoothedBankDeg) * ExpAlpha(dt, 0.16f);
            _smoothedBankDeg = Math.Clamp(_smoothedBankDeg, -MaxHorizonBankDeg, MaxHorizonBankDeg);

            _smoothedPitchDeg += (targetPitchDeg - _smoothedPitchDeg) * ExpAlpha(dt, 0.35f);
            _smoothedPitchDeg = Math.Clamp(
                _smoothedPitchDeg,
                IsometricProjectionMath.MinPitchDegrees,
                IsometricProjectionMath.MaxPitchDegrees);

            _smoothedOrthoHalfMeters += (targetOrthoHalf - _smoothedOrthoHalfMeters) * ExpAlpha(dt, 0.40f);
            _smoothedOrthoHalfMeters = Math.Clamp(_smoothedOrthoHalfMeters, MinOrthoHalfMeters, MaxOrthoHalfMeters);

            float offsetAlpha = ExpAlpha(dt, 0.28f);
            _smoothedFocusOffsetX += (targetOffsetX - _smoothedFocusOffsetX) * offsetAlpha;
            _smoothedFocusOffsetZ += (targetOffsetZ - _smoothedFocusOffsetZ) * offsetAlpha;

            // Dikey odak: dalga salınımında yavaş sönüm, yüksek tırmanış/derin dalışta duyarlı takip
            if (MathF.Abs(playerY - _smoothedFocusWorldY) > 25f)
            {
                _smoothedFocusWorldY = playerY;
            }
            else
            {
                float yTau = MathF.Abs(depth) < 2.5f ? 0.55f : 0.30f;
                _smoothedFocusWorldY += (playerY - _smoothedFocusWorldY) * ExpAlpha(dt, yTau);
            }

            _smoothedWaterOpacity += (targetWaterOpacity - _smoothedWaterOpacity) * ExpAlpha(dt, 0.18f);
            _smoothedWaterOpacity = _smoothedWaterOpacity < 0.005f ? 0f : Math.Clamp(_smoothedWaterOpacity, 0f, 0.80f);

            float envAlpha = ExpAlpha(dt, 0.30f);
            _smoothedUnderwaterBlend = Clamp01(_smoothedUnderwaterBlend + ((targetUnderwaterBlend - _smoothedUnderwaterBlend) * envAlpha));
            _smoothedAltitudeBlend = Clamp01(_smoothedAltitudeBlend + ((targetAltitudeBlend - _smoothedAltitudeBlend) * envAlpha));

            float targetNearClip = ComputeTargetNearClip(depthBelowSea, _smoothedPitchDeg, _smoothedOrthoHalfMeters);
            _smoothedNearClip += (targetNearClip - _smoothedNearClip) * ExpAlpha(dt, 0.24f);
            _smoothedNearClip = Math.Clamp(_smoothedNearClip, MinNearClipMeters, MaxNearClipMeters);
        }
        else if (resetKinematics)
        {
            // Uzun duraklama / zaman geri sarma sonrası güvenli anlık hizalama
            _smoothedYawDeg = targetYawDeg;
            _smoothedPitchDeg = targetPitchDeg;
            _smoothedOrthoHalfMeters = targetOrthoHalf;
            _smoothedFocusOffsetX = targetOffsetX;
            _smoothedFocusOffsetZ = targetOffsetZ;
            _smoothedFocusWorldY = playerY;
            _smoothedBankDeg = 0f;
            _smoothedWaterOpacity = targetWaterOpacity;
            _smoothedUnderwaterBlend = targetUnderwaterBlend;
            _smoothedAltitudeBlend = targetAltitudeBlend;
            _smoothedNearClip = ComputeTargetNearClip(depthBelowSea, _smoothedPitchDeg, _smoothedOrthoHalfMeters);
        }

        float fovScaleY = Math.Clamp(MathF.Sin(_smoothedPitchDeg * Deg2Rad), 0.58f, 1.0f);
        float focusOffsetY = SanitizeFloat(_smoothedFocusWorldY - playerY, 0f);
        int depthRounded = (int)MathF.Round(depth);

        return new Semi3DDirectorPose(
            context: context,
            cameraYawDeg: IsometricProjectionMath.NormalizeAngle360(SanitizeFloat(_smoothedYawDeg, 0f)),
            cameraPitchDeg: Math.Clamp(
                SanitizeFloat(_smoothedPitchDeg, 48f),
                IsometricProjectionMath.MinPitchDegrees,
                IsometricProjectionMath.MaxPitchDegrees),
            effectiveOrthoHalfMeters: Math.Clamp(
                SanitizeFloat(_smoothedOrthoHalfMeters, 108f),
                MinOrthoHalfMeters,
                MaxOrthoHalfMeters),
            focusOffsetWorldX: SanitizeFloat(_smoothedFocusOffsetX, 0f),
            focusOffsetWorldY: focusOffsetY,
            focusOffsetWorldZ: SanitizeFloat(_smoothedFocusOffsetZ, 0f),
            horizonBankDeg: Math.Clamp(SanitizeFloat(_smoothedBankDeg, 0f), -MaxHorizonBankDeg, MaxHorizonBankDeg),
            fovConePerspectiveScaleY: fovScaleY,
            waterSurfaceOpacity: Math.Clamp(SanitizeFloat(_smoothedWaterOpacity, 0.80f), 0f, 0.80f),
            dynamicNearClipMeters: Math.Clamp(SanitizeFloat(_smoothedNearClip, MinNearClipMeters), MinNearClipMeters, MaxNearClipMeters),
            underwaterBlend01: Clamp01(SanitizeFloat(_smoothedUnderwaterBlend, 0f)),
            altitudeBlend01: Clamp01(SanitizeFloat(_smoothedAltitudeBlend, 0f)),
            depthOrAltitudeMetersRounded: depthRounded);
    }

    public static Semi3DContextKind ClassifyContext(
        float depthMeters,
        bool isOnRaft,
        bool isInWater,
        bool isSubmerged,
        float raftDistMeters,
        float raftSpeedMps)
    {
        if (isSubmerged || depthMeters < -1.25f)
        {
            return Semi3DContextKind.UnderwaterDive;
        }

        if (isInWater && !isOnRaft)
        {
            return Semi3DContextKind.SurfaceSwim;
        }

        if (isOnRaft && raftSpeedMps >= 1.15f)
        {
            return Semi3DContextKind.OpenSeaSailing;
        }

        if (!isInWater && depthMeters >= 7.5f)
        {
            return Semi3DContextKind.HighAltitude;
        }

        if (!isOnRaft && !isInWater && raftDistMeters >= 16f)
        {
            return Semi3DContextKind.IslandExploration;
        }

        return Semi3DContextKind.RaftDeck;
    }

    private float ComputeTargetYaw(
        float lookYawDeg,
        bool rotateWithHeading,
        Semi3DContextKind context,
        bool isOnRaft,
        bool hasRaftDrift,
        float raftDriftHeading,
        float raftSpeed,
        float playerSpeed)
    {
        if (!rotateWithHeading)
        {
            return 0f;
        }

        bool hasCourse = false;
        float courseHeading = lookYawDeg;
        float courseSpeed = 0f;

        if (context == Semi3DContextKind.OpenSeaSailing && hasRaftDrift && raftSpeed >= 1.15f)
        {
            hasCourse = true;
            courseHeading = raftDriftHeading;
            courseSpeed = raftSpeed;
        }
        else if (playerSpeed >= 1.2f)
        {
            hasCourse = true;
            courseHeading = IsometricProjectionMath.NormalizeAngle360(MathF.Atan2(_velEmaX, _velEmaZ) * Rad2Deg);
            courseSpeed = playerSpeed;
        }
        else if (isOnRaft && hasRaftDrift && raftSpeed >= 0.8f)
        {
            hasCourse = true;
            courseHeading = raftDriftHeading;
            courseSpeed = raftSpeed;
        }

        if (!hasCourse)
        {
            return lookYawDeg;
        }

        float delta = ShortestAngleDeltaDeg(lookYawDeg, courseHeading);
        float absDelta = MathF.Abs(delta);
        // Oyuncu tamamen geriye bakıyorsa (±115°..±180°) rotaya çekmeyi yumuşakça sıfırla
        float alignmentWeight = absDelta <= 95f
            ? 1f
            : Clamp01((165f - absDelta) / 70f);
        float speedFactor = Clamp01((courseSpeed - 0.8f) / 3.2f);
        float leadDeg = Math.Clamp(delta * 0.35f * speedFactor * alignmentWeight, -MaxCourseLeadDeg, MaxCourseLeadDeg);
        return IsometricProjectionMath.NormalizeAngle360(lookYawDeg + leadDeg);
    }

    private static float ComputeTargetPitch(
        Semi3DContextKind context,
        float depthMeters,
        float raftSpeed,
        float lookPitchDeg,
        float configuredBasePitchDeg)
    {
        float contextPitch = context switch
        {
            Semi3DContextKind.OpenSeaSailing => Lerp(45f, 39f, Clamp01((raftSpeed - 1.15f) / 4.0f)),
            Semi3DContextKind.RaftDeck => 48f,
            Semi3DContextKind.SurfaceSwim => 50f,
            Semi3DContextKind.IslandExploration => 52f,
            Semi3DContextKind.HighAltitude => 56f,
            Semi3DContextKind.UnderwaterDive => Lerp(56f, 65f, Clamp01(((-depthMeters) - 1.25f) / 18.0f)),
            _ => 48f,
        };

        // Pozitif lookPitchDeg = aşağı bakış -> minimap biraz daha dik (+4°); yukarı bakış -> daha yatay (-4°)
        float lookMod = Math.Clamp(lookPitchDeg / 60f, -1f, 1f) * 4.0f;
        // Kullanıcı yapılandırması varsayılan 52°'den farklıysa nazikçe saygı göster (varsayılan 52°'de 0)
        float configBias = Math.Clamp((configuredBasePitchDeg - 52f) * 0.30f, -6f, 6f);

        return Math.Clamp(
            contextPitch + lookMod + configBias,
            IsometricProjectionMath.MinPitchDegrees,
            IsometricProjectionMath.MaxPitchDegrees);
    }

    private static float ComputeTargetOrthoHalfMeters(
        Semi3DContextKind context,
        float basePresetRangeMeters,
        float raftSpeed)
    {
        float mult = context switch
        {
            Semi3DContextKind.UnderwaterDive => 0.45f,
            Semi3DContextKind.RaftDeck => 0.54f,
            Semi3DContextKind.SurfaceSwim => 0.60f,
            Semi3DContextKind.IslandExploration => 0.68f,
            Semi3DContextKind.HighAltitude => 0.82f,
            Semi3DContextKind.OpenSeaSailing => Lerp(0.76f, 1.02f, Clamp01((raftSpeed - 1.15f) / 4.5f)),
            _ => 0.54f,
        };

        return Math.Clamp(basePresetRangeMeters * mult, MinOrthoHalfMeters, MaxOrthoHalfMeters);
    }

    private void ComputeTargetForwardLookAhead(
        float lookYawDeg,
        Semi3DContextKind context,
        bool isMoving,
        bool isSprinting,
        bool hasRaftDrift,
        float raftDriftHeading,
        float raftSpeed,
        float playerSpeed,
        float effectiveOrthoHalf,
        out float offsetX,
        out float offsetZ)
    {
        float lookRad = lookYawDeg * Deg2Rad;
        float lookDirX = MathF.Sin(lookRad);
        float lookDirZ = MathF.Cos(lookRad);

        float motionDirX = lookDirX;
        float motionDirZ = lookDirZ;
        float motionWeight = 0f;

        if (context == Semi3DContextKind.OpenSeaSailing && hasRaftDrift && raftSpeed >= 1.15f)
        {
            float driftRad = raftDriftHeading * Deg2Rad;
            motionDirX = MathF.Sin(driftRad);
            motionDirZ = MathF.Cos(driftRad);
            motionWeight = 0.40f;
        }
        else if (playerSpeed >= 0.45f)
        {
            motionDirX = _velEmaX / playerSpeed;
            motionDirZ = _velEmaZ / playerSpeed;
            motionWeight = 0.35f;
        }

        float fusedX = (lookDirX * (1f - motionWeight)) + (motionDirX * motionWeight);
        float fusedZ = (lookDirZ * (1f - motionWeight)) + (motionDirZ * motionWeight);
        float fusedLen = MathF.Sqrt((fusedX * fusedX) + (fusedZ * fusedZ));
        if (fusedLen > 0.001f)
        {
            fusedX /= fusedLen;
            fusedZ /= fusedLen;
        }
        else
        {
            fusedX = lookDirX;
            fusedZ = lookDirZ;
        }

        bool activeMotion = isMoving || playerSpeed >= 0.45f;
        float fraction = context switch
        {
            Semi3DContextKind.OpenSeaSailing => Lerp(0.18f, 0.28f, Clamp01((raftSpeed - 1.15f) / 3.5f)),
            Semi3DContextKind.SurfaceSwim => isSprinting ? 0.27f : (activeMotion ? 0.21f : 0.12f),
            Semi3DContextKind.UnderwaterDive => isSprinting ? 0.24f : (activeMotion ? 0.18f : 0.10f),
            Semi3DContextKind.IslandExploration => isSprinting ? 0.26f : (activeMotion ? 0.18f : 0.11f),
            Semi3DContextKind.HighAltitude => isSprinting ? 0.25f : (activeMotion ? 0.17f : 0.11f),
            _ => isSprinting ? 0.22f : (activeMotion ? 0.16f : 0.10f),
        };

        float shiftMeters = effectiveOrthoHalf * fraction;
        offsetX = fusedX * shiftMeters;
        offsetZ = fusedZ * shiftMeters;
    }

    private static float ComputeTargetNearClip(float depthBelowSeaMeters, float pitchDeg, float effectiveOrthoHalfMeters)
    {
        if (depthBelowSeaMeters <= 2.0f)
        {
            return MinNearClipMeters;
        }

        float pitchRad = Math.Clamp(pitchDeg, IsometricProjectionMath.MinPitchDegrees, IsometricProjectionMath.MaxPitchDegrees) * Deg2Rad;
        float sinPitch = MathF.Max(0.25f, MathF.Sin(pitchRad));
        float cosPitch = MathF.Cos(pitchRad);
        float cotPitch = cosPitch / sinPitch;

        // Oyuncunun üzerinde en az 5.5m temiz dikey boşluk bırakırken yüksek çıkıntıları/su üstü yapılarını kes
        float maxSafeClipByClearance = CameraBackoffMeters - (MinUnderwaterClearanceMeters / sinPitch);
        float desiredClearance = MathF.Max(MinUnderwaterClearanceMeters + 0.5f, depthBelowSeaMeters * 0.55f);
        float targetCeilingClip = CameraBackoffMeters - (desiredClearance / sinPitch);
        // Geniş menzilde dairesel kadranın alt deniz tabanını kesmemek için orto-kotanjant tavanı
        float maxClipForOrtho = MathF.Max(MinNearClipMeters, CameraBackoffMeters - (effectiveOrthoHalfMeters * cotPitch * 0.65f));

        float fullDiveClip = MathF.Min(MathF.Min(targetCeilingClip, maxSafeClipByClearance), maxClipForOrtho);
        fullDiveClip = Math.Clamp(fullDiveClip, MinNearClipMeters, MaxNearClipMeters);

        float diveRampT = Clamp01((depthBelowSeaMeters - 2.0f) / 6.0f);
        return Math.Clamp(Lerp(MinNearClipMeters, fullDiveClip, diveRampT), MinNearClipMeters, MaxNearClipMeters);
    }

    private static float ShortestAngleDeltaDeg(float fromDeg, float toDeg)
    {
        float diff = IsometricProjectionMath.NormalizeAngle360(toDeg) - IsometricProjectionMath.NormalizeAngle360(fromDeg);
        if (diff > 180f) diff -= 360f;
        else if (diff < -180f) diff += 360f;
        return diff;
    }

    private static float ExpAlpha(float dt, float tauSeconds)
    {
        if (dt <= 0f || tauSeconds <= 0.0001f)
        {
            return 1f;
        }

        return Clamp01(1f - MathF.Exp(-dt / tauSeconds));
    }

    private static float Lerp(float a, float b, float t) => a + ((b - a) * Clamp01(t));

    private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);

    private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

    private static float SanitizeFloat(float v, float fallback) => IsFinite(v) ? v : fallback;

    private static double SanitizeDouble(double v, double fallback) => (!double.IsNaN(v) && !double.IsInfinity(v)) ? v : fallback;
}
