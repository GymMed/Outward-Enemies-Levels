using NUnit.Framework;
using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Services.LootIntegration;

namespace OutwardEnemiesLevels.Tests
{
    public class EnemyLootRuleBuilderTests
    {
        [Test]
        public void Underlevel_UsesChanceBudgetPercent_LinearCapped()
        {
            var data = new EnemyLevelData { EnemyUid = "u1", Level = -2, ElementType = (int)DamageType.Types.Fire };
            EnemyLootPlan plan = EnemyLootRuleBuilder.Build(data, new EnemyStatusRemapProfile());
            Assert.IsTrue(plan.ApplyUnderlevelRemoval);
            Assert.AreEqual(20f, plan.UnderlevelRemovalPercent);
        }

        [Test]
        public void Underlevel_IsCappedToMax()
        {
            var data = new EnemyLevelData { EnemyUid = "u1", Level = -99, ElementType = (int)DamageType.Types.Fire };
            EnemyLootPlan plan = EnemyLootRuleBuilder.Build(data, new EnemyStatusRemapProfile());
            Assert.IsTrue(plan.ApplyUnderlevelRemoval);
            Assert.LessOrEqual(plan.UnderlevelRemovalPercent, 90f);
        }

        [Test]
        public void Level1_HasBaseBundle()
        {
            var data = new EnemyLevelData { EnemyUid = "u1", Level = 1, ElementType = (int)DamageType.Types.Fire };
            EnemyLootPlan plan = EnemyLootRuleBuilder.Build(data, new EnemyStatusRemapProfile());
            Assert.IsFalse(plan.ApplyUnderlevelRemoval);
            Assert.IsTrue(plan.BonusDrops.Count >= 7); // incense, particle, table, pillar, root, tourmaline, quartz
            Assert.IsTrue(plan.BonusDrops.Exists(d => d.ItemId == EnemyLootCatalog.EnchantmentTableItemId && d.DropChance == 1));
            Assert.IsTrue(plan.BonusDrops.Exists(d => d.ItemId == EnemyLootCatalog.TourmalineItemId && d.DropChance == 5));
            Assert.IsTrue(plan.BonusDrops.Exists(d => d.ItemId == EnemyLootCatalog.PurifyingQuartzItemId && d.DropChance == 5));
        }

        [Test]
        public void Level2_MultipliesBundleBy50Percent()
        {
            var data = new EnemyLevelData { EnemyUid = "u1", Level = 2, ElementType = (int)DamageType.Types.Fire };
            EnemyLootPlan plan = EnemyLootRuleBuilder.Build(data, new EnemyStatusRemapProfile());
            var incense = plan.BonusDrops.Find(d => d.ItemId == EnemyLootCatalog.GetIncenseItemIdForElement(DamageType.Types.Fire));
            Assert.NotNull(incense);
            Assert.AreEqual(8, incense.DropChance); // 5 * 1.5 = 7.5 => 8
        }

        [Test]
        public void Element_MapsToParticleAndIncense()
        {
            Assert.AreEqual(EnemyLootCatalog.ParticleFireItemId, EnemyLootCatalog.GetElementalParticleItemId(DamageType.Types.Fire));
            Assert.AreEqual(EnemyLootCatalog.ParticleIceItemId, EnemyLootCatalog.GetElementalParticleItemId(DamageType.Types.Frost));
            Assert.AreEqual(EnemyLootCatalog.ParticleLightElectricItemId, EnemyLootCatalog.GetElementalParticleItemId(DamageType.Types.Electric));
            Assert.AreEqual(EnemyLootCatalog.ParticleDecayItemId, EnemyLootCatalog.GetElementalParticleItemId(DamageType.Types.Decay));
            Assert.AreEqual(EnemyLootCatalog.ParticleEtherealItemId, EnemyLootCatalog.GetElementalParticleItemId(DamageType.Types.Ethereal));

            Assert.AreEqual(EnemyLootCatalog.IncenseChrysalis, EnemyLootCatalog.GetIncenseItemIdForElement(DamageType.Types.Fire));
            Assert.AreEqual(EnemyLootCatalog.IncenseApollo, EnemyLootCatalog.GetIncenseItemIdForElement(DamageType.Types.Electric));
        }

        [Test]
        public void LegacyTierChance_IsTiered_AndGrowsAfter5()
        {
            Assert.AreEqual(0f, EnemyLootRuleBuilder.GetLegacyTierChance(2));
            Assert.AreEqual(10f, EnemyLootRuleBuilder.GetLegacyTierChance(3));
            Assert.AreEqual(15f, EnemyLootRuleBuilder.GetLegacyTierChance(4));
            Assert.AreEqual(20f, EnemyLootRuleBuilder.GetLegacyTierChance(5));
            Assert.AreEqual(25f, EnemyLootRuleBuilder.GetLegacyTierChance(6));
        }

        [Test]
        public void LegacyCheapCap_AppliesForLevel3_AndForNoSwitchAtLevel4Plus()
        {
            Assert.IsTrue(EnemyLootRuleBuilder.ShouldCapLegacyToCheapPool(3, true));
            Assert.IsTrue(EnemyLootRuleBuilder.ShouldCapLegacyToCheapPool(3, false));
            Assert.IsFalse(EnemyLootRuleBuilder.ShouldCapLegacyToCheapPool(4, true));
            Assert.IsTrue(EnemyLootRuleBuilder.ShouldCapLegacyToCheapPool(4, false));
            Assert.IsFalse(EnemyLootRuleBuilder.ShouldCapLegacyToCheapPool(5, true));
            Assert.IsTrue(EnemyLootRuleBuilder.ShouldCapLegacyToCheapPool(5, false));
        }
    }
}
