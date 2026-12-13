using System;
using System.Collections.Generic;
using System.Text;
using RaftSimplified.HarvestEverything.Core;
using UltimateWater;
using UnityEngine;

namespace RaftSimplified.HarvestEverything.Runtime;

/// <summary>
/// Raycast ile vurulan bir Collider'dan mantıksal dekoratif nesne kökünü (prop root) bulur
/// ve sıfır sahne taramasıyla çoklu mesh, çoklu materyal ve PhysicMaterial kimliklerini
/// tek geçişte çıkarıp önbelleğe alır (ilk inceleme sonrası 0 B/frame).
/// </summary>
internal static class TargetHierarchyResolver
{
    private const int MaxColliderRootCacheSize = 2048;
    private const int MaxExtraIdentityTokens = 20;

    private static readonly Dictionary<int, Transform?> ColliderToRootCache = new(256);
    private static readonly Queue<int> ColliderCacheOrder = new(256);

    private static readonly List<Renderer> RendererScratch = new(32);
    private static readonly List<Collider> ColliderScratch = new(16);
    private static readonly List<Component> ComponentScratch = new(32);
    private static readonly List<Material> MaterialScratch = new(8);
    private static readonly List<string> ComponentNamesScratch = new(24);
    private static readonly List<string> ExtraMeshNamesScratch = new(16);
    private static readonly List<string> ExtraMaterialNamesScratch = new(16);
    private static readonly List<string> ExtraShaderNamesScratch = new(8);
    private static readonly StringBuilder PathBuilder = new(160);

    public static void ClearCache()
    {
        ColliderToRootCache.Clear();
        ColliderCacheOrder.Clear();
        RendererScratch.Clear();
        ColliderScratch.Clear();
        ComponentScratch.Clear();
        MaterialScratch.Clear();
        ComponentNamesScratch.Clear();
        ExtraMeshNamesScratch.Clear();
        ExtraMaterialNamesScratch.Clear();
        ExtraShaderNamesScratch.Clear();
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

        // 1. LODGroup kökü varsa (Landmark sınırının altında kalmak şartıyla!) en doğal prefab kökü odur.
        // Eğer enclosing LODGroup maxAllowedRenderers sınırını aşıyorsa (örn. ada bina kümesi),
        // başarısız olmak yerine vurulan alt dekoratif düğüme temizce düşeriz.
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

        // 3. Tek mesh'li alt parça (masa ayağı, kasa kapağı, dolap kapısı vb.) ise ve hemen üstündeki
        // ebeveyn kompakt bir dekoratif nesneyse (parentRenderers <= 8, küçük bounds, korunan bileşen yok),
        // bütünleşik prop köküne yüksel.
        if (currentRenderers == 1)
        {
            Transform? parent = current.parent;
            if (parent != null &&
                parent != stopParent &&
                parent.GetComponent<Landmark>() == null &&
                !IsProtectedBoundaryTransform(parent) &&
                !HarvestSafetyClassifier.IsProtectedUnityTag(SafeGetTag(parent.gameObject)) &&
                IsCompactDecorativeParent(parent, stopParent))
            {
                return parent;
            }
        }

        return current;
    }

    private static bool IsCompactDecorativeParent(Transform candidateParent, Transform? stopExclusiveLandmark)
    {
        RendererScratch.Clear();
        candidateParent.GetComponentsInChildren(true, RendererScratch);
        int parentRenderers = 0;
        bool hasBounds = false;
        Bounds combined = default;

        for (int i = 0; i < RendererScratch.Count; i++)
        {
            Renderer r = RendererScratch[i];
            if (r == null || r is ParticleSystemRenderer)
            {
                continue;
            }

            parentRenderers++;
            if (parentRenderers > 8)
            {
                RendererScratch.Clear();
                return false;
            }

            Bounds rb = r.bounds;
            if (r.enabled && (rb.size.x > 0.001f || rb.size.y > 0.001f || rb.size.z > 0.001f))
            {
                if (!hasBounds)
                {
                    combined = rb;
                    hasBounds = true;
                }
                else
                {
                    combined.Encapsulate(rb);
                }
            }
        }

        RendererScratch.Clear();
        if (parentRenderers < 2 || !hasBounds)
        {
            return false;
        }

        float maxHorizontal = Math.Max(combined.size.x, combined.size.z);
        float volume = combined.size.x * combined.size.y * combined.size.z;
        if (maxHorizontal > 6.0f || combined.size.y > 6.5f || volume > 36f)
        {
            return false;
        }

        InspectBoundedHierarchyCategories(
            candidateParent,
            stopExclusiveLandmark,
            out bool hasRaftOrBlock,
            out bool hasPlayerOrAi,
            out bool hasVehicle,
            out bool hasStoryOrQuest,
            out bool hasVanillaHarvestOrLoot,
            out bool hasCameraLightOrUi,
            out bool hasTerrain);

        return !hasRaftOrBlock &&
               !hasPlayerOrAi &&
               !hasVehicle &&
               !hasStoryOrQuest &&
               !hasVanillaHarvestOrLoot &&
               !hasCameraLightOrUi &&
               !hasTerrain;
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

        // Çarpıştırıcı durumu ve PhysicMaterial kimliği
        ColliderScratch.Clear();
        propRoot.GetComponentsInChildren(true, ColliderScratch);
        bool hasSolidCollider = hitCollider != null && !hitCollider.isTrigger;
        bool hasAnyTrigger = hitCollider != null && hitCollider.isTrigger;
        string physicMaterialName = string.Empty;

        if (hitCollider != null && hitCollider.sharedMaterial != null)
        {
            physicMaterialName = hitCollider.sharedMaterial.name ?? string.Empty;
        }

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

            if (physicMaterialName.Length == 0 && col.sharedMaterial != null)
            {
                physicMaterialName = col.sharedMaterial.name ?? string.Empty;
            }
        }

        // Görünür tüm child Renderer'lar, TÜM mesh/sharedMaterials/shader kimlikleri ve birleşik Bounds
        RendererScratch.Clear();
        ExtraMeshNamesScratch.Clear();
        ExtraMaterialNamesScratch.Clear();
        ExtraShaderNamesScratch.Clear();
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

            // Mesh kimliği (ilk + ek benzersiz mesh adları)
            string currentMesh = string.Empty;
            if (r is SkinnedMeshRenderer smr && smr.sharedMesh != null)
            {
                currentMesh = smr.sharedMesh.name ?? string.Empty;
            }
            else
            {
                MeshFilter? mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    currentMesh = mf.sharedMesh.name ?? string.Empty;
                }
            }

            if (currentMesh.Length > 0)
            {
                if (meshName.Length == 0)
                {
                    meshName = currentMesh;
                }
                else if (!string.Equals(meshName, currentMesh, StringComparison.OrdinalIgnoreCase))
                {
                    AddUniqueLimited(ExtraMeshNamesScratch, currentMesh, MaxExtraIdentityTokens);
                }
            }

            // Tüm sharedMaterials (sıfır tahsisli Renderer.GetSharedMaterials listesi ile)
            MaterialScratch.Clear();
            r.GetSharedMaterials(MaterialScratch);
            for (int m = 0; m < MaterialScratch.Count; m++)
            {
                Material? sharedMat = MaterialScratch[m];
                if (sharedMat == null)
                {
                    continue;
                }

                string matName = sharedMat.name ?? string.Empty;
                if (matName.Length > 0)
                {
                    if (materialName.Length == 0)
                    {
                        materialName = matName;
                    }
                    else if (!string.Equals(materialName, matName, StringComparison.OrdinalIgnoreCase))
                    {
                        AddUniqueLimited(ExtraMaterialNamesScratch, matName, MaxExtraIdentityTokens);
                    }
                }

                if (sharedMat.shader != null)
                {
                    string shName = sharedMat.shader.name ?? string.Empty;
                    if (shName.Length > 0)
                    {
                        if (shaderName.Length == 0)
                        {
                            shaderName = shName;
                        }
                        else if (!string.Equals(shaderName, shName, StringComparison.OrdinalIgnoreCase))
                        {
                            AddUniqueLimited(ExtraShaderNamesScratch, shName, MaxExtraIdentityTokens);
                        }
                    }
                }
            }
        }

        MaterialScratch.Clear();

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

        string[] extraMeshNames = ExtraMeshNamesScratch.Count > 0 ? ExtraMeshNamesScratch.ToArray() : Array.Empty<string>();
        string[] extraMaterialNames = ExtraMaterialNamesScratch.Count > 0 ? ExtraMaterialNamesScratch.ToArray() : Array.Empty<string>();
        string[] extraShaderNames = ExtraShaderNamesScratch.Count > 0 ? ExtraShaderNamesScratch.ToArray() : Array.Empty<string>();
        ExtraMeshNamesScratch.Clear();
        ExtraMaterialNamesScratch.Clear();
        ExtraShaderNamesScratch.Clear();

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
            PhysicMaterialName = physicMaterialName,
            AdditionalMeshNames = extraMeshNames,
            AdditionalMaterialNames = extraMaterialNames,
            AdditionalShaderNames = extraShaderNames,
            IsActiveInHierarchy = go.activeInHierarchy,
            HasSolidCollider = hasSolidCollider,
            IsTriggerOnly = !hasSolidCollider && hasAnyTrigger,
            HasRenderer = validRendererCount > 0,
            RendererCount = validRendererCount,
            IsInsideLandmark = owningLandmark != null && propRoot != landmarkRoot,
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
                case ResourceRegenerative:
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

    private static void AddUniqueLimited(List<string> list, string value, int maxCount)
    {
        if (list.Count >= maxCount || string.IsNullOrEmpty(value))
        {
            return;
        }

        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i], value, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
        }

        list.Add(value);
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
