using BepInEx;
using BepInEx.Configuration;

namespace OutwardEnemiesLevels.BepInEx.Configs
{
    public static class LevelGenerationConfig
    {
        public static ConfigEntry<int> MinLevel;
        public static ConfigEntry<int> MaxLevel;
        public static ConfigEntry<float> ShrinkChancePercent;
        public static ConfigEntry<bool> ExcludeSideLoaderCharacters;

        public static void Init(BaseUnityPlugin plugin)
        {
            MinLevel = plugin.Config.Bind(
                "Levels",
                "MinLevel",
                -5,
                "Minimum enemy level (negative = shrink/weaker, positive = growth/stronger).");

            MaxLevel = plugin.Config.Bind(
                "Levels",
                "MaxLevel",
                5,
                "Maximum enemy level (negative = shrink/weaker, positive = growth/stronger).");

            ShrinkChancePercent = plugin.Config.Bind(
                "Levels",
                "ShrinkChancePercent",
                35f,
                "When a level is rolled, chance (0-100) the level is a shrink (negative/weaker) instead of growth.");

            ExcludeSideLoaderCharacters = plugin.Config.Bind(
                "Levels",
                "ExcludeSideLoaderCharacters",
                true,
                "When true, characters created/spawned by SideLoader SL_Character templates are excluded from enemy level assignment.");
        }
    }
}
