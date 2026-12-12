using System;
using System.Collections.Generic;
using System.Text;
using RaftSimplified.HarvestEverything.Core;
using UltimateWater;
using UnityEngine;

namespace RaftSimplified.HarvestEverything.Runtime;

/// <summary>
/// Raycast ile vurulan bir Collider'dan mantıksal dekoratif nesne kökünü (prop root) bulur
/// ve sıfır sahne taramasıyla yalnızca hedef nesne üzerinde inceleme kesiti (TargetInspectionSnapshot) üretir.
/// </summary>
internal static class TargetHierarchyResolver
{
    private const int MaxColliderRootCacheSize = 2048;

    private static readonly Dictionary<int, Transform?> ColliderToRootCache = new(256);
    private static readonly Queue<int> ColliderCacheOrder = new(256);

    private static readonly List<Renderer> RendererScratch = new(32);
    private static readonly List<Collider> ColliderScratch = new(16);
    private static readonly List<Component> ComponentScratch = new(32);
    private static readonly List<string> ComponentNamesScratch = new(24);
    private static readonly StringBuilder PathBuilder = new(160);

    public static void ClearCache()
    {
        ColliderToRootCache.Clear();
        ColliderCacheOrder.Clear();
        RendererScratch.Clear();
        ColliderScratch.Clear();
        ComponentScratch.Clear();
        ComponentNamesScratch.Clear();
    }

    public static Transform? ResolvePropRoot(Collider? hitCollider)
    {
        if (hitCollider == null)
        {
            return null;
        }

        int colliderId = hitCollider.GetInstanceID();
        if (ColliderToRootCache.TryGetValue(colliderId, out Transform? cachedRoot))
        {
            if (cachedRoot != null)
            {
                return cachedRoot;
            }

            ColliderToRootCache.Remove(colliderId);
        }

        Transform? resolved = ComputePropRoot(hitCollider.transform);
        CacheColliderRoot(colliderId, resolved);
        return resolved;
    }

    private static Transform? ComputePropRoot(Transform? start)
    {
        if (start == null)
        {
            return null;
        }

        // Eğer oyuncu salı, canlı varlık veya Terrain ise hemen kendisini döndür (sınıflandırıcı anında reddedecek)
        if (IsProtectedBoundaryTransform(start))
        {
            return start;
        }

        Landmark? owningLandmark = start.GetComponentInParent<Landmark>();
        Transform? stopParent = owningLandmark != null ? owningLandmark.transform : null;

        // 1. LODGroup kökü varsa ve tüm orman/bina konteyneri değilse en doğal prefab kökü odur
        int maxAllowedRenderers = (Plugin.Settings != null && Plugin.Settings.AllowLargeStructures.Value) ? 80 : 36;
        LODGroup? lodGroup = start.GetComponentInParent<LODGroup>();
        if (lodGroup != null &&
            lodGroup.transform != stopParent &&
            !IsProtectedBoundaryTransform(lodGroup.transform))
        {
            RendererScratch.Clear();
            lodGroup.transform.GetComponentsInChildren(true, RendererScratch);
            int meshCount = CountValidMeshRenderers(RendererScratch);
            RendererScratch.Clear();
            if (meshCount > 0 && meshCount <= maxAllowedRenderers)
            {
                return lodGroup.transform;
            }
        }

        // 2. Çarpıştırıcı alt düğümdeyse (örn. "Collider" veya "Model"), makul üst prefab düğümüne çık
        Transform current = start;
        RendererScratch.Clear();
        current.GetComponentsInChildren(true, RendererScratch);
        int currentRenderers = CountValidMeshRenderers(RendererScratch);
        RendererScratch.Clear();

        if (currentRenderers == 0 && current.parent != null && current.parent != stopParent && !IsProtectedBoundaryTransform(current.parent))
        {
            RendererScratch.Clear();
            current.parent.GetComponentsInChildren(true, RendererScratch);
            int parentRenderers = CountValidMeshRenderers(RendererScratch);
            RendererScratch.Clear();

            if (parentRenderers > 0 && parentRenderers <= 24)
            {
                current = current.parent;
            }
        }

        return current;
    }

    public static TargetInspectionSnapshot BuildSnapshot(Transform propRoot, Collider? hitCollider)
    {
        GameObject go = propRoot.gameObject;
        Transform? parent = propRoot.parent;
        Transform root = propRoot.root;

        bool hasRaftOrBlock = HasRaftOrBlockAncestryOrChildren(propRoot);
        bool hasPlayerOrAi = HasPlayerOrAiAncestryOrChildren(propRoot);
        bool hasVehicle = HasVehicleAncestryOrChildren(propRoot);
        bool hasStoryOrQuest = HasStoryOrQuestAncestryOrChildren(propRoot);
        bool hasVanillaHarvestOrLoot = HasVanillaInteractiveAncestryOrChildren(propRoot);
        bool hasCameraLightOrUi = HasSystemAncestryOrChildren(propRoot);
        bool hasTerrain = propRoot.GetComponent<Terrain>() != null ||
                          propRoot.GetComponent<TerrainCollider>() != null ||
                          propRoot.GetComponentInParent<Terrain>() != null ||
                          propRoot.GetComponentInParent<TerrainCollider>() != null ||
                          propRoot.GetComponentInParent<ValidTerrainPointGenerator>() != null;

        // Çarpıştırıcı durumu
        ColliderScratch.Clear();
        propRoot.GetComponentsInChildren(true, ColliderScratch);
        bool hasSolidCollider = hitCollider != null && !hitCollider.isTrigger;
        bool hasAnyTrigger = hitCollider != null && hitCollider.isTrigger;

        for (int i = 0; i < ColliderScratch.Count; i++)
        {
            Collider col = ColliderScratch[i];
            if (col == null || !col.enabled)
            {
                continue;
            }

            if (col.isTrigger)
            {
                hasAnyTrigger = true;
            }
            else
            {
                hasSolidCollider = true;
            }
        }

        // Görünür mesh renderer'lar, mesh/materyal/shader kimliği ve birleşik Bounds
        RendererScratch.Clear();
        propRoot.GetComponentsInChildren(true, RendererScratch);

        int validRendererCount = 0;
        bool hasBounds = false;
        Bounds combinedBounds = default;
        string meshName = string.Empty;
        string materialName = string.Empty;
        string shaderName = string.Empty;

        for (int i = 0; i < RendererScratch.Count; i++)
        {
            Renderer r = RendererScratch[i];
            if (r == null || r is ParticleSystemRenderer)
            {
                continue;
            }

            validRendererCount++;
            if (!hasBounds)
            {
                combinedBounds = r.bounds;
                hasBounds = true;
            }
            else
            {
                combinedBounds.Encapsulate(r.bounds);
            }

            if (meshName.Length == 0)
            {
                if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
                {
                    meshName = smr.sharedMesh.name ?? string.Empty;
                }
                else
                {
                    MeshFilter? mf = r.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        meshName = mf.sharedMesh.name ?? string.Empty;
                    }
                }
            }

            if (materialName.Length == 0)
            {
                Material? sharedMat = r.sharedMaterial;
                if (sharedMat != null)
                {
                    materialName = sharedMat.name ?? string.Empty;
                    if (sharedMat.shader != null)
                    {
                        shaderName = sharedMat.shader.name ?? string.Empty;
                    }
                }
            }
        }

        if (!hasBounds && hitCollider != null)
        {
            combinedBounds = hitCollider.bounds;
            hasBounds = true;
        }

        ColliderScratch.Clear();
        RendererScratch.Clear();

        string[] componentNames = CollectComponentTypeNames(propRoot);
        string hierarchyPath = BuildCompactHierarchyPath(propRoot);
        int layer = go.layer;
        string layerName = LayerMask.LayerToName(layer) ?? string.Empty;

        return new TargetInspectionSnapshot
        {
            TargetInstanceId = propRoot.GetInstanceID(),
            ObjectName = go.name ?? string.Empty,
            ParentName = parent != null ? (parent.name ?? string.Empty) : string.Empty,
            RootName = root != null ? (root.name ?? string.Empty) : string.Empty,
            HierarchyPath = hierarchyPath,
            Tag = SafeGetTag(go),
            LayerName = layerName,
            Layer = layer,
            MeshName = meshName,
            MaterialName = materialName,
            ShaderName = shaderName,
            IsActiveInHierarchy = go.activeInHierarchy,
            HasSolidCollider = hasSolidCollider,
            IsTriggerOnly = !hasSolidCollider && hasAnyTrigger,
            HasRenderer = validRendererCount > 0,
            RendererCount = validRendererCount,
            HasRaftOrBlockInHierarchy = hasRaftOrBlock,
            HasPlayerOrAiInHierarchy = hasPlayerOrAi,
            HasVehicleInHierarchy = hasVehicle,
            HasStoryOrQuestInHierarchy = hasStoryOrQuest,
            HasVanillaHarvestOrLootInHierarchy = hasVanillaHarvestOrLoot,
            HasCameraLightOrUiInHierarchy = hasCameraLightOrUi,
            HasTerrainComponent = hasTerrain,
            BoundsSizeX = hasBounds ? combinedBounds.size.x : 0f,
            BoundsSizeY = hasBounds ? combinedBounds.size.y : 0f,
            BoundsSizeZ = hasBounds ? combinedBounds.size.z : 0f,
            ComponentTypeNames = componentNames,
        };
    }

    public static bool HasStaticBatchedRenderer(Transform propRoot)
    {
        if (propRoot == null || propRoot.gameObject.isStatic)
        {
            return true;
        }

        RendererScratch.Clear();
        propRoot.GetComponentsInChildren(true, RendererScratch);
        bool staticBatched = false;
        for (int i = 0; i < RendererScratch.Count; i++)
        {
            Renderer r = RendererScratch[i];
            if (r != null && r.isPartOfStaticBatch)
            {
                staticBatched = true;
                break;
            }
        }

        RendererScratch.Clear();
        return staticBatched;
    }

    private static bool IsProtectedBoundaryTransform(Transform t)
    {
        GameManager? gm = SingletonGeneric<GameManager>.Singleton;
        if (gm != null)
        {
            if (gm.lockedPivot != null && (t == gm.lockedPivot || t.IsChildOf(gm.lockedPivot)))
            {
                return true;
            }

            if (gm.raftFollowParent != null && (t == gm.raftFollowParent || t.IsChildOf(gm.raftFollowParent)))
            {
                return true;
            }
        }

        return t.GetComponent<Landmark>() != null ||
               t.GetComponent<Raft>() != null ||
               t.GetComponent<Block>() != null ||
               t.GetComponent<BlockCollisionConsolidator>() != null ||
               t.GetComponent<Terrain>() != null ||
               t.GetComponent<Network_Player>() != null ||
               t.GetComponent<AI_NetworkBehaviour>() != null;
    }

    private static bool HasRaftOrBlockAncestryOrChildren(Transform t)
    {
        GameManager? gm = SingletonGeneric<GameManager>.Singleton;
        if (gm != null)
        {
            if (gm.lockedPivot != null && (t == gm.lockedPivot || t.IsChildOf(gm.lockedPivot)))
            {
                return true;
            }

            if (gm.raftFollowParent != null && (t == gm.raftFollowParent || t.IsChildOf(gm.raftFollowParent)))
            {
                return true;
            }
        }

        Raft? raft = ComponentManager<Raft>.Value;
        if (raft != null && (t == raft.transform || t.IsChildOf(raft.transform)))
        {
            return true;
        }

        return HasInParentOrChildren<Block>(t) ||
               HasInParentOrChildren<Raft>(t) ||
               HasInParentOrChildren<BlockCollisionConsolidator>(t) ||
               HasInParentOrChildren<Plant>(t) ||
               HasInParentOrChildren<Cropplot>(t) ||
               HasInParentOrChildren<Storage_Small>(t) ||
               HasInParentOrChildren<CookingStand>(t) ||
               HasInParentOrChildren<ItemCollector>(t) ||
               HasInParentOrChildren<Anchor_Stationary>(t) ||
               HasInParentOrChildren<Reciever>(t) ||
               HasInParentOrChildren<MotorWheel>(t) ||
               HasInParentOrChildren<SteeringWheel>(t) ||
               HasInParentOrChildren<Sail>(t) ||
               HasInParentOrChildren<ZiplineBase>(t);
    }

    private static bool HasPlayerOrAiAncestryOrChildren(Transform t) =>
        HasInParentOrChildren<Network_Player>(t) ||
        HasInParentOrChildren<PersonController>(t) ||
        HasInParentOrChildren<AI_NetworkBehaviour>(t) ||
        HasInParentOrChildren<Network_Entity>(t) ||
        HasInParentOrChildren<Network_Entity_Redirect>(t) ||
        HasInParentOrChildren<NPC_Model>(t);

    private static bool HasVehicleAncestryOrChildren(Transform t) =>
        HasInParentOrChildren<Snowmobile>(t) ||
        HasInParentOrChildren<SnowmobileShed>(t) ||
        HasInParentOrChildren<Elevator>(t) ||
        HasInParentOrChildren<ElevatorFloor>(t) ||
        HasInParentOrChildren<MeshPath_Zipline>(t) ||
        HasInParentOrChildren<ZiplinePlayer>(t) ||
        HasInParentOrChildren<RaftLandmark>(t);

    private static bool HasStoryOrQuestAncestryOrChildren(Transform t) =>
        HasInParentOrChildren<QuestEventBase>(t) ||
        HasInParentOrChildren<QuestInteractable>(t) ||
        HasInParentOrChildren<QuestItemPickup>(t) ||
        HasInParentOrChildren<QuestListener>(t) ||
        HasInParentOrChildren<NoteBookNote>(t) ||
        HasInParentOrChildren<NoteBookNotePickup>(t) ||
        HasInParentOrChildren<NoteBook_QuestItem>(t) ||
        HasInParentOrChildren<Pickup_Specific_Blueprint>(t) ||
        HasInParentOrChildren<Pickup_Specific_CookingTableRecipe>(t) ||
        HasInParentOrChildren<Pickup_Specific_MysteryPackage>(t) ||
        HasInParentOrChildren<BlueprintComponent>(t) ||
        HasInParentOrChildren<CharacterUnlock>(t) ||
        HasInParentOrChildren<Keypad>(t) ||
        HasInParentOrChildren<ClawChallenge>(t) ||
        HasInParentOrChildren<ClawChallengeConsole>(t) ||
        HasInParentOrChildren<ClawChallengeLiftableObject>(t) ||
        HasInParentOrChildren<GeneratorChallenge>(t) ||
        HasInParentOrChildren<TapeChallenge>(t) ||
        HasInParentOrChildren<ComputerChallenge>(t) ||
        HasInParentOrChildren<CoolingChallenge>(t) ||
        HasInParentOrChildren<Electricity_Challenge>(t) ||
        HasInParentOrChildren<Fight_Challenge_Selene>(t) ||
        HasInParentOrChildren<Reactor_Challenge_Selene>(t) ||
        HasInParentOrChildren<StarChallenge>(t) ||
        HasInParentOrChildren<WaterChallenge>(t) ||
        HasInParentOrChildren<WaterpumpChallenge>(t) ||
        HasInParentOrChildren<Challenge_Pipe>(t) ||
        HasInParentOrChildren<LaserChallenge_ReflectiveRaycast>(t) ||
        HasInParentOrChildren<LaserChallenge_Target>(t) ||
        HasInParentOrChildren<Puzzle_ConnectionPoint>(t) ||
        HasInParentOrChildren<Puzzle_Connector>(t) ||
        HasInParentOrChildren<TangaroaCockpitLaunch>(t) ||
        HasInParentOrChildren<TangaroaBayDoor>(t) ||
        HasInParentOrChildren<TradingPost>(t) ||
        HasInParentOrChildren<VendingMachine>(t) ||
        HasInParentOrChildren<LandmarkCaveEntrance>(t) ||
        HasInParentOrChildren<InteractableButton>(t) ||
        HasInParentOrChildren<RaycastInteractable>(t) ||
        HasInParentOrChildren<RaycastInteractable_Redirect>(t) ||
        HasInParentOrChildren<LandmarkItem>(t);

    private static bool HasVanillaInteractiveAncestryOrChildren(Transform t) =>
        HasInParentOrChildren<HarvestableTree>(t) ||
        HasInParentOrChildren<PickupItem>(t) ||
        HasInParentOrChildren<PickupChanneling>(t) ||
        HasInParentOrChildren<TreasurePoint>(t) ||
        HasInParentOrChildren<Container>(t) ||
        HasInParentOrChildren<LandmarkEntitySpawner>(t);

    private static bool HasSystemAncestryOrChildren(Transform t) =>
        HasInParentOrChildren<Camera>(t) ||
        HasInParentOrChildren<Light>(t) ||
        HasInParentOrChildren<Canvas>(t) ||
        HasInParentOrChildren<Buoyancy>(t) ||
        HasInParentOrChildren<WaterInteractive>(t) ||
        HasInParentOrChildren<StaticWaterInteraction>(t);

    private static bool HasInParentOrChildren<T>(Transform t) where T : Component =>
        t.GetComponentInParent<T>() != null || t.GetComponentInChildren<T>(true) != null;

    private static int CountValidMeshRenderers(List<Renderer> list)
    {
        int count = 0;
        for (int i = 0; i < list.Count; i++)
        {
            Renderer r = list[i];
            if (r != null && !(r is ParticleSystemRenderer))
            {
                count++;
            }
        }

        return count;
    }

    private static string[] CollectComponentTypeNames(Transform root)
    {
        ComponentScratch.Clear();
        ComponentNamesScratch.Clear();

        root.GetComponents(ComponentScratch);
        AppendUniqueComponentNames(ComponentScratch, ComponentNamesScratch);

        ComponentScratch.Clear();
        root.GetComponentsInChildren(true, ComponentScratch);
        AppendUniqueComponentNames(ComponentScratch, ComponentNamesScratch);

        Transform? ancestor = root.parent;
        int ancestorDepth = 0;
        while (ancestor != null && ancestorDepth < 6 && ancestor.GetComponent<Landmark>() == null)
        {
            ComponentScratch.Clear();
            ancestor.GetComponents(ComponentScratch);
            AppendUniqueComponentNames(ComponentScratch, ComponentNamesScratch);
            ancestor = ancestor.parent;
            ancestorDepth++;
        }

        ComponentScratch.Clear();
        string[] result = ComponentNamesScratch.Count > 0
            ? ComponentNamesScratch.ToArray()
            : Array.Empty<string>();
        ComponentNamesScratch.Clear();
        return result;
    }

    private static void AppendUniqueComponentNames(List<Component> source, List<string> target)
    {
        for (int i = 0; i < source.Count && target.Count < 32; i++)
        {
            Component c = source[i];
            if (c == null || c is Transform || c is MeshFilter || c is MeshRenderer)
            {
                continue;
            }

            string typeName = c.GetType().Name;
            bool exists = false;
            for (int j = 0; j < target.Count; j++)
            {
                if (string.Equals(target[j], typeName, StringComparison.Ordinal))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                target.Add(typeName);
            }
        }
    }

    private static string BuildCompactHierarchyPath(Transform target)
    {
        PathBuilder.Clear();
        Transform? current = target;
        int depth = 0;
        while (current != null && depth < 5)
        {
            if (depth > 0)
            {
                PathBuilder.Insert(0, '/');
            }

            PathBuilder.Insert(0, current.name ?? string.Empty);
            if (current.GetComponent<Landmark>() != null)
            {
                break;
            }

            current = current.parent;
            depth++;
        }

        return PathBuilder.ToString();
    }

    private static string SafeGetTag(GameObject go)
    {
        try
        {
            return go.tag ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static void CacheColliderRoot(int colliderId, Transform? root)
    {
        if (ColliderToRootCache.ContainsKey(colliderId))
        {
            ColliderToRootCache[colliderId] = root;
            return;
        }

        while (ColliderToRootCache.Count >= MaxColliderRootCacheSize && ColliderCacheOrder.Count > 0)
        {
            int oldest = ColliderCacheOrder.Dequeue();
            ColliderToRootCache.Remove(oldest);
        }

        ColliderToRootCache[colliderId] = root;
        ColliderCacheOrder.Enqueue(colliderId);
    }
}
