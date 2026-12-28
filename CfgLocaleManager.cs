using BepInEx.Configuration;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace ExfilImprovements
{
    public static class CfgLocaleManager
    {
        public static ConfigEntry<string> CurrentLanguage;

        private static readonly Dictionary<string, Dictionary<string, string>> _loadedTranslations
            = new Dictionary<string, Dictionary<string, string>>();

        private const string FallbackLangName = "English";

        public static void Initialize(ConfigFile config)
        {
            string dirPath = Path.Combine(Plugin.pluginDir ?? "", "locales");

            _loadedTranslations.Clear();
            List<string> availableLanguages = new List<string>();

            if (Directory.Exists(dirPath))
            {
                string[] jsonFiles = Directory.GetFiles(dirPath, "*.json");
                foreach (string file in jsonFiles)
                {
                    try
                    {
                        string json = File.ReadAllText(file);
                        LocaleData data = JsonSerializer.Deserialize<LocaleData>(json);

                        if (data != null && !string.IsNullOrEmpty(data.Language) && data.Translate != null)
                        {
                            if (_loadedTranslations.TryGetValue(data.Language, out var existing))
                            {
                                foreach (KeyValuePair<string, string> kv in data.Translate)
                                {
                                    existing[kv.Key] = kv.Value;
                                }
                            }
                            else
                            {
                                _loadedTranslations[data.Language] = data.Translate;
                                availableLanguages.Add(data.Language);
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Plugin.LogSource?.LogWarning($"[{PluginsInfo.NAME}] 语言文件加载失败 ({file}): {e.Message}");
                    }
                }
            }

            if (availableLanguages.Count == 0)
            {
                availableLanguages.Add(FallbackLangName);
                _loadedTranslations[FallbackLangName] = new Dictionary<string, string>();
            }

            CurrentLanguage = config.Bind(
                "Language / 语言",
                "Menu Language / 配置菜单语言",
                availableLanguages.Contains(FallbackLangName) ? FallbackLangName : availableLanguages[0],
                new ConfigDescription(
                    CfgLocaleManager.Get("cfg_language_desc"),
                    new AcceptableValueList<string>(availableLanguages.ToArray()),
                    new ConfigurationManagerAttributes { DispName = CfgLocaleManager.Get("cfg_language_name") }
                ));
        }

        public static string Get(string key)
        {
            if (CurrentLanguage != null
                && _loadedTranslations.TryGetValue(CurrentLanguage.Value, out var currentDict)
                && currentDict.TryGetValue(key, out var text))
            {
                return text;
            }

            if (_loadedTranslations.TryGetValue(FallbackLangName, out var fallbackDict)
                && fallbackDict.TryGetValue(key, out var fallbackText))
            {
                return fallbackText;
            }

            return key;
        }
    }
}
