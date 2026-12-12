using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaftSimplified.SeaChart.Runtime;

internal readonly struct RaftDeckCell
{
    public RaftDeckCell(float localX, float localZ, byte tier)
    {
        LocalX = localX;
        LocalZ = localZ;
        Tier = tier; // 0: temel/zemin, 1: üst kat / duvar / makine
    }

    public float LocalX { get; }
    public float LocalZ { get; }
    public byte Tier { get; }
}

/// <summary>
/// <c>BlockCreator.PlaceBlockCallStackAlways</c> ve <c>RemoveBlockCallStackAlways</c> olaylarıyla
/// yalnızca blok eklendiğinde/kırıldığında yeniden taranan <c>0 B/frame</c> sal kat planı önbelleği.
/// </summary>
internal sealed class RaftFootprintScanner
{
    private const int MaxDrawnCells = 256;

    private readonly List<RaftDeckCell> _cells = new(256);
    private bool _dirty = true;
    private float _minRefreshAllowedAt;
    private Vector3 _cachedBoundsCenter;

    public IReadOnlyList<RaftDeckCell> Cells => _cells;
    public int Version { get; private set; }

    public void MarkDirty()
    {
        _dirty = true;
    }

    public void Reset()
    {
        _cells.Clear();
        _dirty = true;
        _minRefreshAllowedAt = 0f;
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

            int stride = blocks.Count > MaxDrawnCells ? Math.Max(1, blocks.Count / MaxDrawnCells) : 1;
            float baseY = raftRoot.position.y;
            for (int i = 0; i < blocks.Count; i += stride)
            {
                Block b = blocks[i];
                if ((object?)b == null || b == null)
                {
                    continue;
                }

                Vector3 local = raftRoot.InverseTransformPoint(b.transform.position);
                byte tier = (b.transform.position.y - baseY) > 1.2f ? (byte)1 : (byte)0;
                _cells.Add(new RaftDeckCell(local.x, local.z, tier));
            }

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
