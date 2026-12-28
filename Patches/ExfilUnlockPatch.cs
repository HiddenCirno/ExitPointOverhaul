using Comfort.Common;
using CommonAssets.Scripts.Game;
using EFT;
using EFT.Interactive;
using EFT.UI;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace ExfilImprovements.Patches
{
    public static class ExfilUnlockPatch
    {
        [HarmonyPatch]
        public static class ExfilInfiltrationPatch
        {
            private static MethodBase TargetMethod()
            {
                var m = AccessTools.Method(typeof(ExfiltrationPoint), "InfiltrationMatch");
                if (m == null) throw new MissingMethodException("ExfiltrationPoint.InfiltrationMatch 未找到");
                return m;
            }

            public static bool Prefix(ref bool __result)
            {
                if (!Plugin.EnableCrossFaction.Value) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch]
        public static class ScavInfiltrationPatch
        {
            private static MethodBase TargetMethod()
            {
                var m = AccessTools.Method(typeof(ScavExfiltrationPoint), "InfiltrationMatch");
                if (m == null) throw new MissingMethodException("ScavExfiltrationPoint.InfiltrationMatch 未找到");
                return m;
            }

            public static bool Prefix(ref bool __result)
            {
                if (!Plugin.EnableCrossFaction.Value) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch]
        public static class SharedInfiltrationPatch
        {
            private static MethodBase TargetMethod()
            {
                var m = AccessTools.Method(typeof(SharedExfiltrationPoint), "InfiltrationMatch");
                if (m == null) throw new MissingMethodException("SharedExfiltrationPoint.InfiltrationMatch 未找到");
                return m;
            }

            public static bool Prefix(ref bool __result)
            {
                if (!Plugin.EnableCrossFaction.Value) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch]
        public static class RollChancePatch
        {
            private static MethodBase TargetMethod()
            {
                var m = AccessTools.Method(typeof(ExfiltrationController), "RollChance");
                if (m == null) throw new MissingMethodException("ExfiltrationController.RollChance 未找到");
                return m;
            }

            public static bool Prefix(ref bool __result)
            {
                if (!Plugin.EnableAlwaysOpen.Value) return true;
                __result = true;
                return false;
            }
        }

        [HarmonyPatch]
        public static class ForceOpenPatch
        {
            private static MethodBase TargetMethod()
            {
                var m = AccessTools.Method(typeof(ExfiltrationPoint), "Proceed");
                if (m == null) throw new MissingMethodException("ExfiltrationPoint.Proceed 未找到");
                return m;
            }

            public static void Postfix(ExfiltrationPoint __instance, Player __0)
            {
                if (!Plugin.EnableCrossFaction.Value) return;
                Player player = __0;
                if (player == null || __instance == null) return;

                try
                {
                    var unmet = __instance.UnmetRequirements(player);
                    if (unmet != null)
                    {
                        var e = unmet.GetEnumerator();
                        if (e.MoveNext()) return;
                    }

                    if (__instance.Status != EExfiltrationStatus.UncompleteRequirements
                        && __instance.Status != EExfiltrationStatus.NotPresent)
                        return;

                    __instance.SetStatusLogged(EExfiltrationStatus.RegularMode, "ExfilImprovements.ForceOpen");
                }
                catch (Exception ex)
                {
                    Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] ForceOpen 失败: {ex}");
                }
            }
        }

        [HarmonyPatch]
        public static class EligiblePointsPatch
        {
            private static MethodBase TargetMethod()
            {
                var m = AccessTools.Method(typeof(ExfiltrationController), "EligiblePoints",
                    new[] { typeof(string) });
                if (m == null) throw new MissingMethodException("ExfiltrationController.EligiblePoints(string) 未找到");
                return m;
            }

            public static bool Prefix(ExfiltrationController __instance, ref Il2CppReferenceArray<ExfiltrationPoint> __result)
            {
                if (!Plugin.EnableCrossFaction.Value) return true;

                try
                {
                    var all = new List<ExfiltrationPoint>();
                    var seen = new HashSet<int>();

                    if (__instance.ExfiltrationPoints != null)
                    {
                        var arr = __instance.ExfiltrationPoints;
                        for (int i = 0; i < arr.Length; i++)
                        {
                            var p = arr[i];
                            if (p != null && seen.Add(p.GetInstanceID()))
                                all.Add(p);
                        }
                    }

                    if (__instance.ScavExfiltrationPoints != null)
                    {
                        var arr = __instance.ScavExfiltrationPoints;
                        for (int i = 0; i < arr.Length; i++)
                        {
                            var s = arr[i];
                            if (s == null) continue;
                            if (seen.Add(s.GetInstanceID()))
                                all.Add(s);
                            if (s.Status == EExfiltrationStatus.NotPresent)
                            {
                                try
                                {
                                    s.SetStatusLogged(EExfiltrationStatus.RegularMode, "ExfilImprovements.OList");
                                }
                                catch (Exception)
                                {
                                }
                            }
                        }
                    }

                    __result = new Il2CppReferenceArray<ExfiltrationPoint>(all.ToArray());
                    return false;
                }
                catch (Exception ex)
                {
                    Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] EligiblePoints 失败: {ex}");
                    return true;
                }
            }
        }

        [HarmonyPatch]
        public static class SetTimeDedupPatch
        {
            private static MethodBase TargetMethod()
            {
                var t = typeof(ExtractionTimersPanel);
                foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Instance))
                {
                    if (m.Name == "SetTime" && m.GetParameters().Length == 5)
                        return m;
                }
                throw new MissingMethodException("ExtractionTimersPanel.SetTime(5 args) 未找到");
            }

            public static void Prefix(ref Il2CppReferenceArray<ExfiltrationPoint> __3)
            {
                try
                {
                    var points = __3;
                    if (points == null || points.Length < 2) return;

                    var seen = new HashSet<string>();
                    var list = new List<ExfiltrationPoint>();
                    for (int i = 0; i < points.Length; i++)
                    {
                        var p = points[i];
                        if (p == null || p.Settings == null) continue;
                        if (seen.Add(p.Settings.Name))
                            list.Add(p);
                    }

                    __3 = new Il2CppReferenceArray<ExfiltrationPoint>(list.ToArray());
                }
                catch (Exception ex)
                {
                    Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] SetTimeDedup 失败: {ex}");
                }
            }
        }

        [HarmonyPatch]
        public static class LocationTransitGreenPatch
        {
            private const float MIN_ALPHA = 0.5f;
            private static readonly Dictionary<int, Color> _originalColors = new Dictionary<int, Color>();
            private static readonly Dictionary<int, Image> _coloredImages = new Dictionary<int, Image>();

            private static MethodBase TargetMethod()
            {
                var m = AccessTools.Method(typeof(LocationTransitTimerPanel), "Show");
                if (m == null) throw new MissingMethodException("LocationTransitTimerPanel.Show 未找到");
                return m;
            }

            public static void Postfix(LocationTransitTimerPanel __instance)
            {
                try
                {
                    if (!ExfilBufferBehaviour.IsBufferCountdownShown) return;
                    ExfilBufferBehaviour.IsBufferCountdownShown = false;

                    GameUI ui = MonoBehaviourSingleton<GameUI>.Instance;
                    if (ui == null || ui.BattleUiPanelExitTrigger == null) return;

                    Color exfilGreen = ui.BattleUiPanelExitTrigger._countdownColor;
                    var images = __instance.GetComponentsInChildren(Il2CppType.Of<Image>(), true);
                    if (images == null) return;
                    for (int i = 0; i < images.Length; i++)
                    {
                        var comp = images[i];
                        if (comp == null || comp.Pointer == IntPtr.Zero) continue;
                        var img = comp.TryCast<Image>();
                        if (img == null || img.color.a < MIN_ALPHA) continue;

                        int id = img.GetInstanceID();
                        if (!_originalColors.ContainsKey(id))
                        {
                            _originalColors[id] = img.color;
                            _coloredImages[id] = img;
                        }
                        img.color = exfilGreen;
                    }
                }
                catch (Exception ex)
                {
                    Plugin.LogSource?.LogError($"[{PluginsInfo.NAME}] LocationTransitGreenPatch 失败: {ex}");
                }
            }

            public static void RestoreColors()
            {
                foreach (KeyValuePair<int, Image> kv in _coloredImages)
                {
                    if (kv.Value != null && kv.Value.Pointer != IntPtr.Zero
                        && _originalColors.TryGetValue(kv.Key, out Color original))
                    {
                        kv.Value.color = original;
                    }
                }
                _originalColors.Clear();
                _coloredImages.Clear();
            }
        }
    }
}
