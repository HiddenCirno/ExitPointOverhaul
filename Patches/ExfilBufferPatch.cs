using EFT;
using EFT.Communications;
using EFT.Interactive;
using EFT.Interactive.SecretExfiltrations;
using EFT.UI;
using HarmonyLib;
using System;
using System.Reflection;

namespace ExfilImprovements.Patches
{
    [HarmonyPatch]
    public static class ExfilBufferPatch
    {
        private static MethodBase TargetMethod()
        {
            var m = AccessTools.Method(typeof(ExfiltrationPoint), "Proceed");
            if (m == null) throw new MissingMethodException("ExfiltrationPoint.Proceed 未找到");
            return m;
        }

        public static bool IsSecondaryInteractionExfil(ExfiltrationPoint point)
        {
            if (point == null) return false;
            if (point.Status == EExfiltrationStatus.Pending) return true;
            if (point.TryCast<SecretExfiltrationPoint>() != null) return true;
            if (point.Settings != null)
            {
                if (point.Settings.ExfiltrationType == EExfiltrationType.Manual) return true;
                if (point.Settings.PlayersCount > 0) return true;
            }
            if (point.Requirements != null)
            {
                for (int i = 0; i < point.Requirements.Length; i++)
                {
                    if (point.Requirements[i]?.TryCast<WorldEventRequirement>() != null)
                        return true;
                }
            }
            return false;
        }

        [HarmonyPrefix]
        public static bool Prefix(ExfiltrationPoint __instance, Player __0)
        {
            try
            {
                if (!Plugin.EnableBuffer.Value) return true;
                Player player = __0;
                if (player == null || IsSecondaryInteractionExfil(__instance))
                    return true;

                int id = player.Id;
                if (ExfilBufferBehaviour.BufferedDone.ContainsKey(id))
                    return true;
                if (ExfilBufferBehaviour.Buffering.ContainsKey(id) || ExfilBufferBehaviour.Opening.ContainsKey(id))
                    return false;

                ExfilBufferBehaviour.Buffering[id] = new ExfilBufferBehaviour.BufferedEntry
                {
                    Player = player,
                    Point = __instance
                };

                try
                {
                    NotificationManager.DisplaySingletonNotification(
                        CfgLocaleManager.Get("exfil_enter_hint"),
                        ENotificationDurationType.Default);
                }
                catch (Exception ex)
                {
                    Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] 进入提示失败: {ex}");
                }

                try
                {
                    player.ForceInteractionsChanged();
                }
                catch (Exception ex)
                {
                    Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] 缓冲交互刷新失败: {ex}");
                }

                return false;
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] ExfilBufferPatch 异常: {ex}");
                return true;
            }
        }
    }

    [HarmonyPatch]
    public static class InteractionInjectPatch
    {
        private static MethodBase TargetMethod()
        {
            var m = AccessTools.Method(typeof(GamePlayerOwner), "InteractionsChangedHandler");
            if (m == null) throw new MissingMethodException("GamePlayerOwner.InteractionsChangedHandler 未找到");
            return m;
        }

        [HarmonyPostfix]
        public static void Postfix(GamePlayerOwner __instance)
        {
            try
            {
                if (!Plugin.EnableBuffer.Value) return;
                Player my = GamePlayerOwner.MyPlayer;
                if (my == null) return;

                if (!ExfilBufferBehaviour.Buffering.ContainsKey(my.Id)
                    && !ExfilBufferBehaviour.Opening.ContainsKey(my.Id))
                    return;

                var state = __instance.AvailableInteractionState;
                if (state == null) return;
                var original = state.Value;
                if (original != null && original.Actions != null && original.Actions.Count > 0)
                    return;

                state.Value = ExfilBufferBehaviour.GetInteractionState();
            }
            catch (Exception ex)
            {
                Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] InteractionInjectPatch 异常: {ex}");
            }
        }
    }
}
