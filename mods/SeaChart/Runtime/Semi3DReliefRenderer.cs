using System;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// <c>camera.enabled = false</c> disipliniyle çalışan, yalnızca belirlenen aralıkta (15 Hz)
/// manuel <see cref="Camera.Render"/> tetikleyen yarı-3D izometrik kabartma motoru.
/// Su, gölge ve UI katmanlarını dışlayıp yalnızca adaları, çok katlı 3D sal yapısını ve oyuncuları çizer.
/// </summary>
internal sealed class Semi3DReliefRenderer
{
    private const int MinimapResolution = 256;
    private const int ModalResolution = 512;

    private Camera? _camera;
    private RenderTexture? _minimapRt;
    private RenderTexture? _modalRt;
    private int _renderLayerMask;
    private bool _maskResolved;
    private float _nextMinimapRenderTime;
    private float _nextModalRenderTime;

    public RenderTexture? MinimapTexture => _minimapRt;
    public RenderTexture? ModalTexture => _modalRt;

    public void EnsureInitialized()
    {
        if (_camera != null && _minimapRt != null && _modalRt != null)
        {
            return;
        }

        if (_camera == null)
        {
            var camGo = new GameObject("RaftSimplified_SeaChart_ReliefCamera")
            {
                hideFlags = HideFlags.HideAndDontSave,
            };
            UnityEngine.Object.DontDestroyOnLoad(camGo);

            _camera = camGo.AddComponent<Camera>();
            _camera.enabled = false; // ASLA her kare render etmez; yalnızca zamanlayıcı ile manuel Render()
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(0.11f, 0.25f, 0.30f, 1.0f); // Derin deniz kartografik arduvaz-teal
            _camera.nearClipPlane = -380f;
            _camera.farClipPlane = 580f;
            _camera.useOcclusionCulling = false;
            _camera.allowHDR = false;
            _camera.allowMSAA = false;
            _camera.depth = -99f;
        }

        _minimapRt ??= CreateRt("SeaChart_Minimap_RT", MinimapResolution);
        _modalRt ??= CreateRt("SeaChart_Modal_RT", ModalResolution);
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
        RenderInternal(_minimapRt, focusWorldPos, yawDegrees, pitchDegrees, orthoHalfExtentMeters);
    }

    public void RenderModalIfDue(
        Vector3 focusWorldPos,
        float yawDegrees,
        float pitchDegrees,
        float orthoHalfExtentMeters,
        int refreshHz,
        bool forceImmediate = false)
    {
        EnsureInitialized();
        if (_camera == null || _modalRt == null)
        {
            return;
        }

        float now = Time.unscaledTime;
        if (!forceImmediate && now < _nextModalRenderTime)
        {
            return;
        }

        _nextModalRenderTime = now + (1f / Math.Clamp(refreshHz, 6, 30));
        RenderInternal(_modalRt, focusWorldPos, yawDegrees, pitchDegrees, orthoHalfExtentMeters);
    }

    private void RenderInternal(
        RenderTexture target,
        Vector3 focusWorldPos,
        float yawDegrees,
        float pitchDegrees,
        float orthoHalfExtentMeters)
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

        float clampedPitch = Mathf.Clamp(pitchDegrees, 35f, 88f);
        Quaternion rot = Quaternion.Euler(clampedPitch, yawDegrees, 0f);
        Vector3 forward = rot * Vector3.forward;

        _camera.cullingMask = _renderLayerMask;
        _camera.orthographicSize = Mathf.Max(22f, orthoHalfExtentMeters);
        _camera.transform.position = focusWorldPos - (forward * 140f);
        _camera.transform.rotation = rot;
        _camera.targetTexture = target;

        // Gölge hesaplamasını kapatarak 0 gölge maliyetiyle hızlı ve okunaklı kartografik kabartma elde et
        float prevShadowDist = QualitySettings.shadowDistance;
        bool prevFog = RenderSettings.fog;
        try
        {
            QualitySettings.shadowDistance = 0f;
            RenderSettings.fog = false;
            _camera.Render();
        }
        finally
        {
            QualitySettings.shadowDistance = prevShadowDist;
            RenderSettings.fog = prevFog;
            _camera.targetTexture = null;
        }
    }

    private void ResolveLayerMask()
    {
        if (_maskResolved && _renderLayerMask != 0)
        {
            return;
        }

        int include = 0;
        int defLayer = LayerMask.NameToLayer("Default");
        int blockLayer = LayerMask.NameToLayer("Block");
        int obsLayer = LayerMask.NameToLayer("Obstruction");
        int playersLayer = LayerMask.NameToLayer("Players");
        int remoteLayer = LayerMask.NameToLayer("RemotePlayer");
        int domesticLayer = LayerMask.NameToLayer("CollideWithBlock");

        if (defLayer >= 0) include |= 1 << defLayer;
        if (blockLayer >= 0) include |= 1 << blockLayer;
        if (obsLayer >= 0) include |= 1 << obsLayer;
        if (playersLayer >= 0) include |= 1 << playersLayer;
        if (remoteLayer >= 0) include |= 1 << remoteLayer;
        if (domesticLayer >= 0) include |= 1 << domesticLayer;

        include |= (int)LayerMasks.MASK_Block |
                   (int)LayerMasks.MASK_Obstruction |
                   (int)LayerMasks.MASK_Players |
                   (int)LayerMasks.MASK_RemotePlayer;

        int exclude = (int)LayerMasks.MASK_Water |
                      (int)LayerMasks.MASK_TransparentFX |
                      (int)LayerMasks.MASK_Item |
                      (int)LayerMasks.MASK_DroppedItem |
                      (1 << 5); // UI katmanı hariç

        int waterLayer = LayerMask.NameToLayer("Water");
        if (waterLayer >= 0) exclude |= 1 << waterLayer;

        int handCamLayer = LayerMask.NameToLayer("HandCamera");
        if (handCamLayer >= 0) exclude |= 1 << handCamLayer;

        _renderLayerMask = include & ~exclude;
        if (_renderLayerMask == 0)
        {
            _renderLayerMask = ~exclude;
        }

        _maskResolved = true;
    }

    private static RenderTexture CreateRt(string name, int size)
    {
        var rt = new RenderTexture(size, size, 16, RenderTextureFormat.ARGB32)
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

        _maskResolved = false;
    }
}
