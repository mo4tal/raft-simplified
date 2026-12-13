using System;
using FMODUnity;
using HarmonyLib;
using RaftSimplified.HarvestEverything.Core;
using RaftSimplified.HarvestEverything.Runtime;
using Steamworks;
using UltimateWater;
using UnityEngine;

namespace RaftSimplified.HarvestEverything.Patches;

[HarmonyPatch]
internal static class HarvestToolAndWorldPatches
{
    private const byte AxeStateSkip = 0;
    private const byte AxeStateOutsideMask = 1;
    private const byte AxeStateInsideMask = 2;

    private const float ShearSnipIntervalSeconds = 0.42f;

    private static readonly AccessTools.FieldRef<Axe, Network_Player> AxePlayerNetworkRef =
        AccessTools.FieldRefAccess<Axe, Network_Player>("playerNetwork");

    private static readonly AccessTools.FieldRef<Axe, Block> AxeAimedBlockRef =
        AccessTools.FieldRefAccess<Axe, Block>("aimedAtBlock");

    private static readonly AccessTools.FieldRef<UsableTool, Network_Player> UsableToolPlayerRef =
        AccessTools.FieldRefAccess<UsableTool, Network_Player>("playerNetwork");

    private static readonly AccessTools.FieldRef<UsableTool, bool> UsableToolIsHoldingRef =
        AccessTools.FieldRefAccess<UsableTool, bool>("isHoldingUseButton");

    private static readonly AccessTools.FieldRef<MeleeWeapon, float> MeleeAttackRangeRef =
        AccessTools.FieldRefAccess<MeleeWeapon, float>("attackRange");

    private static readonly AccessTools.FieldRef<Shovel, PickupItem> ShovelCurrentTargetRef =
        AccessTools.FieldRefAccess<Shovel, PickupItem>("currentTarget");

    private static readonly AccessTools.FieldRef<Shovel, TreasurePointManager> ShovelTreasureMgrRef =
        AccessTools.FieldRefAccess<Shovel, TreasurePointManager>("treasurePointManager");

    private static readonly AccessTools.FieldRef<UseableItem, bool> UseableIsChannelingRef =
        AccessTools.FieldRefAccess<UseableItem, bool>("isChanellingItem");

    private static readonly AccessTools.FieldRef<Hook, Network_Player> HookPlayerRef =
        AccessTools.FieldRefAccess<Hook, Network_Player>("playerNetwork");

    private static readonly AccessTools.FieldRef<Hook, PersonController> HookPersonControllerRef =
        AccessTools.FieldRefAccess<Hook, PersonController>("personController");

    private static readonly AccessTools.FieldRef<Hook, StudioEventEmitter?> HookGatherEmitterRef =
        AccessTools.FieldRefAccess<Hook, StudioEventEmitter?>("eventEmitter_gather");

    private static float _hookScrapeTimer;
    private static int _hookScrapeTargetId;
    private static bool _hookAboveWaterLocked;
    private static bool _hookAboveWaterAnimActive;

    private static int _customShovelActiveInstanceId;

    private static int _customShearActiveInstanceId;
    private static int _shearTargetId;
    private static float _shearSnipTimer;

    // =========================================================================
    // 1. BALTA (Axe_Stone, Axe, Axe_Titanium) -> Axe.OnAxeHit()
    // =========================================================================

    [HarmonyPatch(typeof(Axe), nameof(Axe.OnAxeHit), new Type[0])]
    [HarmonyPrefix]
    private static void AxeOnAxeHitPrefix(Axe __instance, out byte __state)
    {
        __state = AxeStateSkip;
        if (__instance == null || !__instance.gameObject.activeInHierarchy || !HarvestRuntimeController.CanHarvestRightNow())
        {
            return;
        }

        Network_Player? player = AxePlayerNetworkRef(__instance);
        if (player == null)
        {
            player = __instance.GetComponentInParent<Network_Player>();
        }

        if (player == null || !player.IsLocalPlayer || AxeAimedBlockRef(__instance) != null)
        {
            return;
        }

        if (Helper.HitAtCursor(out RaycastHit vanillaHit, 5f, __instance.hitmask))
        {
            if (vanillaHit.transform != null && vanillaHit.transform.CompareTag("Tree"))
            {
                HarvestableTree? vanillaTree = vanillaHit.transform.GetComponentInParent<HarvestableTree>();
                if (vanillaTree != null && !vanillaTree.Depleted)
                {
                    // Vanilla kesilebilir ağaç: oyunun kendi sistemine bırak
                    return;
                }
            }

            __state = AxeStateInsideMask;
            return;
        }

        __state = AxeStateOutsideMask;
    }

    [HarmonyPatch(typeof(Axe), nameof(Axe.OnAxeHit), new Type[0])]
    [HarmonyPostfix]
    private static void AxeOnAxeHitPostfix(Axe __instance, byte __state)
    {
        if (__state == AxeStateSkip || __instance == null)
        {
            return;
        }

        try
        {
            Network_Player? player = AxePlayerNetworkRef(__instance) ?? __instance.GetComponentInParent<Network_Player>();
            if (player == null || !player.IsLocalPlayer)
            {
                return;
            }

            float range = Plugin.Settings.CachedHarvestRange;
            bool foundHit = Helper.HitAtCursor(out RaycastHit hit, range, __instance.hitmask, QueryTriggerInteraction.Ignore);
            bool usedAxeMask = foundHit && __state == AxeStateInsideMask;

            if (!foundHit)
            {
                foundHit = Helper.HitAtCursor(out hit, range, HarvestRuntimeController.GetHarvestRaycastMask(), QueryTriggerInteraction.Ignore);
            }

            if (!foundHit || hit.collider == null)
            {
                return;
            }

            HarvestRuntimeController.TryProcessToolHit(
                player,
                HarvestToolKind.Axe,
                hit,
                vanillaAlreadyConsumedDurability: usedAxeMask,
                axeInstance: __instance);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Balta çevre hasadı işlenirken hata: {ex}");
        }
    }

    // =========================================================================
    // 2. PALA (Machete) -> Machete.OnMeleeHit()
    // =========================================================================

    [HarmonyPatch(typeof(Machete), nameof(Machete.OnMeleeHit), new Type[0])]
    [HarmonyPrefix]
    private static void MacheteOnMeleeHitPrefix(Machete __instance, out bool __state)
    {
        __state = false;
        if (__instance == null || !__instance.gameObject.activeInHierarchy || !HarvestRuntimeController.CanHarvestRightNow())
        {
            return;
        }

        Network_Player? player = UsableToolPlayerRef(__instance);
        if (player == null || !player.IsLocalPlayer)
        {
            return;
        }

        float vanillaAttackRange = Mathf.Max(3f, MeleeAttackRangeRef(__instance));
        if (Helper.HitAtCursor(out RaycastHit combatHit, vanillaAttackRange, __instance.attackMask) &&
            combatHit.collider != null)
        {
            // Canlı yaratık veya Balboa/Tangaroa hikaye sarmaşığı ("MacheteInteract") varsa müdahale etme
            if (combatHit.collider.transform.GetComponentInParent<Network_Entity_Redirect>() != null ||
                combatHit.transform.CompareTag("MacheteInteract"))
            {
                return;
            }
        }

        __state = true;
    }

    [HarmonyPatch(typeof(Machete), nameof(Machete.OnMeleeHit), new Type[0])]
    [HarmonyPostfix]
    private static void MacheteOnMeleeHitPostfix(Machete __instance, bool __state)
    {
        if (!__state || __instance == null)
        {
            return;
        }

        try
        {
            Network_Player? player = UsableToolPlayerRef(__instance);
            if (player == null || !player.IsLocalPlayer)
            {
                return;
            }

            float range = Plugin.Settings.CachedHarvestRange;
            if (Helper.HitAtCursor(out RaycastHit hit, range, HarvestRuntimeController.GetHarvestRaycastMask(), QueryTriggerInteraction.Ignore) &&
                hit.collider != null)
            {
                HarvestRuntimeController.TryProcessToolHit(
                    player,
                    HarvestToolKind.Machete,
                    hit,
                    vanillaAlreadyConsumedDurability: false);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Pala çevre hasadı işlenirken hata: {ex}");
        }
    }

    // =========================================================================
    // 3. KÜREK (Shovel) -> Shovel.ChannelItem() + Shovel.DigDown()
    // =========================================================================

    [HarmonyPatch(typeof(Shovel), nameof(Shovel.ChannelItem), new Type[0])]
    [HarmonyPostfix]
    private static void ShovelChannelItemPostfix(Shovel __instance, ref bool __result)
    {
        if (__instance == null)
        {
            return;
        }

        int instanceId = __instance.GetInstanceID();
        if (__result)
        {
            _customShovelActiveInstanceId = 0;
            return;
        }

        Network_Player? player = UsableToolPlayerRef(__instance);
        if (player == null || !player.IsLocalPlayer)
        {
            return;
        }

        try
        {
            bool shouldSwingForProp = false;
            if (__instance.gameObject.activeInHierarchy &&
                HarvestRuntimeController.CanHarvestRightNow() &&
                ShovelCurrentTargetRef(__instance) == null)
            {
                TreasurePointManager? treasureMgr = ShovelTreasureMgrRef(__instance) ?? ComponentManager<TreasurePointManager>.Value;
                bool nearBuriedTreasure = false;
                if (treasureMgr != null)
                {
                    TreasurePoint? closest = treasureMgr.GetClosestTreasurePointTo(
                        player.FeetPosition,
                        5f,
                        includeUnBuried: false,
                        includeUnrevealed: false,
                        out float dist);
                    nearBuriedTreasure = closest != null && dist < 3f;
                }

                if (!nearBuriedTreasure)
                {
                    float range = Plugin.Settings.CachedHarvestRange;
                    if (Helper.HitAtCursor(out RaycastHit hit, range, HarvestRuntimeController.GetHarvestRaycastMask(), QueryTriggerInteraction.Ignore) &&
                        hit.collider != null &&
                        HarvestRuntimeController.TryInspectCollider(
                            hit.collider,
                            HarvestToolKind.Shovel,
                            out _,
                            out _,
                            out _,
                            out _))
                    {
                        shouldSwingForProp = true;
                    }
                }
            }

            if (shouldSwingForProp)
            {
                if (player.Animator != null && player.Animator.anim != null)
                {
                    player.Animator.anim.SetBool("ItemHit", true);
                }

                _customShovelActiveInstanceId = instanceId;
                __result = true;
            }
            else if (_customShovelActiveInstanceId == instanceId)
            {
                _customShovelActiveInstanceId = 0;
                if (player.Animator != null && player.Animator.anim != null)
                {
                    player.Animator.anim.SetBool("ItemHit", false);
                }
            }
        }
        catch (Exception ex)
        {
            _customShovelActiveInstanceId = 0;
            Plugin.Log.LogDebug($"Kürek çevre hasadı yönlendirmesi işlenemedi: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(Shovel), nameof(Shovel.ResetShovel), new Type[0])]
    [HarmonyPostfix]
    private static void ShovelResetShovelPostfix(Shovel __instance)
    {
        if (__instance != null && _customShovelActiveInstanceId == __instance.GetInstanceID())
        {
            _customShovelActiveInstanceId = 0;
        }
    }

    [HarmonyPatch(typeof(Shovel), nameof(Shovel.DigDown), new Type[0])]
    [HarmonyPrefix]
    private static void ShovelDigDownPrefix(Shovel __instance, out bool __state)
    {
        __state = false;
        if (__instance == null || !__instance.gameObject.activeInHierarchy || !HarvestRuntimeController.CanHarvestRightNow())
        {
            return;
        }

        Network_Player? player = UsableToolPlayerRef(__instance);
        if (player == null || !player.IsLocalPlayer)
        {
            return;
        }

        if (ShovelCurrentTargetRef(__instance) != null && UseableIsChannelingRef(__instance))
        {
            return;
        }

        TreasurePointManager? treasureMgr = ShovelTreasureMgrRef(__instance) ?? ComponentManager<TreasurePointManager>.Value;
        if (treasureMgr != null)
        {
            TreasurePoint? closest = treasureMgr.GetClosestTreasurePointTo(
                player.FeetPosition,
                5f,
                includeUnBuried: false,
                includeUnrevealed: false,
                out float dist);

            if (closest != null && dist < 3f)
            {
                return;
            }
        }

        __state = true;
    }

    [HarmonyPatch(typeof(Shovel), nameof(Shovel.DigDown), new Type[0])]
    [HarmonyPostfix]
    private static void ShovelDigDownPostfix(Shovel __instance, bool __state)
    {
        if (!__state || __instance == null)
        {
            return;
        }

        try
        {
            Network_Player? player = UsableToolPlayerRef(__instance);
            if (player == null || !player.IsLocalPlayer)
            {
                return;
            }

            float range = Plugin.Settings.CachedHarvestRange;
            if (Helper.HitAtCursor(out RaycastHit hit, range, HarvestRuntimeController.GetHarvestRaycastMask(), QueryTriggerInteraction.Ignore) &&
                hit.collider != null)
            {
                HarvestRuntimeController.TryProcessToolHit(
                    player,
                    HarvestToolKind.Shovel,
                    hit,
                    vanillaAlreadyConsumedDurability: false,
                    shovelInstance: __instance);
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Kürek çevre hasadı işlenirken hata: {ex}");
        }
    }

    // =========================================================================
    // 4. MAKAS (Shear / ResourceCollector_Shear) -> Çalı, Bitki, Sarmaşık ve Kumaş Hasadı
    //    Evcil hayvan (Lama / ResourceRegenerative) kırkımına ASLA müdahale etmez!
    // =========================================================================

    [HarmonyPatch(typeof(ResourceCollector), nameof(ResourceCollector.ChannelItem), new Type[0])]
    [HarmonyPostfix]
    private static void ResourceCollectorChannelItemPostfix(ResourceCollector __instance, ref bool __result)
    {
        if (__instance is not ResourceCollector_Shear shear)
        {
            return;
        }

        int instanceId = shear.GetInstanceID();
        Network_Player? player = UsableToolPlayerRef(shear);
        if (player == null || !player.IsLocalPlayer)
        {
            return;
        }

        // Vanilla kırkılabilir evcil hayvan (Lama) bulunduysa kesinlikle dokunma
        if (__result)
        {
            ResetCustomShearState(player, clearLoadCircle: false);
            return;
        }

        try
        {
            if (!shear.gameObject.activeInHierarchy || !HarvestRuntimeController.CanHarvestRightNow())
            {
                ResetCustomShearState(player, clearLoadCircle: true);
                return;
            }

            // Hayvan / ResourceRegenerative üstüne bakılıyorsa (henüz yünü çıkmamış olsa bile) ASLA müdahale etme
            if (Helper.HitAtCursor(out RaycastHit animalHit, 3.5f, shear.toolInteractableLayer) &&
                animalHit.collider != null)
            {
                Transform t = animalHit.collider.transform;
                if (t.GetComponentInParent<AI_NetworkBehaviour>() != null ||
                    t.GetComponentInChildren<ResourceRegenerative>() != null ||
                    t.GetComponentInParent<ResourceRegenerative>() != null)
                {
                    ResetCustomShearState(player, clearLoadCircle: true);
                    return;
                }
            }

            float range = Plugin.Settings.CachedHarvestRange;
            if (!Helper.HitAtCursor(out RaycastHit hit, range, HarvestRuntimeController.GetHarvestRaycastMask(), QueryTriggerInteraction.Ignore) ||
                hit.collider == null ||
                !HarvestRuntimeController.TryInspectCollider(
                    hit.collider,
                    HarvestToolKind.Shears,
                    out Transform? propRoot,
                    out _,
                    out _,
                    out _) ||
                propRoot == null)
            {
                ResetCustomShearState(player, clearLoadCircle: true);
                return;
            }

            int targetId = propRoot.GetInstanceID();
            if (targetId != _shearTargetId)
            {
                _shearTargetId = targetId;
                _shearSnipTimer = 0f;
            }

            _customShearActiveInstanceId = instanceId;
            if (player.Animator != null && player.Animator.anim != null)
            {
                player.Animator.anim.SetBool("ItemHit", true);
            }

            _shearSnipTimer += Time.deltaTime;
            CanvasHelper? canvas = ComponentManager<CanvasHelper>.Value;
            if (_shearSnipTimer >= ShearSnipIntervalSeconds)
            {
                _shearSnipTimer = 0f;
                if (canvas != null)
                {
                    canvas.SetLoadCircle(state: false);
                }

                HarvestRuntimeController.TryProcessToolHit(
                    player,
                    HarvestToolKind.Shears,
                    hit,
                    vanillaAlreadyConsumedDurability: false,
                    shearInstance: shear);
            }
            else if (canvas != null)
            {
                canvas.SetLoadCircle(Mathf.Clamp01(_shearSnipTimer / ShearSnipIntervalSeconds));
            }
        }
        catch (Exception ex)
        {
            ResetCustomShearState(player, clearLoadCircle: true);
            Plugin.Log.LogDebug($"Makas çevre hasadı işlenemedi: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(ResourceCollector_Shear), "Update", new Type[0])]
    [HarmonyPostfix]
    private static void ShearUpdatePostfix(ResourceCollector_Shear __instance)
    {
        if (__instance == null || _customShearActiveInstanceId != __instance.GetInstanceID())
        {
            return;
        }

        if (!UsableToolIsHoldingRef(__instance) || CanvasHelper.ActiveMenu != MenuType.None)
        {
            Network_Player? player = UsableToolPlayerRef(__instance);
            ResetCustomShearState(player, clearLoadCircle: true);
        }
    }

    [HarmonyPatch(typeof(ResourceCollector_Shear), "OnToolDeSelect", new Type[0])]
    [HarmonyPostfix]
    private static void ShearOnDeSelectPostfix(ResourceCollector_Shear __instance)
    {
        if (__instance != null && _customShearActiveInstanceId == __instance.GetInstanceID())
        {
            Network_Player? player = UsableToolPlayerRef(__instance);
            ResetCustomShearState(player, clearLoadCircle: true);
        }
    }

    private static void ResetCustomShearState(Network_Player? player, bool clearLoadCircle)
    {
        bool wasActive = _customShearActiveInstanceId != 0 || _shearSnipTimer > 0f;
        _customShearActiveInstanceId = 0;
        _shearTargetId = 0;
        _shearSnipTimer = 0f;

        if (!wasActive)
        {
            return;
        }

        if (player != null && player.IsLocalPlayer && player.Animator != null && player.Animator.anim != null)
        {
            player.Animator.anim.SetBool("ItemHit", false);
        }

        if (clearLoadCircle)
        {
            CanvasHelper? canvas = ComponentManager<CanvasHelper>.Value;
            if (canvas != null)
            {
                canvas.SetLoadCircle(state: false);
            }
        }
    }

    // =========================================================================
    // 5. KANCA (Hook_Plastic, Hook_Scrap, Hook_Titanium) ->
    //    (A) Su Altı Kazıma: Hook.HandleGathering(PickupItem)
    //    (B) Su Üstü Yakın Mesafe Kazıma (<= 3.35m): Hook.Update Prefix/Postfix
    //        (Denize kanca fırlatmayı ASLA engellemez!)
    // =========================================================================

    [HarmonyPatch(typeof(Hook), "Update", new Type[0])]
    [HarmonyPrefix]
    private static void HookUpdatePrefix(Hook __instance, out bool __state)
    {
        __state = false;
        if (__instance == null || __instance.throwable == null)
        {
            return;
        }

        Network_Player? player = HookPlayerRef(__instance);
        PersonController? pc = HookPersonControllerRef(__instance);
        if (player == null || !player.IsLocalPlayer || pc == null)
        {
            return;
        }

        bool isAboveWaterOnGround = pc.SubmersionState == SubmersionState.None && pc.controllerType == ControllerType.Ground;
        if (!isAboveWaterOnGround ||
            CanvasHelper.ActiveMenu != MenuType.None ||
            Plugin.Settings == null ||
            !Plugin.Settings.CachedAllowHookCloseScrapeAboveWater ||
            !HarvestRuntimeController.CanHarvestRightNow() ||
            !__instance.throwable.InHand ||
            __instance.throwable.InWater ||
            __instance.throwable.GetChargeNormal() > 0.001f)
        {
            if (_hookAboveWaterLocked)
            {
                ReleaseAboveWaterHookLock(__instance, player, restoreCanThrow: isAboveWaterOnGround && __instance.throwable.InHand);
            }

            return;
        }

        // Vanilla su üstü PickupHook nesnesi varsa vanilla Hook.Update yönetir
        if (player.GetMineableItemAtCursor() != null)
        {
            if (_hookAboveWaterLocked)
            {
                ReleaseAboveWaterHookLock(__instance, player, restoreCanThrow: false);
            }

            return;
        }

        float closeRange = HarvestRuntimeController.GetEffectiveCloseHookRange();
        bool aimedAtCloseProp =
            Helper.HitAtCursor(out RaycastHit hit, closeRange, HarvestRuntimeController.GetHarvestRaycastMask(), QueryTriggerInteraction.Ignore) &&
            hit.collider != null &&
            HarvestRuntimeController.TryInspectCollider(
                hit.collider,
                HarvestToolKind.Hook,
                out _,
                out _,
                out _,
                out _);

        if (aimedAtCloseProp)
        {
            // Hook.Update içinde FinishGathering veya HookThrow tetiklenmeden doğal halat/katman
            // çiziminin çalışması için geçici olarak kilidi açıp CanThrow'u kapatıyoruz; Postfix tekrar kilitler.
            __instance.throwable.IsLocked = false;
            __instance.throwable.CanThrow = false;
            __state = true;
        }
        else if (_hookAboveWaterLocked)
        {
            ReleaseAboveWaterHookLock(__instance, player, restoreCanThrow: true);
        }
    }

    [HarmonyPatch(typeof(Hook), "Update", new Type[0])]
    [HarmonyPostfix]
    private static void HookUpdatePostfix(Hook __instance, bool __state)
    {
        if (!__state || __instance == null || __instance.throwable == null)
        {
            return;
        }

        Network_Player? player = HookPlayerRef(__instance);
        if (player == null || !player.IsLocalPlayer)
        {
            return;
        }

        try
        {
            // Throwable.HandleLocalClient'ın fırlatma şarjı başlatmasını kesin engelle
            __instance.throwable.IsLocked = true;
            __instance.throwable.CanThrow = false;
            _hookAboveWaterLocked = true;

            CustomInputConfig? inputCfg = SimpleMonoBehaviourSingleton<CustomInputConfig>.Instance;
            bool pressingLmb = inputCfg != null && inputCfg.IsPressed(__instance.throwable.ThrowableAction, "LMB");
            if (!pressingLmb)
            {
                if (_hookAboveWaterAnimActive)
                {
                    _hookAboveWaterAnimActive = false;
                    if (player.Animator != null && player.Animator.anim != null)
                    {
                        player.Animator.anim.SetBool("ItemHit", false);
                    }

                    StopHookGatherSound(__instance);
                }

                ResetHookScrapeProgress();
                return;
            }

            float closeRange = HarvestRuntimeController.GetEffectiveCloseHookRange();
            if (!Helper.HitAtCursor(out RaycastHit hit, closeRange, HarvestRuntimeController.GetHarvestRaycastMask(), QueryTriggerInteraction.Ignore) ||
                hit.collider == null ||
                !HarvestRuntimeController.TryInspectCollider(
                    hit.collider,
                    HarvestToolKind.Hook,
                    out Transform? propRoot,
                    out _,
                    out _,
                    out _) ||
                propRoot == null)
            {
                ResetHookScrapeProgress();
                return;
            }

            if (player.Animator != null && player.Animator.anim != null)
            {
                player.Animator.anim.SetBool("ItemHit", true);
                _hookAboveWaterAnimActive = true;
            }

            AdvanceHookScrapeTick(__instance, player, hit, propRoot);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Kanca su üstü yakın kazıma işlenemedi: {ex.Message}");
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.OnDeSelect), new Type[0])]
    [HarmonyPostfix]
    private static void HookOnDeSelectPostfix(Hook __instance)
    {
        if (__instance != null && _hookAboveWaterLocked)
        {
            Network_Player? player = HookPlayerRef(__instance);
            ReleaseAboveWaterHookLock(__instance, player, restoreCanThrow: false);
        }
        else
        {
            ResetHookScrapeProgress();
        }
    }

    [HarmonyPatch(typeof(Hook), "HandleGathering", new[] { typeof(PickupItem) })]
    [HarmonyPostfix]
    private static void HookHandleGatheringPostfix(Hook __instance, PickupItem item)
    {
        if (__instance == null || item != null)
        {
            ResetHookScrapeProgress();
            return;
        }

        try
        {
            if (!HarvestRuntimeController.CanHarvestRightNow())
            {
                ResetHookScrapeProgress();
                return;
            }

            Network_Player? player = HookPlayerRef(__instance);
            PersonController? pc = HookPersonControllerRef(__instance);
            if (player == null || !player.IsLocalPlayer || pc == null || __instance.throwable == null)
            {
                ResetHookScrapeProgress();
                return;
            }

            bool underwater = pc.SubmersionState != SubmersionState.None || pc.controllerType == ControllerType.Water;
            CustomInputConfig? inputCfg = SimpleMonoBehaviourSingleton<CustomInputConfig>.Instance;
            if (!underwater || inputCfg == null || !inputCfg.IsPressed(__instance.throwable.ThrowableAction, "LMB"))
            {
                ResetHookScrapeProgress();
                return;
            }

            float range = Plugin.Settings.CachedHarvestRange;
            if (!Helper.HitAtCursor(out RaycastHit hit, range, HarvestRuntimeController.GetHarvestRaycastMask(), QueryTriggerInteraction.Ignore) ||
                hit.collider == null ||
                !HarvestRuntimeController.TryInspectCollider(
                    hit.collider,
                    HarvestToolKind.Hook,
                    out Transform? propRoot,
                    out _,
                    out _,
                    out _) ||
                propRoot == null)
            {
                ResetHookScrapeProgress();
                return;
            }

            AdvanceHookScrapeTick(__instance, player, hit, propRoot);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"Kanca su altı çevre hasadı işlenirken hata: {ex}");
        }
    }

    private static void AdvanceHookScrapeTick(Hook hook, Network_Player player, RaycastHit hit, Transform propRoot)
    {
        int targetId = propRoot.GetInstanceID();
        if (targetId != _hookScrapeTargetId)
        {
            _hookScrapeTargetId = targetId;
            _hookScrapeTimer = 0f;
        }

        HarvestToolTier tier = HarvestRuntimeController.ResolveHeldToolTier(player);
        float interval = HarvestYieldCalculator.GetHookScrapeIntervalSeconds(
            tier,
            Plugin.Settings != null && Plugin.Settings.CachedEnableToolTierScaling);

        _hookScrapeTimer += Time.deltaTime;
        CanvasHelper? canvas = ComponentManager<CanvasHelper>.Value;
        if (_hookScrapeTimer >= interval)
        {
            _hookScrapeTimer = 0f;
            if (canvas != null)
            {
                canvas.SetLoadCircle(state: false);
            }

            HarvestRuntimeController.TryProcessToolHit(
                player,
                HarvestToolKind.Hook,
                hit,
                vanillaAlreadyConsumedDurability: false,
                hookInstance: hook,
                explicitTier: tier);
        }
        else if (canvas != null)
        {
            canvas.SetLoadCircle(Mathf.Clamp01(_hookScrapeTimer / interval));
        }
    }

    private static void ReleaseAboveWaterHookLock(Hook hook, Network_Player? player, bool restoreCanThrow)
    {
        _hookAboveWaterLocked = false;
        if (_hookAboveWaterAnimActive)
        {
            _hookAboveWaterAnimActive = false;
            if (player != null && player.IsLocalPlayer && player.Animator != null && player.Animator.anim != null)
            {
                player.Animator.anim.SetBool("ItemHit", false);
            }
        }

        StopHookGatherSound(hook);
        ResetHookScrapeProgress();

        if (hook.throwable != null)
        {
            hook.throwable.IsLocked = false;
            if (restoreCanThrow)
            {
                hook.throwable.ResetCanThrow();
            }
        }
    }

    private static void StopHookGatherSound(Hook hook)
    {
        StudioEventEmitter? gatherEmitter = HookGatherEmitterRef(hook);
        if (gatherEmitter != null)
        {
            gatherEmitter.Stop();
        }
    }

    private static void ResetHookScrapeProgress()
    {
        if (_hookScrapeTimer > 0f)
        {
            CanvasHelper? canvas = ComponentManager<CanvasHelper>.Value;
            if (canvas != null)
            {
                canvas.SetLoadCircle(state: false);
            }
        }

        _hookScrapeTimer = 0f;
        _hookScrapeTargetId = 0;
    }

    // =========================================================================
    // 6. ADA (LANDMARK) VE DÜNYA YAŞAM DÖNGÜSÜ YAMALARI
    // =========================================================================

    [HarmonyPatch(typeof(Landmark), nameof(Landmark.ResetPickups), new Type[0])]
    [HarmonyPostfix]
    private static void LandmarkResetPickupsPostfix(Landmark __instance)
    {
        HarvestRuntimeController.OnLandmarkReset(__instance);
    }

    [HarmonyPatch(typeof(Landmark), nameof(Landmark.OnRemove), new Type[0])]
    [HarmonyPostfix]
    private static void LandmarkOnRemovePostfix(Landmark __instance)
    {
        HarvestRuntimeController.OnLandmarkRemoved(__instance);
    }

    [HarmonyPatch(typeof(Helper), nameof(Helper.OnLeaveGame), new Type[0])]
    [HarmonyPostfix]
    private static void HelperOnLeaveGamePostfix()
    {
        _customShovelActiveInstanceId = 0;
        _customShearActiveInstanceId = 0;
        _shearTargetId = 0;
        _shearSnipTimer = 0f;
        _hookAboveWaterLocked = false;
        _hookAboveWaterAnimActive = false;
        ResetHookScrapeProgress();
        HarvestRuntimeController.ResetWorldSession();
    }

    // =========================================================================
    // 7. CO-OP ÇOK OYUNCULU KIRILMA EŞLEME (SIFIR CHAT SIZINTISI & SIFIR .RGD ETKİSİ)
    // =========================================================================

    [HarmonyPatch(typeof(ChatManager), nameof(ChatManager.HandleChatMessageInput), new[] { typeof(string), typeof(Network_UserId) })]
    [HarmonyPrefix]
    private static bool ChatManagerHandleInputPrefix(ChatManager __instance, string text, Network_UserId textWriterSteamID)
    {
        if (string.IsNullOrEmpty(text) || text[0] != '[')
        {
            return true;
        }

        if (!HarvestSyncProtocol.TryDecode(text, out PropBreakSyncMessage syncMessage))
        {
            return true;
        }

        try
        {
            if (Plugin.Settings.CachedEnabled && Plugin.Settings.CachedSyncPropBreakInMultiplayer)
            {
                Network_Player? localPlayer = ComponentManager<Network_Player>.Value;
                bool isFromRemote = localPlayer == null || textWriterSteamID != localPlayer.steamID;

                if (isFromRemote)
                {
                    HarvestRuntimeController.ApplyRemotePropBreak(syncMessage);

                    // Host ise diğer co-op istemcilere de ilet
                    if (Raft_Network.IsHost && __instance != null && __instance.network != null)
                    {
                        var relay = new Message_IngameChat(Messages.Ingame_Chat_Message, __instance, textWriterSteamID, text);
                        __instance.network.RPCExclude(
                            relay,
                            Target.Other,
                            textWriterSteamID,
                            EP2PSend.k_EP2PSendReliable,
                            NetworkChannel.Channel_Game);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.Log.LogDebug($"Co-op çevre kırılma paketi işlenemedi: {ex.Message}");
        }

        // Protokol paketinin sohbet penceresinde görünmesini her koşulda engelle
        return false;
    }
}
