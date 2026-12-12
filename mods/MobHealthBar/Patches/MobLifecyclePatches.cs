using HarmonyLib;
using RaftSimplified.MobHealthBar.Runtime;
using UnityEngine;

namespace RaftSimplified.MobHealthBar.Patches;

/// <summary>
/// <c>FindObjectsOfType</c> taraması olmadan tüm <see cref="AI_NetworkBehaviour"/>, <see cref="Seagull"/>
/// ve <see cref="Network_Entity.Damage"/> olaylarını (hem Host hem Client üzerinde) yakalayan hafif HarmonyX kancaları.
/// </summary>
[HarmonyPatch]
internal static class MobLifecyclePatches
{
    private static bool CanTrack()
    {
        return Plugin.Settings != null &&
               Plugin.Settings.Enabled.Value &&
               !Raft_Network.InMenuScene &&
               !GameManager.IsLeavingGame;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(AI_NetworkBehaviour), "Start")]
    private static void AiNetworkBehaviour_Start_Postfix(AI_NetworkBehaviour __instance)
    {
        if (!CanTrack())
        {
            return;
        }

        Plugin.Registry.RegisterOrUpdateAi(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(AI_NetworkBehaviour), nameof(AI_NetworkBehaviour.Initialize))]
    private static void AiNetworkBehaviour_Initialize_Postfix(AI_NetworkBehaviour __instance)
    {
        if (!CanTrack())
        {
            return;
        }

        Plugin.Registry.RegisterOrUpdateAi(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(AI_NetworkBehaviour), nameof(AI_NetworkBehaviour.OnRestoreFinished))]
    private static void AiNetworkBehaviour_OnRestoreFinished_Postfix(AI_NetworkBehaviour __instance)
    {
        if (!CanTrack())
        {
            return;
        }

        Plugin.Registry.RegisterOrUpdateAi(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(AI_NetworkBehaviour), "OnDestroy")]
    private static void AiNetworkBehaviour_OnDestroy_Postfix(AI_NetworkBehaviour __instance)
    {
        if (__instance == null)
        {
            return;
        }

        int entityId = Plugin.Registry.UnregisterByOwnerId(__instance.GetInstanceID());
        if (entityId != 0)
        {
            MobHealthBarHudController.NotifyEntityUnregistered(entityId);
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Seagull), "Start")]
    private static void Seagull_Start_Postfix(Seagull __instance)
    {
        if (!CanTrack())
        {
            return;
        }

        Plugin.Registry.RegisterOrUpdateSeagull(__instance);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(Seagull), "OnDestroy")]
    private static void Seagull_OnDestroy_Postfix(Seagull __instance)
    {
        if (__instance == null)
        {
            return;
        }

        int entityId = Plugin.Registry.UnregisterByOwnerId(__instance.GetInstanceID());
        if (entityId != 0)
        {
            MobHealthBarHudController.NotifyEntityUnregistered(entityId);
        }
    }

    /// <summary>
    /// Host üzerinde <c>Network_Host.DamageEntity</c> doğrudan, Client üzerinde ise
    /// <c>Network_Host_Entities.Deserialize(Messages.DamageEntity)</c> üzerinden çağrıldığı için
    /// hem tek oyunculu hem co-op istemcilerde gerçek zamanlı hasar (&gt;0) ve iyileşme (&lt;0) kaydı sağlar.
    /// </summary>
    [HarmonyPostfix]
    [HarmonyPatch(typeof(Network_Entity), nameof(Network_Entity.Damage))]
    private static void NetworkEntity_Damage_Postfix(Network_Entity __instance, float damage)
    {
        if (__instance == null ||
            System.MathF.Abs(damage) <= 0.0001f ||
            Plugin.Settings == null ||
            !Plugin.Settings.Enabled.Value)
        {
            return;
        }

        Plugin.Registry.NotifyEntityDamaged(
            __instance,
            damage,
            Time.unscaledTime,
            Plugin.Settings.HudSettings.ChipHoldSeconds);
    }
}
