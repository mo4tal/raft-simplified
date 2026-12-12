using HarmonyLib;
using RaftSimplified.PlayerCompass.Runtime;
using UnityEngine;

namespace RaftSimplified.PlayerCompass.Patches;

[HarmonyPatch]
internal static class CompassLifecyclePatches
{
    /// <summary>
    /// Raft'ın kayan dünya merkezi (WorldShiftManager.ResetToCenter) çalıştığında
    /// kişisel Quick-Ping ve önbellekteki radar hedef koordinatlarını kaydırarak sıfır sapma sağlar.
    /// </summary>
    [HarmonyPatch(typeof(WorldShiftManager), nameof(WorldShiftManager.ResetToCenter), new[] { typeof(Vector3) })]
    [HarmonyPostfix]
    private static void WorldShiftResetToCenterPostfix(Vector3 shift)
    {
        CompassHudController.Instance?.OnWorldShift(shift);
    }

    /// <summary>
    /// Dünyadan ana menüye çıkıldığında oturum durumunu (histerezis, kişisel ping, radar önbelleği) temizler.
    /// </summary>
    [HarmonyPatch(typeof(Pickup), nameof(Pickup.OnSceneEvent), new[] { typeof(SceneEvent) })]
    [HarmonyPostfix]
    private static void OnSceneEventPostfix(SceneEvent sceneEvent)
    {
        if (sceneEvent == SceneEvent.LeaveGame)
        {
            CompassHudController.Instance?.ResetSessionState();
        }
    }
}
