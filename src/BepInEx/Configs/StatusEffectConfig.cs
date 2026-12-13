using BepInEx;
using BepInEx.Configuration;

namespace OutwardEnemiesLevels.BepInEx.Configs
{
    public static class StatusEffectConfig
    {
        public static ConfigEntry<bool> ScaleStatusBuildupByLevel;
        public static ConfigEntry<float> StatusBuildupPercentPerLevel;
        public static ConfigEntry<bool> RemapElementalStatuses;
        public static ConfigEntry<float> DoTComboRequiredBuildupMultiplier;
        public static ConfigEntry<float> DoTComboMainBuildupMultiplier;

        public static void Init(BaseUnityPlugin plugin)
        {
            ScaleStatusBuildupByLevel = plugin.Config.Bind(
                "Status Effects",
                "ScaleStatusBuildupByLevel",
                true,
                "Scale status effect buildup inflicted by leveled enemies based on their level.");

            StatusBuildupPercentPerLevel = plugin.Config.Bind(
                "Status Effects",
                "StatusBuildupPercentPerLevel",
                25f,
                "Percent buildup change per star level for leveled enemies (e.g. 25 = +25% per growth star, -25% per shrink star).");

            RemapElementalStatuses = plugin.Config.Bind(
                "Status Effects",
                "RemapElementalStatuses",
                true,
                "When a leveled enemy's assigned element differs from a status effect's element, try to remap the status to the matching element (same polarity). Uses a built-in map + debug diagnostics.");

            DoTComboRequiredBuildupMultiplier = plugin.Config.Bind(
                "Status Effects",
                "DoTComboRequiredBuildupMultiplier",
                0.5f,
                "For Frost/Electric DoT combo remap (Blaze/HolyBlaze + Burning): buildup-per-hit multiplier for the required status (Burning). Applied on top of normal level buildup scaling. 0.5 = half buildup per hit (2x slower), 2.0 = double per hit (2x faster).");

            DoTComboMainBuildupMultiplier = plugin.Config.Bind(
                "Status Effects",
                "DoTComboMainBuildupMultiplier",
                0.5f,
                "For Frost/Electric DoT combo remap (Blaze/HolyBlaze + Burning): buildup-per-hit multiplier for the dependent/main status (Blaze/HolyBlaze). Applied on top of normal level buildup scaling. 0.5 = half buildup per hit (2x slower), 2.0 = double per hit (2x faster).");
        }
    }
}
