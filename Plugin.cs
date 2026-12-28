using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace ExfilImprovements
{
    [BepInPlugin(PluginsInfo.GUID, PluginsInfo.NAME, PluginsInfo.VERSION)]
    [BepInProcess("EscapeFromTarkov.exe")]
    public class Plugin : BasePlugin
    {
        public static ManualLogSource LogSource;

        public static ConfigEntry<bool> EnableBuffer;
        public static ConfigEntry<float> BufferSeconds;
        public static ConfigEntry<bool> EnableAlwaysOpen;
        public static ConfigEntry<bool> EnableCrossFaction;
        public static ConfigEntry<bool> EnableFlareHint;

        private static GameObject _host;

        public static string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);

        public override void Load()
        {
            LogSource = this.Log;

            CfgLocaleManager.Initialize(Config);

            EnableBuffer = Config.Bind("Exfil", "EnableBuffer", true,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_enable_buffer_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_enable_buffer_name") }));
            BufferSeconds = Config.Bind("Exfil", "BufferSeconds", 3f,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_buffer_seconds_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_buffer_seconds_name") }));
            EnableAlwaysOpen = Config.Bind("Exfil", "EnableAlwaysOpen", true,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_enable_always_open_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_enable_always_open_name") }));
            EnableCrossFaction = Config.Bind("Exfil", "EnableCrossFaction", false,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_enable_cross_faction_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_enable_cross_faction_name") }));
            EnableFlareHint = Config.Bind("Exfil", "EnableFlareHint", true,
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_enable_flare_hint_desc"),
                    null,
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_enable_flare_hint_name") }));

            try
            {
                ClassInjector.RegisterTypeInIl2Cpp(typeof(ExfilBufferBehaviour));
            }
            catch (Exception ex)
            {
                LogSource.LogWarning($"[{PluginsInfo.NAME}] 注入 ExfilBufferBehaviour 失败（重复注册可忽略）: {ex.Message}");
            }

            try
            {
                _host = new GameObject("ExfilImprovementsHost");
                UnityEngine.Object.DontDestroyOnLoad(_host);
                _host.hideFlags = HideFlags.HideAndDontSave;
                var comp = _host.AddComponent(Il2CppType.Of<ExfilBufferBehaviour>());
                if (comp == null)
                {
                    LogSource.LogError($"[{PluginsInfo.NAME}] ExfilBufferBehaviour 挂载失败");
                }
            }
            catch (Exception ex)
            {
                LogSource.LogError($"[{PluginsInfo.NAME}] 创建宿主组件失败: {ex}");
            }

            var harmony = new Harmony(PluginsInfo.GUID);
            var patchTypes = new[]
            {
                typeof(Patches.ExfilBufferPatch),
                typeof(Patches.InteractionInjectPatch),
                typeof(Patches.ExfilUnlockPatch.ExfilInfiltrationPatch),
                typeof(Patches.ExfilUnlockPatch.ScavInfiltrationPatch),
                typeof(Patches.ExfilUnlockPatch.SharedInfiltrationPatch),
                typeof(Patches.ExfilUnlockPatch.RollChancePatch),
                typeof(Patches.ExfilUnlockPatch.ForceOpenPatch),
                typeof(Patches.ExfilUnlockPatch.EligiblePointsPatch),
                typeof(Patches.ExfilUnlockPatch.SetTimeDedupPatch),
                typeof(Patches.ExfilUnlockPatch.LocationTransitGreenPatch),
                typeof(Patches.FlareHintPatch),
                typeof(Patches.FlareEnterHintPatch),
            };

            int ok = 0, fail = 0;
            foreach (var type in patchTypes)
            {
                try
                {
                    harmony.PatchAll(type);
                    ok++;
                    LogSource.LogInfo($"[{PluginsInfo.NAME}] 补丁已挂载: {type.Name}");
                }
                catch (Exception ex)
                {
                    fail++;
                    LogSource.LogError($"[{PluginsInfo.NAME}] 补丁挂载失败 {type.Name}: {ex}");
                }
            }

            LogSource.LogInfo($"[{PluginsInfo.NAME}] 加载完成。补丁成功 {ok}, 失败 {fail}；" +
                $"EnableBuffer={EnableBuffer.Value}，EnableAlwaysOpen={EnableAlwaysOpen.Value}，" +
                $"EnableCrossFaction={EnableCrossFaction.Value}，EnableFlareHint={EnableFlareHint.Value}");
        }
    }
}
