using BepInEx;
using BepInEx.Configuration;

namespace OutwardEnemiesLevels.BepInEx.Configs
{
    public static class StatScalingConfig
    {
        public static ConfigEntry<float> HealthPercentPerLevel;
        public static ConfigEntry<float> MaxHealthReductionPercent;
        public static ConfigEntry<float> MinHealthFlat;
        public static ConfigEntry<float> ImpactResistancePerLevel;
        public static ConfigEntry<float> MaxStabilityReduction;
        public static ConfigEntry<float> DamagePerLevel;
        public static ConfigEntry<float> DamagePerLevelShrink;
        public static ConfigEntry<float> DamageProtectionPerLevel;
        public static ConfigEntry<float> DamageResistancePerLevel;
        public static ConfigEntry<float> OppositeDamageResistancePerLevel;
        public static ConfigEntry<float> NeutralResistanceTowardCapPerLevel;
        public static ConfigEntry<float> NeutralResistanceCap;
        public static ConfigEntry<float> MaxDefenseReduction;
        public static ConfigEntry<float> OppositeDefensePenaltyRatio;

        public static void Init(BaseUnityPlugin plugin)
        {
            HealthPercentPerLevel = plugin.Config.Bind(
                "Stats",
                "HealthPercentPerLevel",
                50f,
                "Max health change per star level in percent. Growth adds, shrink subtracts. Default 50 = +50% HP per growth star.");

            MaxHealthReductionPercent = plugin.Config.Bind(
                "Stats",
                "MaxHealthReductionPercent",
                75f,
                "Maximum total health reduction for under-leveled enemies (percent). 75 means health can drop to at most 25% of base. Under-levels below that floor do not reduce health further.");

            MinHealthFlat = plugin.Config.Bind(
                "Stats",
                "MinHealthFlat",
                75f,
                "Flat minimum max-health floor for under-leveled enemies. Final health will not drop below this value (and also respects MaxHealthReductionPercent).");

            ImpactResistancePerLevel = plugin.Config.Bind(
                "Stats",
                "ImpactResistancePerLevel",
                10f,
                "Impact resistance (stability) change per star level. Growth adds, shrink subtracts. Default 10.");

            MaxStabilityReduction = plugin.Config.Bind(
                "Stats",
                "MaxStabilityReduction",
                15f,
                "Maximum total stability/impact resistance reduction for under-leveled enemies. Default 15.");

            DamagePerLevel = plugin.Config.Bind(
                "Stats",
                "DamagePerLevel",
                1f,
                "Damage bonus of the enemy's element type per growth star level (raw stat points). 1 = +1 per level (lvl4 => +4, lvl5 => +5). Default 1.");

            DamagePerLevelShrink = plugin.Config.Bind(
                "Stats",
                "DamagePerLevelShrink",
                0.1f,
                "Damage penalty of the enemy's element type per under-level (shrink) star (raw stat points). 0.1 = -0.1 per under-level. Default 0.1.");

            DamageProtectionPerLevel = plugin.Config.Bind(
                "Stats",
                "DamageProtectionPerLevel",
                1f,
                "Defense/protection bonus of the enemy's element type per star level. Growth adds, shrink subtracts. Default 1.");

            DamageResistancePerLevel = plugin.Config.Bind(
                "Stats",
                "DamageResistancePerLevel",
                7f,
                "Damage resistance bonus (percent points, e.g. 7 = +7 resistance) of the enemy's element type per star level. Growth adds, shrink subtracts. Default 7.");

            OppositeDamageResistancePerLevel = plugin.Config.Bind(
                "Stats",
                "OppositeDamageResistancePerLevel",
                3.5f,
                "Resistance penalty per level applied to the opposite element (weakness). Default 3.5.");

            NeutralResistanceTowardCapPerLevel = plugin.Config.Bind(
                "Stats",
                "NeutralResistanceTowardCapPerLevel",
                0f,
                "Per-level amount to move neutral (non-assigned, non-opposite) resistances that are BELOW NeutralResistanceCap upward toward it. Uses original baseline so reset is reversible. 0 disables. Default 0.");

            NeutralResistanceCap = plugin.Config.Bind(
                "Stats",
                "NeutralResistanceCap",
                0f,
                "Target cap for neutral resistance normalization. Only values below this cap are moved upward toward it (by NeutralResistanceTowardCapPerLevel per level). Default 0.");

            MaxDefenseReduction = plugin.Config.Bind(
                "Stats",
                "MaxDefenseReduction",
                35f,
                "Maximum total defense/resistance reduction for under-leveled enemies (applied as cap on negative deltas). Default 35. Under-leveled enemies never receive positive defense/resistance bonuses.");

            OppositeDefensePenaltyRatio = plugin.Config.Bind(
                "Stats",
                "OppositeDefensePenaltyRatio",
                0.5f,
                "When an element gets defense bonus, its opposite element gets -(bonus * ratio) defense penalty. Default 0.5 (7 => -3.5).");
        }
    }
}
