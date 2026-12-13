using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace OutwardEnemiesLevels.BepInEx.Configs
{
    public static class LiveUpdateConfig
    {
        public static ConfigEntry<bool> AutoApplyConfigChanges;
        public static ConfigEntry<float> ConfigApplyDelaySeconds;
        public static ConfigEntry<KeyboardShortcut> ApplyConfigNowKey;
        public static ConfigEntry<KeyboardShortcut> ResetAndRerollNowKey;

        public static void Init(BaseUnityPlugin plugin)
        {
            AutoApplyConfigChanges = plugin.Config.Bind(
                "Live Update",
                "AutoApplyConfigChanges",
                true,
                "Automatically reapply changed enemy level settings to active enemies after a short delay.");

            ConfigApplyDelaySeconds = plugin.Config.Bind(
                "Live Update",
                "ConfigApplyDelaySeconds",
                0.75f,
                "Delay (seconds) before auto-applying config changes. Debounces slider changes to avoid stutter.");

            ApplyConfigNowKey = plugin.Config.Bind(
                "Live Update",
                "ApplyConfigNowKey",
                new KeyboardShortcut(KeyCode.F10),
                "Hotkey to manually reapply current config to all active leveled enemies.");

            ResetAndRerollNowKey = plugin.Config.Bind(
                "Live Update",
                "ResetAndRerollNowKey",
                new KeyboardShortcut(KeyCode.F11),
                "Hotkey to clear saved/applied enemy levels for the current character and reroll active enemies using current config.");
        }
    }
}
