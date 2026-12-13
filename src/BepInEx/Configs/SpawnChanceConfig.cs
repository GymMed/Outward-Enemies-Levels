using BepInEx;
using BepInEx.Configuration;

namespace OutwardEnemiesLevels.BepInEx.Configs
{
    public static class SpawnChanceConfig
    {
        public static ConfigEntry<float> BaseStarChancePercent;
        public static ConfigEntry<int> ChanceGrowthWindowDays;
        public static ConfigEntry<float> ChanceGrowthPerWeekPercent;

        public static void Init(BaseUnityPlugin plugin)
        {
            BaseStarChancePercent = plugin.Config.Bind(
                "Spawn Chance",
                "BaseStarChancePercent",
                100f,
                "Base chance for 1 star at day 0. Each additional star divides chance by 2 (1*=10%, 2*=5%, 3*=2.5% by default).");

            ChanceGrowthWindowDays = plugin.Config.Bind(
                "Spawn Chance",
                "ChanceGrowthWindowDays",
                48,
                "Number of in-game days over which star chance ramps up to its maximum. After this, chance stays at max.");

            ChanceGrowthPerWeekPercent = plugin.Config.Bind(
                "Spawn Chance",
                "ChanceGrowthPerWeekPercent",
                2f,
                "Additional percentage points added to 1-star chance per in-game week, until the growth window is reached.");
        }
    }
}
