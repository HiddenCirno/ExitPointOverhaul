using Comfort.Common;
using EFT;
using EFT.Communications;
using EFT.GlobalEvents;
using EFT.Interactive;
using HarmonyLib;
using System;
using System.Reflection;
using UnityEngine;

namespace ExfilImprovements.Patches
{
    [HarmonyPatch]
    public static class FlareHintPatch
    {
        private static MethodBase TargetMethod()
        {
            var m = AccessTools.Method(typeof(FlareShootDetectorZone), "OnFlareEventRaised");
            if (m == null) throw new MissingMethodException("FlareShootDetectorZone.OnFlareEventRaised 未找到");
            return m;
        }

        public static void Postfix(FlareShootDetectorZone __instance, FlareSuccessEvent __0)
        {
            try
            {
                if (!Plugin.EnableFlareHint.Value) return;
                Player myPlayer = GamePlayerOwner.MyPlayer;
                FlareSuccessEvent flareEvent = __0;
                if (myPlayer == null || flareEvent == null || flareEvent.FiredPlayer == null) return;
                if (flareEvent.FiredPlayer.ProfileId != myPlayer.ProfileId) return;

                var set = __instance._shotPlayerProfiles;
                if (set != null && set.Contains(myPlayer.ProfileId))
                {
                    NotificationManager.DisplayMessageNotification(
                        CfgLocaleManager.Get("exfil_flare_success_notify"),
                        ENotificationDurationType.Default,
                        ENotificationIconType.Default,
                        null,
                        false);
                }
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] FlareHintPatch 异常: {ex}");
            }
        }
    }

    [HarmonyPatch]
    public static class FlareEnterHintPatch
    {
        private static MethodBase TargetMethod()
        {
            var m = AccessTools.Method(typeof(FlareShootDetectorZone), "OnTriggerEnterHandler");
            if (m == null) throw new MissingMethodException("FlareShootDetectorZone.OnTriggerEnterHandler 未找到");
            return m;
        }

        public static void Postfix(FlareShootDetectorZone __instance, Collider __0)
        {
            try
            {
                if (!Plugin.EnableFlareHint.Value) return;
                Player myPlayer = GamePlayerOwner.MyPlayer;
                Collider collider = __0;
                if (myPlayer == null || collider == null) return;

                var gw = Singleton<GameWorld>.Instance;
                if (gw == null) return;
                Player entering = gw.GetPlayerByCollider(collider);
                if (entering == null || entering.ProfileId != myPlayer.ProfileId) return;

                var set = __instance._shotPlayerProfiles;
                if (set != null && set.Contains(myPlayer.ProfileId))
                {
                    NotificationManager.DisplayMessageNotification(
                        CfgLocaleManager.Get("exfil_flare_success_notify"),
                        ENotificationDurationType.Default,
                        ENotificationIconType.Default,
                        null,
                        false);
                }
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] FlareEnterHintPatch 异常: {ex}");
            }
        }
    }
}
