using System;
using System.Collections.Generic;
using RaftSimplified.SeaChart.Core;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

/// <summary>
/// <c>BlockCreator.CreateBlock</c> ve <c>RemoveBlock</c> olaylarıyla yalnızca blok
/// eklendiğinde/kırıldığında yeniden taranan, rastgele stride yerine sıfır tahsisli uzamsal
/// ızgara gruplamasıyla 0..4 kat yüksekliği ve istasyon ipuçlarını koruyan sal kat planı önbelleği.
/// </summary>
internal sealed class RaftFootprintScanner
{
    private const int MaxDrawnCells = RaftElevationGridMath.DefaultMaxCells;

    private readonly List<RaftBlockSample> _scratchSamples = new(512);
    private readonly Dictionary<long, int> _scratchCellIndex = new(MaxDrawnCells);
    private readonly List<RaftDeckCell> _cells = new(MaxDrawnCells);
    private bool _dirty = true;
    private float _minRefreshAllowedAt;
    private float _cachedCellSizeMeters = RaftElevationGridMath.DefaultBaseCellMeters;
    private Vector3 _cachedBoundsCenter;

    public IReadOnlyList<RaftDeckCell> Cells => _cells;
    public float CellSizeMeters => _cachedCellSizeMeters;
    public int Version { get; private set; }

    public void MarkDirty()
    {
        _dirty = true;
    }

    public void Reset()
    {
        _scratchSamples.Clear();
        _scratchCellIndex.Clear();
        _cells.Clear();
        _dirty = true;
        _minRefreshAllowedAt = 0f;
        _cachedCellSizeMeters = RaftElevationGridMath.DefaultBaseCellMeters;
        Version++;
    }

    public void RefreshIfDirty()
    {
        if (!_dirty || Time.unscaledTime < _minRefreshAllowedAt)
        {
            return;
        }

        _dirty = false;
        _minRefreshAllowedAt = Time.unscaledTime + 0.35f;
        _scratchSamples.Clear();
        _cells.Clear();

        try
        {
            Raft? raft = ComponentManager<Raft>.Value;
            Transform? raftRoot = raft != null ? raft.transform : SingletonGeneric<GameManager>.Singleton?.raftTransform;
            if (raftRoot == null)
            {
                return;
            }

            List<Block>? blocks = BlockCreator.GetPlacedBlocks();
            if (blocks == null || blocks.Count == 0)
            {
                return;
            }

            for (int i = 0; i < blocks.Count; i++)
            {
                Block b = blocks[i];
                if ((object?)b == null || b == null)
                {
                    continue;
                }

                Vector3 local = raftRoot.InverseTransformPoint(b.transform.position);
                string? uniqueName = b.buildableItem != null ? b.buildableItem.UniqueName : null;
                RaftStationHint station = RaftElevationGridMath.ClassifyBuildableName(uniqueName);
                _scratchSamples.Add(new RaftBlockSample(local.x, local.y, local.z, station));
            }

            _cachedCellSizeMeters = RaftElevationGridMath.BinBlocksToGrid(
                _scratchSamples,
                _cells,
                _scratchCellIndex,
                maxCells: MaxDrawnCells,
                baseCellMeters: RaftElevationGridMath.DefaultBaseCellMeters);

            RaftBounds? bounds = ComponentManager<RaftBounds>.Value;
            if (bounds != null && bounds.WalkableBlocksCount > 0)
            {
                _cachedBoundsCenter = bounds.Center;
            }
            else
            {
                _cachedBoundsCenter = raftRoot.position;
            }

            Version++;
        }
        catch (Exception ex)
        {
            Plugin.Log?.LogDebug($"Sal kat planı taranırken uyarı: {ex.Message}");
        }
    }

    public Vector3 GetCachedRaftCenterOrTransform()
    {
        RaftBounds? bounds = ComponentManager<RaftBounds>.Value;
        if (bounds != null && bounds.WalkableBlocksCount > 0)
        {
            return bounds.Center;
        }

        Raft? raft = ComponentManager<Raft>.Value;
        if (raft != null)
        {
            return raft.transform.position;
        }

        return _cachedBoundsCenter;
    }
}
