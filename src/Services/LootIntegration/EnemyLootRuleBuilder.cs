using System;
using System.Collections.Generic;
using OutwardEnemiesLevels.BepInEx.Configs;
using OutwardEnemiesLevels.Models;

namespace OutwardEnemiesLevels.Services.LootIntegration
{
    public static class EnemyLootRuleBuilder
    {
        public static EnemyLootPlan Build(EnemyLevelData data, EnemyStatusRemapProfile remapProfile)
        {
            var plan = new EnemyLootPlan();
            if (data == null) return plan;

            int level = data.Level;
            if (level < 0)
            {
                if (IsEnabled(LootDropConfig.EnableUnderlevelDropRemoval, true))
                {
                    float perStar = LootDropConfig.UnderlevelRemovalPerStarPercent != null ? LootDropConfig.UnderlevelRemovalPerStarPercent.Value : 10f;
                    float max = LootDropConfig.UnderlevelRemovalMaxPercent != null ? LootDropConfig.UnderlevelRemovalMaxPercent.Value : 90f;
                    float pct = Math.Abs(level) * perStar;
                    if (pct < 0f) pct = 0f;
                    if (pct > max) pct = max;
                    if (max > 99f) max = 99f; // always leave something
                    if (pct > max) pct = max;
                    plan.ApplyUnderlevelRemoval = pct > 0f;
                    plan.UnderlevelRemovalPercent = pct;
                }
                return plan;
            }

            if (level == 0) return plan;
            if (!IsEnabled(LootDropConfig.EnableGrowthBonusDrops, true))
                return plan;

            float multiplier = 1f;
            if (level >= 2)
            {
                float lvl2 = LootDropConfig.Lvl2BonusChanceMultiplier != null ? LootDropConfig.Lvl2BonusChanceMultiplier.Value : 1.5f;
                if (lvl2 < 0f) lvl2 = 0f;
                multiplier = lvl2;
            }

            float extraLevelBonus = 0f;
            if (level > 5)
            {
                float perExtra = LootDropConfig.ExtraLevelBonusChancePercent != null ? LootDropConfig.ExtraLevelBonusChancePercent.Value : 5f;
                extraLevelBonus = (level - 5) * perExtra;
            }

            DamageType.Types element = (DamageType.Types)data.ElementType;
            AddBaseBundle(plan.BonusDrops, element, multiplier, extraLevelBonus);
            AddLegacyDrop(plan.BonusDrops, data, remapProfile, level);
            return plan;
        }

        private static void AddBaseBundle(List<EnemyLootDropSpec> drops, DamageType.Types element, float multiplier, float extraLevelBonus)
        {
            int incenseId = EnemyLootCatalog.GetIncenseItemIdForElement(element);
            int particleId = EnemyLootCatalog.GetElementalParticleItemId(element);

            AddChanceDrop(drops, incenseId,
                ScaleChance(LootDropConfig.Lvl1IncenseChancePercent, 5f, multiplier, extraLevelBonus),
                GetInt(LootDropConfig.Lvl1IncenseMinCount, 1), GetInt(LootDropConfig.Lvl1IncenseMaxCount, 2));

            if (particleId > 0)
                AddChanceDrop(drops, particleId,
                    ScaleChance(LootDropConfig.Lvl1ElementalParticleChancePercent, 5f, multiplier, extraLevelBonus), 1, 1);

            AddChanceDrop(drops, EnemyLootCatalog.EnchantmentTableItemId,
                ScaleChance(LootDropConfig.Lvl1EnchantmentTableChancePercent, 1f, multiplier, extraLevelBonus), 1, 1);
            AddChanceDrop(drops, EnemyLootCatalog.EnchantmentPillarItemId,
                ScaleChance(LootDropConfig.Lvl1PillarChancePercent, 3f, multiplier, extraLevelBonus),
                GetInt(LootDropConfig.Lvl1PillarMinCount, 1), GetInt(LootDropConfig.Lvl1PillarMaxCount, 2));
            AddChanceDrop(drops, EnemyLootCatalog.DreamersRootItemId,
                ScaleChance(LootDropConfig.Lvl1RootsChancePercent, 3f, multiplier, extraLevelBonus),
                GetInt(LootDropConfig.Lvl1RootsMinCount, 1), GetInt(LootDropConfig.Lvl1RootsMaxCount, 2));
            AddChanceDrop(drops, EnemyLootCatalog.TourmalineItemId,
                ScaleChance(LootDropConfig.Lvl1TourmalineChancePercent, 5f, multiplier, extraLevelBonus), 1, 1);
            AddChanceDrop(drops, EnemyLootCatalog.PurifyingQuartzItemId,
                ScaleChance(LootDropConfig.Lvl1PurifyingQuartzChancePercent, 5f, multiplier, extraLevelBonus), 1, 1);
        }

        private static void AddLegacyDrop(List<EnemyLootDropSpec> drops, EnemyLevelData data, EnemyStatusRemapProfile remapProfile, int level)
        {
            if (!IsEnabled(LootDropConfig.EnableLegacyDrops, true)) return;
            if (level < 3) return;

            float chance = GetLegacyTierChance(level);
            if (chance <= 0f) return;

            bool canSwitch = remapProfile != null && remapProfile.CanSwitchDoTHexDebuff;
            bool capToCheap = ShouldCapLegacyToCheapPool(level, canSwitch);
            int maxSilver = capToCheap ? GetInt(LootDropConfig.LegacyEasyMaxSilverValue, 100) : 0;

            List<int> candidates = LegacyItemCatalogService.GetLegacyCandidates(maxSilver);
            if (candidates == null || candidates.Count == 0)
            {
                // Fallback: if strict filter yields none, try no-cap only when cap was not required.
                if (!capToCheap) candidates = LegacyItemCatalogService.GetLegacyCandidates(0);
            }
            if (candidates == null || candidates.Count == 0) return;

            int itemId = PickStable(candidates, data != null ? data.EnemyUid : null, level);
            if (itemId <= 0) return;
            AddChanceDrop(drops, itemId, chance, 1, 1);
        }

        /// <summary>
        /// Legacy cheap-pool cap rule:
        /// - level 3: always capped to cheap legacy (&lt; max silver)
        /// - level 4+: capped only when enemy cannot switch DoT/Hex/Debuff (easy enemy); if it can switch, any legacy allowed
        /// </summary>
        public static bool ShouldCapLegacyToCheapPool(int level, bool canSwitchDoTHexDebuff)
        {
            if (level <= 2) return false;
            if (level == 3) return true;
            return !canSwitchDoTHexDebuff;
        }

        public static float GetLegacyTierChance(int level)
        {
            if (level < 3) return 0f;
            float chance;
            if (level == 3) chance = GetFloat(LootDropConfig.LegacyChanceLvl3Percent, 10f);
            else if (level == 4) chance = GetFloat(LootDropConfig.LegacyChanceLvl4Percent, 15f);
            else chance = GetFloat(LootDropConfig.LegacyChanceLvl5Percent, 20f);

            if (level > 5)
            {
                float perExtra = GetFloat(LootDropConfig.LegacyChancePerExtraLevelPercent, 5f);
                chance += (level - 5) * perExtra;
            }
            if (chance < 0f) chance = 0f;
            if (chance > 100f) chance = 100f;
            return chance;
        }

        private static int PickStable(List<int> candidates, string uid, int level)
        {
            if (candidates == null || candidates.Count == 0) return 0;
            unchecked
            {
                int hash = 17;
                if (!string.IsNullOrEmpty(uid))
                {
                    for (int i = 0; i < uid.Length; i++)
                        hash = (hash * 31) + uid[i];
                }
                hash = (hash * 31) + level;
                if (hash < 0) hash = -hash;
                return candidates[hash % candidates.Count];
            }
        }

        private static void AddChanceDrop(List<EnemyLootDropSpec> drops, int itemId, float chancePercent, int minCount, int maxCount)
        {
            if (drops == null || itemId <= 0) return;
            int chance = (int)Math.Round(chancePercent);
            if (chance <= 0) return;
            if (chance > 100) chance = 100;
            if (minCount < 1) minCount = 1;
            if (maxCount < minCount) maxCount = minCount;
            drops.Add(new EnemyLootDropSpec { ItemId = itemId, DropChance = chance, MinCount = minCount, MaxCount = maxCount });
        }

        private static float ScaleChance(global::BepInEx.Configuration.ConfigEntry<float> entry, float fallback, float multiplier, float extraLevelBonus)
        {
            float baseChance = entry != null ? entry.Value : fallback;
            float scaled = (baseChance * multiplier) + extraLevelBonus;
            if (scaled < 0f) scaled = 0f;
            if (scaled > 100f) scaled = 100f;
            return scaled;
        }

        private static float GetFloat(global::BepInEx.Configuration.ConfigEntry<float> entry, float fallback) => entry != null ? entry.Value : fallback;
        private static int GetInt(global::BepInEx.Configuration.ConfigEntry<int> entry, int fallback) => entry != null ? entry.Value : fallback;
        private static bool IsEnabled(global::BepInEx.Configuration.ConfigEntry<bool> entry, bool fallback) => entry != null ? entry.Value : fallback;
    }
}
