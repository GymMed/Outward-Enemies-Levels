using BepInEx;
using BepInEx.Configuration;

namespace OutwardEnemiesLevels.BepInEx.Configs
{
    public static class EventConfig
    {
        public static ConfigEntry<bool> EnableLevelUpEvent;
        public static ConfigEntry<float> LevelUpEventChancePerCyclePercent;

        public static void Init(BaseUnityPlugin plugin)
        {
            EnableLevelUpEvent = plugin.Config.Bind(
                "Events",
                "EnableLevelUpEvent",
                true,
                "Enable hourly chance to increase an existing enemy's level.");

            LevelUpEventChancePerCyclePercent = plugin.Config.Bind(
                "Events",
                "LevelUpEventChancePerCyclePercent",
                3f,
                "Chance per cycle (percent) for the hourly level-up event. Default 3%.");
        }
    }
}
