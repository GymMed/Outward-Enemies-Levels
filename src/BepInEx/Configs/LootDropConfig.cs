using BepInEx;
using BepInEx.Configuration;

namespace OutwardEnemiesLevels.BepInEx.Configs
{
    public static class LootDropConfig
    {
        public static ConfigEntry<bool> EnableLootIntegration;
        public static ConfigEntry<bool> EnableUnderlevelDropRemoval;
        public static ConfigEntry<float> UnderlevelRemovalPerStarPercent;
        public static ConfigEntry<float> UnderlevelRemovalMaxPercent;

        public static ConfigEntry<bool> EnableGrowthBonusDrops;
        public static ConfigEntry<float> Lvl1IncenseChancePercent;
        public static ConfigEntry<float> Lvl1ElementalParticleChancePercent;
        public static ConfigEntry<float> Lvl1EnchantmentTableChancePercent;
        public static ConfigEntry<float> Lvl1PillarChancePercent;
        public static ConfigEntry<float> Lvl1RootsChancePercent;
        public static ConfigEntry<float> Lvl1TourmalineChancePercent;
        public static ConfigEntry<float> Lvl1PurifyingQuartzChancePercent;
        public static ConfigEntry<int> Lvl1PillarMinCount;
        public static ConfigEntry<int> Lvl1PillarMaxCount;
        public static ConfigEntry<int> Lvl1RootsMinCount;
        public static ConfigEntry<int> Lvl1RootsMaxCount;
        public static ConfigEntry<int> Lvl1IncenseMinCount;
        public static ConfigEntry<int> Lvl1IncenseMaxCount;
        public static ConfigEntry<float> Lvl2BonusChanceMultiplier;
        public static ConfigEntry<float> ExtraLevelBonusChancePercent;

        public static ConfigEntry<bool> EnableLegacyDrops;
        public static ConfigEntry<float> LegacyChanceLvl3Percent;
        public static ConfigEntry<float> LegacyChanceLvl4Percent;
        public static ConfigEntry<float> LegacyChanceLvl5Percent;
        public static ConfigEntry<float> LegacyChancePerExtraLevelPercent;
        public static ConfigEntry<int> LegacyEasyMaxSilverValue;

        public static void Init(BaseUnityPlugin plugin)
        {
            EnableLootIntegration = plugin.Config.Bind("Loot Integration", "EnableLootIntegration", true,
                "Publish loot add/remove requests to OutwardLootManager for leveled enemies. Requires OutwardLootManager installed.");

            EnableUnderlevelDropRemoval = plugin.Config.Bind("Loot Integration", "EnableUnderlevelDropRemoval", true,
                "Remove original drops for under-leveled enemies.");
            UnderlevelRemovalPerStarPercent = plugin.Config.Bind("Loot Integration", "UnderlevelRemovalPerStarPercent", 10f,
                "Chance-budget removal percent per underlevel star (weight-based). 10 = -10% per star.");
            UnderlevelRemovalMaxPercent = plugin.Config.Bind("Loot Integration", "UnderlevelRemovalMaxPercent", 90f,
                "Maximum removal percent for underleveled enemies. Keeps at least some drops.");

            EnableGrowthBonusDrops = plugin.Config.Bind("Loot Integration", "EnableGrowthBonusDrops", true,
                "Add bonus drops for leveled (growth) enemies.");
            Lvl1IncenseChancePercent = plugin.Config.Bind("Loot Integration", "Lvl1IncenseChancePercent", 5f,
                "Level 1+ bonus: chance to drop an incense (type relative to enemy element).");
            Lvl1ElementalParticleChancePercent = plugin.Config.Bind("Loot Integration", "Lvl1ElementalParticleChancePercent", 5f,
                "Level 1+ bonus: chance to drop an elemental particle matching enemy element.");
            Lvl1EnchantmentTableChancePercent = plugin.Config.Bind("Loot Integration", "Lvl1EnchantmentTableChancePercent", 1f,
                "Level 1+ bonus: chance to drop an enchantment table.");
            Lvl1PillarChancePercent = plugin.Config.Bind("Loot Integration", "Lvl1PillarChancePercent", 3f,
                "Level 1+ bonus: chance to drop an enchantment pillar.");
            Lvl1RootsChancePercent = plugin.Config.Bind("Loot Integration", "Lvl1RootsChancePercent", 3f,
                "Level 1+ bonus: chance to drop Dreamer's Root.");
            Lvl1TourmalineChancePercent = plugin.Config.Bind("Loot Integration", "Lvl1TourmalineChancePercent", 5f,
                "Level 1+ bonus: chance to drop Tourmaline.");
            Lvl1PurifyingQuartzChancePercent = plugin.Config.Bind("Loot Integration", "Lvl1PurifyingQuartzChancePercent", 5f,
                "Level 1+ bonus: chance to drop Purifying Quartz.");
            Lvl1PillarMinCount = plugin.Config.Bind("Loot Integration", "Lvl1PillarMinCount", 1, "Min pillar count.");
            Lvl1PillarMaxCount = plugin.Config.Bind("Loot Integration", "Lvl1PillarMaxCount", 2, "Max pillar count.");
            Lvl1RootsMinCount = plugin.Config.Bind("Loot Integration", "Lvl1RootsMinCount", 1, "Min Dreamer's Root count.");
            Lvl1RootsMaxCount = plugin.Config.Bind("Loot Integration", "Lvl1RootsMaxCount", 2, "Max Dreamer's Root count.");
            Lvl1IncenseMinCount = plugin.Config.Bind("Loot Integration", "Lvl1IncenseMinCount", 1, "Min incense count.");
            Lvl1IncenseMaxCount = plugin.Config.Bind("Loot Integration", "Lvl1IncenseMaxCount", 2, "Max incense count.");
            Lvl2BonusChanceMultiplier = plugin.Config.Bind("Loot Integration", "Lvl2BonusChanceMultiplier", 1.5f,
                "Level 2+ multiplier for the level-1 bonus drop chances (1.5 = +50%).");
            ExtraLevelBonusChancePercent = plugin.Config.Bind("Loot Integration", "ExtraLevelBonusChancePercent", 5f,
                "Per extra level above 5: adds this percent to bonus drop chances (and legacy tier grows separately).");

            EnableLegacyDrops = plugin.Config.Bind("Loot Integration", "EnableLegacyDrops", true,
                "Add legacy item drops for level 3+ enemies.");
            LegacyChanceLvl3Percent = plugin.Config.Bind("Loot Integration", "LegacyChanceLvl3Percent", 10f,
                "Legacy drop chance at level 3 (tiered, not additive with lvl4/5).");
            LegacyChanceLvl4Percent = plugin.Config.Bind("Loot Integration", "LegacyChanceLvl4Percent", 15f,
                "Legacy drop chance at level 4.");
            LegacyChanceLvl5Percent = plugin.Config.Bind("Loot Integration", "LegacyChanceLvl5Percent", 20f,
                "Legacy drop chance at level 5.");
            LegacyChancePerExtraLevelPercent = plugin.Config.Bind("Loot Integration", "LegacyChancePerExtraLevelPercent", 5f,
                "Legacy drop chance increase per level above 5.");
            LegacyEasyMaxSilverValue = plugin.Config.Bind("Loot Integration", "LegacyEasyMaxSilverValue", 100,
                "Max legacy-item sell value (silver) when the cheap-legacy cap applies. Cap applies at level 3, and at level 4+ when the enemy cannot switch DoT/Hex/Debuff. Level 4+ enemies that can switch DoT/Hex/Debuff may drop any legacy item.");
        }
    }
}
