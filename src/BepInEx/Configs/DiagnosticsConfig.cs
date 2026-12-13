using BepInEx;
using BepInEx.Configuration;

namespace OutwardEnemiesLevels.BepInEx.Configs
{
    public static class DiagnosticsConfig
    {
        public static ConfigEntry<bool> VerboseLogging;

        public static void Init(BaseUnityPlugin plugin)
        {
            VerboseLogging = plugin.Config.Bind(
                "Diagnostics",
                "VerboseLogging",
                false,
                "Log detailed level roll/apply decisions. Useful when tuning spawn chance or debugging missing stats.");
        }
    }
}
