using System;
using UnityEngine;

namespace Qarya
{
    /// <summary>The player's settings on this device. The automated playtest keeps its own.</summary>
    public static class Options
    {
        public static event Action Changed;
        static string Key(string name) => SaveFile.FileName == "farm.json" ? name : SaveFile.FileName + name;
        /// <summary>Back to the first values.</summary>
        public static void Forget() { foreach (var n in new[] { "sound", "music", "large", "calm", "clear" }) PlayerPrefs.DeleteKey(Key(n)); }

        static float Get(string name, float otherwise) => PlayerPrefs.GetFloat(Key(name), otherwise);

        static void Set(string name, float value)
        {
            PlayerPrefs.SetFloat(Key(name), value);
            Changed?.Invoke();
        }

        public static float Sound { get => Get("sound", 0.8f); set => Set("sound", Mathf.Clamp01(value)); }
        public static float Music { get => Get("music", 0.7f); set => Set("music", Mathf.Clamp01(value)); }
        public static bool LargeText { get => Get("large", 0) > 0; set => Set("large", value ? 1 : 0); }
        public static bool Calm { get => Get("calm", 0) > 0; set => Set("calm", value ? 1 : 0); }
        public static bool ClearColors { get => Get("clear", 0) > 0; set => Set("clear", value ? 1 : 0); }
    }
}
