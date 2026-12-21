using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastWatch.Networking.Bootstrap
{
    public static class LocalizationManager
    {
        private const string Preference = "Reserve.Language";
        private static Dictionary<string, string> english, russian, current;
        public static string Language { get; private set; }
        public static event Action LanguageChanged;
        internal static void RefreshHints() => LanguageChanged?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Initialize()
        {
            LanguageChanged = null;
            english = Load("en");
            russian = Load("ru");
            Language = InitialLanguage(PlayerPrefs.GetString(Preference), Application.systemLanguage);
            current = Language == "en" ? english : russian;
            SceneManager.sceneLoaded -= BindScene;
            SceneManager.sceneLoaded += BindScene;
        }

        internal static string InitialLanguage(string saved, SystemLanguage system) =>
            saved is "ru" or "en" ? saved : system == SystemLanguage.Russian ? "ru" : "en";

        private static Dictionary<string, string> Load(string code)
        {
            var asset = Resources.Load<TextAsset>("Localization/" + code);
            return asset ? JsonConvert.DeserializeObject<Dictionary<string, string>>(asset.text) : new();
        }

        private static void BindScene(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var label in root.GetComponentsInChildren<Text>(true))
                {
                    // Scene-authored labels predate the design system: move all of them onto its fonts.
                    OperationsUi.ApplyDefaultFont(label);
                    if (label.text.StartsWith("⟦", StringComparison.Ordinal)) label.SetLocalized(label.text);
                }
        }

        public static void SetLanguage(string code)
        {
            if (code != "ru" && code != "en") throw new ArgumentOutOfRangeException(nameof(code));
            PlayerPrefs.SetString(Preference, code);
            PlayerPrefs.Save();
            if (Language == code) return;
            current = code == "en" ? english : russian;
            Language = code;
            LanguageChanged?.Invoke();
        }

        public static string T(string key)
        {
            if (current == null) Initialize();
            return current.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value)
                ? value : english.TryGetValue(key, out value) ? value : key;
        }

        // Keep composed messages language-neutral until display. A parameter may itself
        // contain references, e.g. ⟦call¦⟦sector⟧¦30⟧. Only authored templates are formatted.
        public static string Resolve(string source)
        {
            if (string.IsNullOrEmpty(source) || !source.Contains('⟦')) return source;
            int offset = 0;
            return Read(source, ref offset, 0, false);
        }

        // Existing scene paths and automation target the original hierarchy names.
        internal static string HierarchyName(string source)
        {
            if (string.IsNullOrEmpty(source) || !source.Contains('⟦')) return source;
            if (russian == null) Initialize();
            int offset = 0;
            return Read(source, ref offset, 0, true);
        }

        private static string Read(string source, ref int offset, int depth, bool hierarchy)
        {
            var result = new StringBuilder();
            while (offset < source.Length)
            {
                char c = source[offset];
                if (depth > 0 && (c == '¦' || c == '⟧')) break;
                offset++;
                if (c != '⟦' || depth >= 16) { result.Append(c); continue; }
                int start = offset;
                while (offset < source.Length && source[offset] != '¦' && source[offset] != '⟧') offset++;
                var key = source.Substring(start, offset - start);
                var template = hierarchy && russian.TryGetValue(key, out var name) ? name : T(key);
                if (!hierarchy)
                {
                    template = key switch
                    {
                        "operationsConsole.spotlights_k" => template.Replace("[K]", "[" + WatchKeys.Label(Bind.Spotlights) + "]"),
                        "common.leave_desk_e" => template.Replace("[E]", "[" + WatchKeys.Label(Bind.Use) + "]"),
                        "common.binoculars_mouse_aim_wheel_zoom" => template.Replace(" E ", " " + WatchKeys.Label(Bind.Use) + " "),
                        "operationsConsole.operations_log_tab" or "operationsFlood.tab_day" or "operationsFlood.close_ntab"
                            or "operationsFlood.spring_floods_cut_off_the" => template.Replace("Tab", WatchKeys.Label(Bind.Journal))
                                .Replace("TAB", WatchKeys.Label(Bind.Journal)),
                        _ => template
                    };
                }
                List<object> args = null;
                while (offset < source.Length && source[offset] == '¦')
                {
                    offset++;
                    args ??= new List<object>();
                    args.Add(Read(source, ref offset, depth + 1, hierarchy));
                }
                if (offset < source.Length) offset++;
                if (args == null) result.Append(template);
                else
                {
                    try { result.AppendFormat(template, args.ToArray()); }
                    catch (FormatException) { result.Append(template); }
                }
            }
            return result.ToString();
        }

        internal static string SourceText(this Text label) =>
            label.TryGetComponent<LocalizedLabel>(out var binding) ? binding.Source : label.text;

        internal static void SetLocalized(this Text label, string source)
        {
            if (!label.TryGetComponent<LocalizedLabel>(out var binding))
            {
                if (string.IsNullOrEmpty(source)) { label.text = ""; return; }
                binding = label.gameObject.AddComponent<LocalizedLabel>();
            }
            binding.Set(label, source);
        }
    }
}
