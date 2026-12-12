using System;
using RaftSimplified.SeaChart.Core;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// <c>camera.enabled = false</c> disipliniyle çalışan, yalnızca belirlenen aralıkta (15 Hz)
/// veya açılışta (<c>forceImmediate: true</c>) manuel <see cref="Camera.Render"/> tetikleyen yarı-3D izometrik kabartma motoru.
/// Su, gölge, şeffaf efekt ve UI katmanlarını dışlayıp yalnızca adaları, araziyi, çok katlı 3D sal yapısını ve oyuncuları çizer.
/// </summary>
internal sealed class Semi3DReliefRenderer
{
    private const int MinimapResolution = 256;
    private const int DefaultModalWidth = 768;
    private const int DefaultModalHeight = 512;
    private const float CameraBackoffMeters = 450f;

    private Camera? _camera;
    private RenderTexture? _minimapRt;
    private RenderTexture? _modalRt;
    private int _modalRtWidth = DefaultModalWidth;
    private int _modalRtHeight = DefaultModalHeight;
    private int _renderLayerMask;
    private bool _maskResolvedWithGround;
    private float _nextMinimapRenderTime;
    private float _nextModalRenderTime;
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

    public void EnsureInitialized()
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
            _camera.farClipPlane = 1400f;
            _camera.depthTextureMode = DepthTextureMode.None;
            _camera.useOcclusionCulling = false;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.depth = -99f;
        }

        _minimapRt ??= CreateRt("SeaChart_Minimap_RT", MinimapResolution, MinimapResolution);
        _modalRt ??= CreateRt("SeaChart_Modal_RT", _modalRtWidth, _modalRtHeight);
        ResolveLayerMask();
    }

    public void RenderMinimapIfDue(
        Vector3 focusWorldPos,
        float yawDegrees,
        float pitchDegrees,
        float orthoHalfExtentMeters,
        int refreshHz,
        bool forceImmediate = false)
    {
        EnsureInitialized();
        if (_camera == null || _minimapRt == null)
        {
            return;
        }

        float now = Time.unscaledTime;
        if (!forceImmediate && now < _nextMinimapRenderTime)
        {
            return;
        }

        _nextMinimapRenderTime = now + (1f / Math.Clamp(refreshHz, 6, 30));
        _camera.ResetAspect();
        float safeOrtho = Mathf.Max(22f, orthoHalfExtentMeters);
        RenderInternal(_minimapRt, focusWorldPos, yawDegrees, pitchDegrees, safeOrtho);
    }

    public void RenderModalIfDue(
        Vector3 focusWorldPos,
        float yawDegrees,
        float pitchDegrees,
        float orthoHalfExtentMeters,
        float viewportWidth,
        float viewportHeight,
        int refreshHz,
        bool forceImmediate = false)
    {
        EnsureInitialized();
        if (_camera == null)
        {
            return;
        }

        float now = Time.unscaledTime;
        if (!forceImmediate && now < _nextModalRenderTime)
        {
            return;
        }

        _nextModalRenderTime = now + (1f / Math.Clamp(refreshHz, 6, 30));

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

        _camera.aspect = camAspect;
        RenderInternal(_modalRt, focusWorldPos, yawDegrees, pitchDegrees, orthoVerticalMeters);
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

    private void RenderInternal(
        RenderTexture target,
        Vector3 focusWorldPos,
        float yawDegrees,
        float pitchDegrees,
        float orthoVerticalMeters)
    {
        if (_camera == null)
        {
            return;
        }

        if (!target.IsCreated())
        {
            target.Create();
        }

        ResolveLayerMask();

        float clampedPitch = Mathf.Clamp(
            pitchDegrees,
            IsometricProjectionMath.MinPitchDegrees,
            IsometricProjectionMath.MaxPitchDegrees);
        Quaternion rot = Quaternion.Euler(clampedPitch, yawDegrees, 0f);
        Vector3 forward = rot * Vector3.forward;

        _camera.cullingMask = _renderLayerMask;
        _camera.nearClipPlane = 1.0f;
        _camera.farClipPlane = 1400f;
        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = _currentSeaColor;
        _camera.orthographicSize = Mathf.Max(16f, orthoVerticalMeters);
        _camera.transform.position = focusWorldPos - (forward * CameraBackoffMeters);
        _camera.transform.rotation = rot;
        _camera.targetTexture = target;

        // D3D11/DXVK'da derinlik ve alfa bütünlüğü için hedef dokuyu açıkça temizle + 0 gölge maliyeti
        float prevShadowDist = QualitySettings.shadowDistance;
        bool prevFog = RenderSettings.fog;
        RenderTexture? prevActive = RenderTexture.active;
        try
        {
            RenderTexture.active = target;
            GL.Clear(clearDepth: true, clearColor: true, _camera.backgroundColor);
            RenderTexture.active = prevActive;

            QualitySettings.shadowDistance = 0f;
            RenderSettings.fog = false;
            _camera.Render();
        }
        finally
        {
            RenderTexture.active = prevActive;
            QualitySettings.shadowDistance = prevShadowDist;
            RenderSettings.fog = prevFog;
            _camera.targetTexture = null;
        }
    }

    private void ResolveLayerMask()
    {
        bool groundMasksReady = (int)LayerMasks.MASK_GroundMask != 0;
        if (_maskResolvedWithGround && _renderLayerMask != 0)
        {
            return;
        }

        // Dikkat: LayerMasks.MASK_Default bitmask değil 0 indeksidir; Default katmanı (1 << 0) ile eklenir.
        int include =
            (int)LayerMasks.MASK_GroundMask |
            (int)LayerMasks.MASK_GroundMask_NonRaft |
            (int)LayerMasks.MASK_GroundMask_Raft |
            (int)LayerMasks.MASK_Block |
            (int)LayerMasks.MASK_Obstruction |
            (int)LayerMasks.MASK_Players |
            (int)LayerMasks.MASK_RemotePlayer |
            (1 << 0);

        string[] includeNames =
        {
            "Default",
            "Block",
            "Obstruction",
            "Players",
            "RemotePlayer",
            "CollideWithBlock",
        };
        for (int i = 0; i < includeNames.Length; i++)
        {
            int layer = LayerMask.NameToLayer(includeNames[i]);
            if (layer >= 0)
            {
                include |= 1 << layer;
            }
        }

        int exclude =
            (int)LayerMasks.MASK_Water |
            (int)LayerMasks.MASK_TransparentFX |
            (int)LayerMasks.MASK_Item |
            (int)LayerMasks.MASK_DroppedItem |
            (1 << 5); // UI katmanı dışla

        string[] excludeNames = { "Water", "UI", "HandCamera", "TransparentFX" };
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
    }
}
