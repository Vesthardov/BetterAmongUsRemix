using BetterAmongUs.Data.Config;
using BetterAmongUs.Generated;
using BetterAmongUs.Utilities;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BetterAmongUs.Modules;

internal static class Translator
{
    internal static Dictionary<string, int> TranslateIdLookup = [];
    internal static Dictionary<string, Dictionary<int, string>> TranslateMaps = [];
    internal static SupportedLangs? ModLanguageOverride = null;
    private const string ResourcePath = "BetterAmongUs.Resources.Lang";

    internal static void Initialize()
    {
        if (TranslateMaps.Count > 0) return;
        BAUPlugin.Logger.Log("Loading language files...", "Translator");
        LoadLanguages();
        BAUPlugin.Logger.Log("Language files loaded successfully", "Translator");
    }

    private static void LoadLanguages()
    {
        try
        {
            var assembly = BAUPlugin.ModInfo.Assembly;
            var jsonFileNames = GetJsonResourceNames(assembly);

            TranslateMaps = [];

            if (jsonFileNames.Length == 0)
            {
                BAUPlugin.Logger.Error("JSON translation files do not exist.", "Translator");
                return;
            }

            foreach (var jsonFileName in jsonFileNames)
            {
                LoadLanguageFile(assembly, jsonFileName);
            }

            TranslateIdLookup = TranslateIdLookup.OrderBy(kvp => kvp.Value).ToDictionary(kvp => kvp.Key, kvp => kvp.Value);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error($"Error loading languages: {ex}", "Translator");
        }
    }

    private static string[] GetJsonResourceNames(System.Reflection.Assembly assembly)
    {
        return assembly.GetManifestResourceNames()
            .Where(resourceName => resourceName.StartsWith(ResourcePath) && resourceName.EndsWith(".json"))
            .ToArray();
    }

    private static void LoadLanguageFile(System.Reflection.Assembly assembly, string resourceName)
    {
        try
        {
            using var resourceStream = assembly.GetManifestResourceStream(resourceName);
            if (resourceStream == null)
                return;

            using var reader = new StreamReader(resourceStream);
            var jsonContent = reader.ReadToEnd();
            var jsonDictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(jsonContent);

            if (jsonDictionary == null)
            {
                BAUPlugin.Logger.Error($"Failed to deserialize JSON from {resourceName}", "Translator");
                return;
            }

            if (jsonDictionary.TryGetValue("LanguageID", out var languageIdStr) &&
                int.TryParse(languageIdStr, out var languageId))
            {
                jsonDictionary.Remove("LanguageID");
                var name = resourceName[(ResourcePath.Length + 1)..^5];
                TranslateIdLookup[name] = languageId;
                MergeTranslations(TranslateMaps, languageId, jsonDictionary);
            }
            else
            {
                BAUPlugin.Logger.Error($"Invalid JSON format in {resourceName}: Missing or invalid 'LanguageID' field.", "Translator");
            }
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error($"Error loading language file {resourceName}: {ex}", "Translator");
        }
    }

    private static void MergeTranslations(
        Dictionary<string, Dictionary<int, string>> translationMaps,
        int languageId,
        Dictionary<string, string> translations)
    {
        foreach (var (key, value) in translations)
        {
            if (!translationMaps.ContainsKey(key))
            {
                translationMaps[key] = [];
            }

            var processedValue = value.Replace("\\n", "\n").Replace("\\r", "\r");
            translationMaps[key][languageId] = processedValue;
        }
    }

    internal static int GetLanguageIdByName(string name)
    {
        if (TranslateIdLookup.TryGetValue(name, out var id))
        {
            return id;
        }

        return -1;
    }

    internal static string GetString(TranslationStrings.TranslationString translationString, SupportedLangs languageId, bool showInvalid = true)
    {
        var fallbackText = showInvalid ? $"<INVALID:{translationString.Key}>" : translationString.Key;

        try
        {
            if (TranslateMaps.TryGetValue(translationString.Key, out var languageMap))
            {
                var result = GetTranslationFromMap(translationString, languageId, languageMap, showInvalid);
                if (result != null) return result;
            }

            return GetVanillaStringFallback(translationString, fallbackText);
        }
        catch (Exception ex)
        {
            BAUPlugin.Logger.Error($"Error retrieving string [{translationString}]: {ex}", "Translator");
            return fallbackText;
        }
    }

    internal static string GetString(TranslationStrings.TranslationString translationString, string[]? formatting = null, bool useConsoleLanguage = false, bool showInvalid = true, bool vanilla = false)
    {
        if (vanilla)
        {
            string nameToFind = translationString.Key;
            if (Enum.TryParse(nameToFind, out StringNames text))
            {
                return TranslationController.Instance.GetString(text);
            }
            else
            {
                return showInvalid ? $"<INVALID:{nameToFind}> (vanillaStr)" : nameToFind;
            }
        }

        var langId = GetTargetLanguageId(useConsoleLanguage);
        string str = GetString(translationString, langId, showInvalid);
        if (formatting != null)
            str = string.Format(str, formatting);
        return str ?? string.Empty;
    }

    internal static string[] GetStrings(IEnumerable<TranslationStrings.TranslationString> keys, bool console = false, bool showInvalid = true, bool vanilla = false)
    {
        var results = new List<string>();
        foreach (var trans in keys)
        {
            string result = GetString(trans, useConsoleLanguage: console, showInvalid: showInvalid, vanilla: vanilla);
            results.Add(result);
        }
        return [.. results];
    }

    private static string GetTranslationFromMap(TranslationStrings.TranslationString key, SupportedLangs languageId, Dictionary<int, string> languageMap, bool showInvalid)
    {
        if (languageMap.TryGetValue((int)languageId, out var translation) &&
            !string.IsNullOrEmpty(translation))
        {
            if (!IsChineseLanguage(languageId) && ContainsChineseCharacters(translation))
            {
                var chineseTranslation = GetString(key, SupportedLangs.SChinese, showInvalid);
                if (translation == chineseTranslation)
                {
                    return GetEnglishFallback(key);
                }
            }
            return translation;
        }

        return languageId == SupportedLangs.English ? $"*{key}" : GetString(key, SupportedLangs.English, showInvalid);
    }

    private static string GetVanillaStringFallback(TranslationStrings.TranslationString translationString, string fallbackText)
    {
        var matchingStringNames = EnumUtils.GetAllValues<StringNames>()
            .Where(x => x.ToString() == translationString.Key)
            .ToArray();

        return matchingStringNames.Length > 0 ? GetString(matchingStringNames[0]) : fallbackText;
    }

    internal static string GetString(StringNames stringName) =>
        TranslationController.Instance.GetString(stringName, new Il2CppReferenceArray<Il2CppSystem.Object>(0));

    internal static SupportedLangs GetTargetLanguageId(bool useConsoleLanguage = false)
    {
        if (useConsoleLanguage) return SupportedLangs.English;
        if (ModLanguageOverride.HasValue) return ModLanguageOverride.Value;
        if (BAUConfigs.ForceOwnLanguage.Value) return GetUserSystemLanguage();

        return TranslationController.InstanceExists ?
            TranslationController.Instance.currentLanguage.languageID :
            SupportedLangs.English;
    }

    internal static SupportedLangs GetUserSystemLanguage()
    {
        try
        {
            var cultureName = CultureInfo.CurrentUICulture.Name;

            return cultureName switch
            {
                string name when name.StartsWith("zh_CHT") => SupportedLangs.TChinese,
                string name when name.StartsWith("zh") => SupportedLangs.SChinese,
                string name when name.StartsWith("ru") => SupportedLangs.Russian,
                string name when name.StartsWith("en") => SupportedLangs.English,
                _ => TranslationController.Instance.currentLanguage.languageID
            };
        }
        catch
        {
            return SupportedLangs.English;
        }
    }

    private static string ApplyReplacements(string text, Dictionary<string, string> replacements)
    {
        if (replacements == null) return text;

        foreach (var replacement in replacements)
        {
            text = text.Replace(replacement.Key, replacement.Value);
        }
        return text;
    }

    private static string GetEnglishFallback(TranslationStrings.TranslationString key) =>
        GetString(key, SupportedLangs.English);

    private static bool IsChineseLanguage(SupportedLangs languageId) =>
        languageId is SupportedLangs.SChinese or SupportedLangs.TChinese;

    private static bool ContainsChineseCharacters(string text) =>
        Regex.IsMatch(text, @"[\u4e00-\u9fa5]");
}
