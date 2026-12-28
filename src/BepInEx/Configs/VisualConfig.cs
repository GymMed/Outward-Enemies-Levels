using BepInEx;
using BepInEx.Configuration;

namespace OutwardEnemiesLevels.BepInEx.Configs
{
    public static class VisualConfig
    {
        public static ConfigEntry<float> ScalePerLevel;
        public static ConfigEntry<bool> ScaleCharacterController;
        public static ConfigEntry<bool> EnableTint;
        public static ConfigEntry<float> TintIntensityPerLevel;
        public static ConfigEntry<StarAlignmentOption> StarAlignment;
        public static ConfigEntry<float> StarVerticalOffset;
        public static ConfigEntry<bool> DeepTintScan;

        public static void Init(BaseUnityPlugin plugin)
        {
            ScalePerLevel = plugin.Config.Bind(
                "Visuals",
                "ScalePerLevel",
                0.1f,
                "Size scale increase per absolute star level. Applied as an increase only (never shrinks model size). Default 0.1 = +10% per star (level 1 => 1.1x).");

            ScaleCharacterController = plugin.Config.Bind(
                "Visuals",
                "ScaleCharacterController",
                false,
                "Also scale CharacterController height/radius/center/stepOffset to match the visual scale. Default false (recommended) because Unity already scales CharacterController with transform.localScale; enabling this can double-scale and cause floating/sinking or missed attacks at high/low levels.");

            EnableTint = plugin.Config.Bind(
                "Visuals",
                "EnableTint",
                true,
                "Enable element tinting on enemy visuals and the level star icon.");

            TintIntensityPerLevel = plugin.Config.Bind(
                "Visuals",
                "TintIntensityPerLevel",
                0.35f,
                "How much element tint to apply per absolute star level (0-1 range step). Default 0.35 gives strong visible tint.");

            StarAlignment = plugin.Config.Bind(
                "Visuals",
                "StarAlignment",
                StarAlignmentOption.Center,
                "Alignment of level stars on the enemy health bar. Options: Left, Center, Right.");

            StarVerticalOffset = plugin.Config.Bind(
                "Visuals",
                "StarVerticalOffset",
                6f,
                "Vertical offset (anchored Y) for level stars above the enemy health bar. Increase if stars overlap the bar.");

            DeepTintScan = plugin.Config.Bind(
                "Visuals",
                "DeepTintScan",
                false,
                "Also scan component fields/properties for material references when tinting. More thorough but slower; keep disabled unless some FX are not tinted.");
        }
    }
}
