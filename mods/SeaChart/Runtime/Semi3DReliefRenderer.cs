using System;
using RaftSimplified.SeaChart.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// <c>camera.enabled = false</c> disipliniyle çalışan, uyarlanabilir boşta tarama hızına sahip
/// (hareketliyken tam Hz, sabitken en fazla 6 Hz), 3D deniz seviyesi dalgalı su düzlemi
/// (<c>_waterSurfaceGo</c>) ve genişletilmiş 3D model/LOD kapsamı sunan yarı-3D izometrik kabartma motoru.
/// </summary>
internal sealed class Semi3DReliefRenderer
{
    private const int MinimapResolution = 320;
    private const int DefaultModalWidth = 768;
    private const int DefaultModalHeight = 512;
    private const float CameraBackoffMeters = 220f;
    private const float WaterTileWorldMeters = 36f;

    private Camera? _camera;
    private RenderTexture? _minimapRt;
    private RenderTexture? _modalRt;
    private int _modalRtWidth = DefaultModalWidth;
    private int _modalRtHeight = DefaultModalHeight;

    private GameObject? _waterSurfaceGo;
    private Mesh? _waterSurfaceMesh;
    private Material? _waterSurfaceMat;

    private int _renderLayerMask;
    private bool _maskResolvedWithGround;
    private bool _cachedIncludeDetailModels = true;

    private float _lastMinimapRenderTime = -10f;
    private Vector3 _lastMinimapFocusPos;
    private float _lastMinimapYaw;
    private float _lastMinimapPitch;
    private float _lastMinimapOrtho;
    private float _lastMinimapNearClip = 1.0f;
    private float _lastMinimapWaterOpacity = 0.80f;
    private bool _hasMinimapPose;

    private float _lastModalRenderTime = -10f;
    private Vector3 _lastModalFocusPos;
    private float _lastModalYaw;
    private float _lastModalPitch;
    private float _lastModalOrtho;
    private Vector3 _lastModalCamPos;
    private Quaternion _lastModalCamRot = Quaternion.identity;
    private float _lastModalAspect = 1.5f;
    private float _lastModalOrthoVert = 180f;
    private bool _hasModalPose;

    private Color _currentSeaColor = new(0.105f, 0.265f, 0.325f, 1.0f);
    private Color _targetSeaColor = new(0.105f, 0.265f, 0.325f, 1.0f);

    public RenderTexture? MinimapTexture => _minimapRt;
    public RenderTexture? ModalTexture => _modalRt;
    public Color CurrentSeaColor => _currentSeaColor;

    public void SetTargetSeaColor(Color targetColor, float deltaTime, bool immediate = false)
    {
        targetColor.a = 1.0f;
        _targetSeaColor = targetColor;
        if (immediate)
        {
            _currentSeaColor = targetColor;
        }
        else
        {
            float step = Math.Clamp(deltaTime * 2.5f, 0f, 1f);
            _currentSeaColor = Color.Lerp(_currentSeaColor, _targetSeaColor, step);
            _currentSeaColor.a = 1.0f;
        }

        if (_camera != null)
        {
            _camera.backgroundColor = _currentSeaColor;
        }
    }

    public void EnsureInitialized(bool includeDetailModels = true)
    {
        if (_camera == null)
        {
            var camGo = new GameObject("RaftSimplified_SeaChart_ReliefCamera")
            {
                hideFlags = HideFlags.HideAndDontSave,
            };
            UnityEngine.Object.DontDestroyOnLoad(camGo);

            _camera = camGo.AddComponent<Camera>();
            _camera.enabled = false; // ASLA her kare render etmez; yalnızca zamanlayıcı veya forceImmediate ile manuel Render()
            _camera.orthographic = true;
            _camera.renderingPath = RenderingPath.Forward;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = _currentSeaColor; // %100 opak günün saatine duyarlı kartografik deniz rengi
            _camera.nearClipPlane = 1.0f;
            _camera.farClipPlane = 600.0f;
            _camera.depthTextureMode = DepthTextureMode.None;
            _camera.useOcclusionCulling = false;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.depth = -99f;
        }

        _minimapRt ??= CreateRt("SeaChart_Minimap_RT", MinimapResolution, MinimapResolution);
        _modalRt ??= CreateRt("SeaChart_Modal_RT", _modalRtWidth, _modalRtHeight);
        EnsureWaterSurfaceCreated();
        ResolveLayerMask(includeDetailModels);
    }

    public void RenderMinimapIfDue(
        Vector3 focusWorldPos,
        float yawDegrees,
        float pitchDegrees,
        float orthoHalfExtentMeters,
        int refreshHz,
        bool includeDetailModels,
        bool enableWaterRender,
        float seaLevelY,
        float windHeadingDeg,
        bool forceImmediate = false,
        float waterOpacityOverride = 0.80f,
        float dynamicNearClip = 1.0f,
        float underwaterBlend01 = 0f)
    {
        EnsureInitialized(includeDetailModels);
        if (_camera == null || _minimapRt == null)
        {
            return;
        }

        float now = Time.unscaledTime;
        float safeOrtho = Mathf.Max(22f, orthoHalfExtentMeters);
        float safeNearClip = Mathf.Clamp(dynamicNearClip, 1.0f, 520.0f);
        float safeWaterOpacity = Mathf.Clamp01(waterOpacityOverride);

        if (!forceImmediate && _hasMinimapPose)
        {
            float posDelta = Vector3.Distance(focusWorldPos, _lastMinimapFocusPos);
            float yawDelta = ComputeAngleDeltaDeg(yawDegrees, _lastMinimapYaw);
            float pitchDelta = MathF.Abs(pitchDegrees - _lastMinimapPitch);
            float orthoDelta = MathF.Abs(safeOrtho - _lastMinimapOrtho)
                + (MathF.Abs(safeNearClip - _lastMinimapNearClip) * 0.25f)
                + (MathF.Abs(safeWaterOpacity - _lastMinimapWaterOpacity) * 10f);

            float interval = MapViewportMath.ComputeAdaptiveRenderIntervalSeconds(
                refreshHz,
                posDelta,
                yawDelta,
                pitchDelta,
                orthoDelta,
                out _);

            if ((now - _lastMinimapRenderTime) < interval)
            {
                return;
            }
        }

        _lastMinimapRenderTime = now;
        _lastMinimapFocusPos = focusWorldPos;
        _lastMinimapYaw = yawDegrees;
        _lastMinimapPitch = pitchDegrees;
        _lastMinimapOrtho = safeOrtho;
        _lastMinimapNearClip = safeNearClip;
        _lastMinimapWaterOpacity = safeWaterOpacity;
        _hasMinimapPose = true;

        _camera.ResetAspect();
        RenderInternal(
            _minimapRt,
            focusWorldPos,
            yawDegrees,
            pitchDegrees,
            safeOrtho,
            includeDetailModels,
            enableWaterRender,
            seaLevelY,
            windHeadingDeg,
            waterOpacityOverride: safeWaterOpacity,
            dynamicNearClip: safeNearClip,
            underwaterBlend01: underwaterBlend01);
    }

    public void RenderModalIfDue(
        Vector3 focusWorldPos,
        float yawDegrees,
        float pitchDegrees,
        float orthoHalfExtentMeters,
        float viewportWidth,
        float viewportHeight,
        int refreshHz,
        bool includeDetailModels,
        bool enableWaterRender,
        float seaLevelY,
        float windHeadingDeg,
        bool forceImmediate = false)
    {
        EnsureInitialized(includeDetailModels);
        if (_camera == null)
        {
            return;
        }

        float now = Time.unscaledTime;

        if (!forceImmediate && _hasModalPose)
        {
            float posDelta = Vector3.Distance(focusWorldPos, _lastModalFocusPos);
            float yawDelta = ComputeAngleDeltaDeg(yawDegrees, _lastModalYaw);
            float pitchDelta = MathF.Abs(pitchDegrees - _lastModalPitch);
            float orthoDelta = MathF.Abs(orthoHalfExtentMeters - _lastModalOrtho);

            float interval = MapViewportMath.ComputeAdaptiveRenderIntervalSeconds(
                refreshHz,
                posDelta,
                yawDelta,
                pitchDelta,
                orthoDelta,
                out _);

            if ((now - _lastModalRenderTime) < interval)
            {
                return;
            }
        }

        MapViewportMath.ComputeSemi3DCameraParams(
            viewportWidth,
            viewportHeight,
            orthoHalfExtentMeters,
            out float camAspect,
            out float orthoVerticalMeters,
            out int targetW,
            out int targetH);

        EnsureModalRtSize(targetW, targetH);
        if (_modalRt == null)
        {
            return;
        }

        _lastModalRenderTime = now;
        _lastModalFocusPos = focusWorldPos;
        _lastModalYaw = yawDegrees;
        _lastModalPitch = pitchDegrees;
        _lastModalOrtho = orthoHalfExtentMeters;
        _lastModalAspect = camAspect;
        _lastModalOrthoVert = Mathf.Max(16f, orthoVerticalMeters);

        _camera.aspect = camAspect;
        RenderInternal(
            _modalRt,
            focusWorldPos,
            yawDegrees,
            pitchDegrees,
            orthoVerticalMeters,
            includeDetailModels,
            enableWaterRender,
            seaLevelY,
            windHeadingDeg);

        _lastModalCamPos = _camera.transform.position;
        _lastModalCamRot = _camera.transform.rotation;
        _hasModalPose = true;
    }

    /// <summary>
    /// Tam ekran Yarı-3D modunda paralakssız pin bırakma için kamera görünüm noktası (<c>0..1</c>)
    /// üzerinden fiziksel yüzey veya deniz düzlemi (<paramref name="seaLevelY"/>) kesişimini hesaplar.
    /// </summary>
    public bool TryRaycastViewportToWorld(float normU, float normV, float seaLevelY, out Vector3 worldHit)
    {
        worldHit = Vector3.zero;
        if (_camera == null || !_hasModalPose)
        {
            return false;
        }

        if (float.IsNaN(normU) || float.IsInfinity(normU) ||
            float.IsNaN(normV) || float.IsInfinity(normV))
        {
            return false;
        }

        _camera.aspect = _lastModalAspect;
        _camera.orthographicSize = _lastModalOrthoVert;
        _camera.transform.SetPositionAndRotation(_lastModalCamPos, _lastModalCamRot);

        Ray ray = _camera.ViewportPointToRay(new Vector3(Mathf.Clamp01(normU), Mathf.Clamp01(normV), 0f));
        if (Physics.Raycast(ray, out RaycastHit hit, 600.0f, _renderLayerMask, QueryTriggerInteraction.Ignore))
        {
            worldHit = hit.point;
            return true;
        }

        if (MathF.Abs(ray.direction.y) > 0.0001f)
        {
            float t = (seaLevelY - ray.origin.y) / ray.direction.y;
            if (t > 0f && t < 2000f)
            {
                worldHit = ray.origin + (ray.direction * t);
                return true;
            }
        }

        return false;
    }

    private void EnsureModalRtSize(int targetW, int targetH)
    {
        if (_modalRt != null &&
            Math.Abs(_modalRtWidth - targetW) <= 2 &&
            Math.Abs(_modalRtHeight - targetH) <= 2)
        {
            return;
        }

        if (_modalRt != null)
        {
            if (_camera != null && ReferenceEquals(_camera.targetTexture, _modalRt))
            {
                _camera.targetTexture = null;
            }

            _modalRt.Release();
            UnityEngine.Object.Destroy(_modalRt);
            _modalRt = null;
        }

        _modalRtWidth = targetW;
        _modalRtHeight = targetH;
        _modalRt = CreateRt("SeaChart_Modal_RT", _modalRtWidth, _modalRtHeight);
    }

    private void EnsureWaterSurfaceCreated()
    {
        if (_waterSurfaceGo != null)
        {
            return;
        }

        ParchmentProceduralArt.EnsureInitialized();
        Shader? shader = Shader.Find("Sprites/Default")
            ?? Shader.Find("UI/Default")
            ?? Shader.Find("Unlit/Transparent");
        if (shader == null)
        {
            return;
        }

        _waterSurfaceMesh = new Mesh
        {
            name = "SeaChart_WaterSurface3D_Mesh",
            hideFlags = HideFlags.HideAndDontSave,
            vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f, 0.5f),
                new Vector3(0.5f, 0f, 0.5f),
            },
            uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
            },
            normals = new[]
            {
                Vector3.up,
                Vector3.up,
                Vector3.up,
                Vector3.up,
            },
            triangles = new[] { 0, 2, 1, 1, 2, 3 },
        };
        _waterSurfaceMesh.RecalculateBounds();

        _waterSurfaceMat = new Material(shader)
        {
            name = "SeaChart_WaterSurface3D_Mat",
            hideFlags = HideFlags.HideAndDontSave,
            mainTexture = ParchmentProceduralArt.ProceduralWaterSurfaceTexture,
            renderQueue = 3000,
        };

        _waterSurfaceGo = new GameObject("RaftSimplified_SeaChart_WaterSurface3D")
        {
            layer = 0,
            hideFlags = HideFlags.HideAndDontSave,
        };
        UnityEngine.Object.DontDestroyOnLoad(_waterSurfaceGo);

        MeshFilter mf = _waterSurfaceGo.AddComponent<MeshFilter>();
        mf.sharedMesh = _waterSurfaceMesh;

        MeshRenderer mr = _waterSurfaceGo.AddComponent<MeshRenderer>();
        mr.sharedMaterial = _waterSurfaceMat;
        mr.shadowCastingMode = ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.lightProbeUsage = LightProbeUsage.Off;
        mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

        // RenderInternal dışında ASLA aktif kalmaz (oyuncu ana kamerası asla görmez)
        _waterSurfaceGo.SetActive(false);
    }

    private void RenderInternal(
        RenderTexture target,
        Vector3 focusWorldPos,
        float yawDegrees,
        float pitchDegrees,
        float orthoVerticalMeters,
        bool includeDetailModels,
        bool enableWaterRender,
        float seaLevelY,
        float windHeadingDeg,
        float waterOpacityOverride = 0.80f,
        float dynamicNearClip = 1.0f,
        float underwaterBlend01 = 0f)
    {
        if (_camera == null)
        {
            return;
        }

        if (!target.IsCreated())
        {
            target.Create();
        }

        ResolveLayerMask(includeDetailModels);

        float clampedPitch = Mathf.Clamp(
            pitchDegrees,
            IsometricProjectionMath.MinPitchDegrees,
            IsometricProjectionMath.MaxPitchDegrees);
        Quaternion rot = Quaternion.Euler(clampedPitch, yawDegrees, 0f);
        Vector3 forward = rot * Vector3.forward;
        float safeOrtho = Mathf.Max(16f, orthoVerticalMeters);

        _camera.cullingMask = _renderLayerMask;
        _camera.nearClipPlane = Mathf.Clamp(dynamicNearClip, 1.0f, 520.0f);
        _camera.farClipPlane = 600.0f;
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = _currentSeaColor;
        _camera.orthographicSize = safeOrtho;
        _camera.transform.position = focusWorldPos - (forward * CameraBackoffMeters);
        _camera.transform.rotation = rot;
        _camera.targetTexture = target;

        // D3D11/DXVK'da derinlik/alfa bütünlüğü + 0 gölge/ışık maliyeti + uzak adalar için artırılmış LOD
        // + gece/su altı ortam aydınlatma tabanı (ana kameraya sızmadan finally ile geri yüklenir)
        float prevShadowDist = QualitySettings.shadowDistance;
        int prevPixelLights = QualitySettings.pixelLightCount;
        float prevLodBias = QualitySettings.lodBias;
        bool prevFog = RenderSettings.fog;
        AmbientMode prevAmbientMode = RenderSettings.ambientMode;
        Color prevAmbientLight = RenderSettings.ambientLight;
        float prevAmbientIntensity = RenderSettings.ambientIntensity;
        RenderTexture? prevActive = RenderTexture.active;
        try
        {
            RenderTexture.active = target;
            GL.Clear(clearDepth: true, clearColor: true, _camera.backgroundColor);
            RenderTexture.active = prevActive;

            QualitySettings.shadowDistance = 0f;
            QualitySettings.pixelLightCount = 0;
            QualitySettings.lodBias = Mathf.Max(prevLodBias, safeOrtho >= 180f ? 3.4f : 2.2f);
            RenderSettings.fog = false;

            float uw = Mathf.Clamp01(underwaterBlend01);
            Color refAmb = prevAmbientMode == AmbientMode.Flat
                ? prevAmbientLight
                : Color.Lerp(RenderSettings.ambientEquatorColor, RenderSettings.ambientSkyColor, 0.5f);
            float ambLuminance = (refAmb.r * 0.299f) + (refAmb.g * 0.587f) + (refAmb.b * 0.114f);
            if (uw > 0.05f || ambLuminance < 0.34f)
            {
                Color nightMoonFloor = new(0.28f, 0.36f, 0.45f, 1f);
                Color bathyTealFloor = new(0.24f, 0.56f, 0.62f, 1f);
                Color liftedBase = new(
                    Mathf.Max(refAmb.r, nightMoonFloor.r),
                    Mathf.Max(refAmb.g, nightMoonFloor.g),
                    Mathf.Max(refAmb.b, nightMoonFloor.b),
                    1f);
                RenderSettings.ambientMode = AmbientMode.Flat;
                RenderSettings.ambientLight = Color.Lerp(liftedBase, bathyTealFloor, uw);
                RenderSettings.ambientIntensity = Mathf.Max(prevAmbientIntensity, 1.05f);
            }

            float clampedWaterAlpha = Mathf.Clamp01(waterOpacityOverride);
            if (enableWaterRender && clampedWaterAlpha > 0.01f && _waterSurfaceGo != null && _waterSurfaceMat != null)
            {
                float planeSpan = safeOrtho * 4.5f;
                _waterSurfaceGo.transform.position = new Vector3(focusWorldPos.x, seaLevelY - 0.08f, focusWorldPos.z);
                _waterSurfaceGo.transform.rotation = Quaternion.identity;
                _waterSurfaceGo.transform.localScale = new Vector3(planeSpan, 1f, planeSpan);

                float tileRepeat = MathF.Max(2f, planeSpan / WaterTileWorldMeters);
                float windRad = windHeadingDeg * Mathf.Deg2Rad;
                double driftPhase = Time.unscaledTime * 0.065;
                float u = SeaChartAtmosphereMath.WrapUv01((focusWorldPos.x / WaterTileWorldMeters) - (driftPhase * MathF.Sin(windRad)));
                float v = SeaChartAtmosphereMath.WrapUv01((focusWorldPos.z / WaterTileWorldMeters) - (driftPhase * MathF.Cos(windRad)));

                _waterSurfaceMat.mainTextureScale = new Vector2(tileRepeat, tileRepeat);
                _waterSurfaceMat.mainTextureOffset = new Vector2(u, v);
                _waterSurfaceMat.color = new Color(
                    Mathf.Clamp01((_currentSeaColor.r * 1.18f) + 0.05f),
                    Mathf.Clamp01((_currentSeaColor.g * 1.18f) + 0.06f),
                    Mathf.Clamp01((_currentSeaColor.b * 1.18f) + 0.07f),
                    clampedWaterAlpha);

                _waterSurfaceGo.SetActive(true);
            }

            _camera.Render();
        }
        finally
        {
            if (_waterSurfaceGo != null && _waterSurfaceGo.activeSelf)
            {
                _waterSurfaceGo.SetActive(false);
            }

            RenderTexture.active = prevActive;
            QualitySettings.shadowDistance = prevShadowDist;
            QualitySettings.pixelLightCount = prevPixelLights;
            QualitySettings.lodBias = prevLodBias;
            RenderSettings.fog = prevFog;
            RenderSettings.ambientMode = prevAmbientMode;
            RenderSettings.ambientLight = prevAmbientLight;
            RenderSettings.ambientIntensity = prevAmbientIntensity;
            _camera.targetTexture = null;
        }
    }

    private void ResolveLayerMask(bool includeDetailModels)
    {
        bool groundMasksReady = (int)LayerMasks.MASK_GroundMask != 0;
        if (_maskResolvedWithGround && _renderLayerMask != 0 && _cachedIncludeDetailModels == includeDetailModels)
        {
            return;
        }

        _cachedIncludeDetailModels = includeDetailModels;

        // Dikkat: Default katmanı her zaman (1 << 0) bitmask'ı ile eklenir.
        int include =
            (int)LayerMasks.MASK_GroundMask |
            (int)LayerMasks.MASK_GroundMask_NonRaft |
            (int)LayerMasks.MASK_GroundMask_Raft |
            (int)LayerMasks.MASK_Block |
            (int)LayerMasks.MASK_Obstruction |
            (int)LayerMasks.MASK_Players |
            (int)LayerMasks.MASK_RemotePlayer |
            (1 << 0);

        string[] baseIncludeNames =
        {
            "Default",
            "Block",
            "BakedBlocks",
            "Obstruction",
            "CollideWithBlock",
            "Anchor",
            "EverythingRaft",
            "LocalPlayer",
            "RemotePlayer",
        };
        for (int i = 0; i < baseIncludeNames.Length; i++)
        {
            int layer = LayerMask.NameToLayer(baseIncludeNames[i]);
            if (layer >= 0)
            {
                include |= 1 << layer;
            }
        }

        if (includeDetailModels)
        {
            string[] detailIncludeNames =
            {
                "Tree",
                "Debris",
                "RaycastInteractable",
                "Entity",
            };
            for (int i = 0; i < detailIncludeNames.Length; i++)
            {
                int layer = LayerMask.NameToLayer(detailIncludeNames[i]);
                if (layer >= 0)
                {
                    include |= 1 << layer;
                }
            }
        }

        int exclude =
            (int)LayerMasks.MASK_Water |
            (int)LayerMasks.MASK_TransparentFX |
            (int)LayerMasks.MASK_Item |
            (int)LayerMasks.MASK_DroppedItem |
            (1 << 5); // UI katmanı dışla

        string[] excludeNames =
        {
            "Water",
            "TransparentFX",
            "UI",
            "Ignore Raycast",
            "BuildQuad",
            "RaftCollision",
            "Item",
            "MapIgnore",
            "DropItem",
            "Particles",
            "Projectiles",
            "HandCamera",
            "AICollision",
            "Ragdoll",
            "AzureSkydome",
        };
        for (int i = 0; i < excludeNames.Length; i++)
        {
            int layer = LayerMask.NameToLayer(excludeNames[i]);
            if (layer >= 0)
            {
                exclude |= 1 << layer;
            }
        }

        _renderLayerMask = include & ~exclude;
        if (_renderLayerMask == 0)
        {
            _renderLayerMask = ~exclude;
        }

        if (groundMasksReady)
        {
            _maskResolvedWithGround = true;
        }
    }

    private static float ComputeAngleDeltaDeg(float a, float b)
    {
        float diff = MathF.Abs(IsometricProjectionMath.NormalizeAngle360(a) - IsometricProjectionMath.NormalizeAngle360(b));
        return diff > 180f ? 360f - diff : diff;
    }

    private static RenderTexture CreateRt(string name, int width, int height)
    {
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32)
        {
            name = name,
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            useMipMap = false,
            autoGenerateMips = false,
            antiAliasing = 1,
            hideFlags = HideFlags.HideAndDontSave,
        };
        rt.Create();
        return rt;
    }

    public void ReleaseAll()
    {
        if (_waterSurfaceGo != null)
        {
            _waterSurfaceGo.SetActive(false);
            UnityEngine.Object.Destroy(_waterSurfaceGo);
            _waterSurfaceGo = null;
        }

        if (_waterSurfaceMat != null)
        {
            UnityEngine.Object.Destroy(_waterSurfaceMat);
            _waterSurfaceMat = null;
        }

        if (_waterSurfaceMesh != null)
        {
            UnityEngine.Object.Destroy(_waterSurfaceMesh);
            _waterSurfaceMesh = null;
        }

        if (_camera != null)
        {
            _camera.targetTexture = null;
            UnityEngine.Object.Destroy(_camera.gameObject);
            _camera = null;
        }

        if (_minimapRt != null)
        {
            _minimapRt.Release();
            UnityEngine.Object.Destroy(_minimapRt);
            _minimapRt = null;
        }

        if (_modalRt != null)
        {
            _modalRt.Release();
            UnityEngine.Object.Destroy(_modalRt);
            _modalRt = null;
        }

        _maskResolvedWithGround = false;
        _hasMinimapPose = false;
        _hasModalPose = false;
    }
}
