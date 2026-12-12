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

        Landmark? owningLandmark = start.GetComponentInParent<Landmark>();
        Transform? stopParent = owningLandmark != null ? owningLandmark.transform : null;

        // Ada kökünün kendisine veya korunan sınıra çarpıldıysa doğrudan kendisini döndür (sınıflandırıcı reddeder)
        if (start == stopParent || IsProtectedBoundaryTransform(start))
        {
            return start;
        }

        // 1. LODGroup kökü varsa (Landmark sınırının altında kalmak şartıyla!) en doğal prefab kökü odur
        int maxAllowedRenderers = (Plugin.Settings != null && Plugin.Settings.CachedAllowLargeStructures) ? 80 : 36;
        LODGroup? lodGroup = FindNearestLodGroupBelow(start, stopParent);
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

        for (int step = 0; step < 2 && currentRenderers == 0; step++)
        {
            Transform? parent = current.parent;
            if (parent == null || parent == stopParent || parent.GetComponent<Landmark>() != null || IsProtectedBoundaryTransform(parent))
            {
                break;
            }

            RendererScratch.Clear();
            parent.GetComponentsInChildren(true, RendererScratch);
            int parentRenderers = CountValidMeshRenderers(RendererScratch);
            RendererScratch.Clear();

            if (parentRenderers > 24)
            {
                break;
            }

            current = parent;
            currentRenderers = parentRenderers;
        }

        return current;
    }

    private static LODGroup? FindNearestLodGroupBelow(Transform start, Transform? stopExclusive)
    {
        Transform? curr = start;
        while (curr != null && curr != stopExclusive)
        {
            if (curr.GetComponent<Landmark>() != null)
            {
                break;
            }

            LODGroup? lod = curr.GetComponent<LODGroup>();
            if (lod != null)
            {
                return lod;
            }

            curr = curr.parent;
        }

        return null;
    }

    public static TargetInspectionSnapshot BuildSnapshot(Transform propRoot, Collider? hitCollider)
    {
        GameObject go = propRoot.gameObject;
        Transform? parent = propRoot.parent;
        Transform root = propRoot.root;

        Landmark? owningLandmark = propRoot.GetComponentInParent<Landmark>();
        Transform? landmarkRoot = owningLandmark != null ? owningLandmark.transform : null;

        InspectBoundedHierarchyCategories(
            propRoot,
            landmarkRoot,
            out bool hasRaftOrBlock,
            out bool hasPlayerOrAi,
            out bool hasVehicle,
            out bool hasStoryOrQuest,
            out bool hasVanillaHarvestOrLoot,
            out bool hasCameraLightOrUi,
            out bool hasTerrain);

        // Landmark kökünün kendisi ASLA kırılamaz; ancak altındaki dekoratif çocuklar serbesttir.
        if (propRoot == landmarkRoot || propRoot.GetComponent<Landmark>() != null)
        {
            hasTerrain = true;
        }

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
            Bounds rb = r.bounds;
            if (r.enabled && (rb.size.x > 0.001f || rb.size.y > 0.001f || rb.size.z > 0.001f))
            {
                if (!hasBounds)
                {
                    combinedBounds = rb;
                    hasBounds = true;
                }
                else
                {
                    combinedBounds.Encapsulate(rb);
                }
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

        if (!hasBounds)
        {
            if (hitCollider != null && hitCollider.bounds.size.sqrMagnitude > 0.0001f)
            {
                combinedBounds = hitCollider.bounds;
                hasBounds = true;
            }
            else
            {
                for (int i = 0; i < ColliderScratch.Count; i++)
                {
                    Collider col = ColliderScratch[i];
                    if (col != null && col.enabled && !col.isTrigger && col.bounds.size.sqrMagnitude > 0.0001f)
                    {
                        combinedBounds = col.bounds;
                        hasBounds = true;
                        break;
                    }
                }
            }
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
            HitColliderTag = hitCollider != null ? SafeGetTag(hitCollider.gameObject) : string.Empty,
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

    private static void InspectBoundedHierarchyCategories(
        Transform propRoot,
        Transform? stopExclusiveLandmark,
        out bool hasRaftOrBlock,
        out bool hasPlayerOrAi,
        out bool hasVehicle,
        out bool hasStoryOrQuest,
        out bool hasVanillaHarvestOrLoot,
        out bool hasCameraLightOrUi,
        out bool hasTerrain)
    {
        hasRaftOrBlock = false;
        hasPlayerOrAi = false;
        hasVehicle = false;
        hasStoryOrQuest = false;
        hasVanillaHarvestOrLoot = false;
        hasCameraLightOrUi = false;
        hasTerrain = false;

        GameManager? gm = SingletonGeneric<GameManager>.Singleton;
        if (gm != null)
        {
            if (gm.lockedPivot != null && (propRoot == gm.lockedPivot || propRoot.IsChildOf(gm.lockedPivot)))
            {
                hasRaftOrBlock = true;
            }

            if (gm.raftFollowParent != null && (propRoot == gm.raftFollowParent || propRoot.IsChildOf(gm.raftFollowParent)))
            {
                hasRaftOrBlock = true;
            }
        }

        Raft? raft = ComponentManager<Raft>.Value;
        if (raft != null && (propRoot == raft.transform || propRoot.IsChildOf(raft.transform)))
        {
            hasRaftOrBlock = true;
        }

        // 1. Hedefin kendi alt ağacındaki bileşenleri tek geçişte tara
        ComponentScratch.Clear();
        propRoot.GetComponentsInChildren(true, ComponentScratch);
        ScanComponentsForCategories(
            ComponentScratch,
            ref hasRaftOrBlock,
            ref hasPlayerOrAi,
            ref hasVehicle,
            ref hasStoryOrQuest,
            ref hasVanillaHarvestOrLoot,
            ref hasCameraLightOrUi,
            ref hasTerrain);

        // 2. Ata düğümleri tek geçişte tara — AMA Landmark kökünde KESİN OLARAK dur!
        // Raft'ın tüm Landmark kökleri üzerinde PickupItem_Networked, ValidTerrainPointGenerator ve
        // batık sallarda RaftLandmark bulunur; bunların ada içi çocuklara sızmasını engelliyoruz.
        Transform? curr = propRoot.parent;
        int depth = 0;
        while (curr != null && depth < 16)
        {
            if (curr == stopExclusiveLandmark || curr.GetComponent<Landmark>() != null)
            {
                break;
            }

            if (HarvestSafetyClassifier.IsProtectedUnityTag(SafeGetTag(curr.gameObject)))
            {
                hasStoryOrQuest = true;
            }

            ComponentScratch.Clear();
            curr.GetComponents(ComponentScratch);
            ScanComponentsForCategories(
                ComponentScratch,
                ref hasRaftOrBlock,
                ref hasPlayerOrAi,
                ref hasVehicle,
                ref hasStoryOrQuest,
                ref hasVanillaHarvestOrLoot,
                ref hasCameraLightOrUi,
                ref hasTerrain);

            curr = curr.parent;
            depth++;
        }

        ComponentScratch.Clear();
    }

    private static void ScanComponentsForCategories(
        List<Component> components,
        ref bool hasRaftOrBlock,
        ref bool hasPlayerOrAi,
        ref bool hasVehicle,
        ref bool hasStoryOrQuest,
        ref bool hasVanillaHarvestOrLoot,
        ref bool hasCameraLightOrUi,
        ref bool hasTerrain)
    {
        for (int i = 0; i < components.Count; i++)
        {
            Component c = components[i];
            if (c == null || c is Transform || c is MeshFilter || c is MeshRenderer || c is Collider)
            {
                if (c is TerrainCollider)
                {
                    hasTerrain = true;
                }

                continue;
            }

            switch (c)
            {
                case Terrain:
                case ValidTerrainPointGenerator:
                    hasTerrain = true;
                    break;

                case Raft:
                case BlockCollisionConsolidator:
                case Plant:
                case Cropplot:
                case Storage_Small:
                case CookingStand:
                case ItemCollector:
                case Anchor_Stationary:
                case Reciever:
                case MotorWheel:
                case SteeringWheel:
                case Sail:
                case ZiplineBase:
                case Block:
                    hasRaftOrBlock = true;
                    break;

                case Network_Player:
                case PersonController:
                case AI_NetworkBehaviour:
                case Network_Entity:
                case Network_Entity_Redirect:
                case NPC_Model:
                    hasPlayerOrAi = true;
                    break;

                // NOT: RaftLandmark terk edilmiş enkaz sallarının Landmark kökünde bulunur; araç olarak engellenmez.
                case Snowmobile:
                case SnowmobileShed:
                case Elevator:
                case ElevatorFloor:
                case MeshPath_Zipline:
                case ZiplinePlayer:
                    hasVehicle = true;
                    break;

                case QuestInteractable:
                case QuestEventBase:
                case QuestItemPickup:
                case QuestListener:
                case NoteBookNote:
                case NoteBookNotePickup:
                case NoteBook_QuestItem:
                case Pickup_Specific_Blueprint:
                case Pickup_Specific_CookingTableRecipe:
                case Pickup_Specific_MysteryPackage:
                case BlueprintComponent:
                case CharacterUnlock:
                case Keypad:
                case ClawChallenge:
                case ClawChallengeConsole:
                case ClawChallengeLiftableObject:
                case GeneratorChallenge:
                case TapeChallenge:
                case ComputerChallenge:
                case CoolingChallenge:
                case Electricity_Challenge:
                case Fight_Challenge_Selene:
                case Reactor_Challenge_Selene:
                case StarChallenge:
                case WaterChallenge:
                case WaterpumpChallenge:
                case Challenge_Pipe:
                case LaserChallenge_ReflectiveRaycast:
                case LaserChallenge_Target:
                case Puzzle_ConnectionPoint:
                case Puzzle_Connector:
                case TangaroaCockpitLaunch:
                case TangaroaBayDoor:
                case TradingPost:
                case VendingMachine:
                case LandmarkCaveEntrance:
                case InteractableButton:
                case RaycastInteractable:
                case RaycastInteractable_Redirect:
                case LandmarkItem:
                    hasStoryOrQuest = true;
                    break;

                case HarvestableTree:
                case PickupItem:
                case PickupChanneling:
                case TreasurePoint:
                case Container:
                case LandmarkEntitySpawner:
                    hasVanillaHarvestOrLoot = true;
                    break;

                case Camera:
                case Light:
                case Canvas:
                case Buoyancy:
                case WaterInteractive:
                case StaticWaterInteraction:
                    hasCameraLightOrUi = true;
                    break;
            }
        }
    }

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
