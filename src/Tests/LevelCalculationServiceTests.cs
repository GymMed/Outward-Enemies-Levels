using NUnit.Framework;
using OutwardEnemiesLevels.Services;

namespace OutwardEnemiesLevels.Tests
{
    public class LevelCalculationServiceTests
    {
        [Test]
        public void ClampLevel_SwapsMinMax()
        {
            Assert.AreEqual(2, LevelCalculationService.ClampLevel(5, -5, 2));
            Assert.AreEqual(-5, LevelCalculationService.ClampLevel(5, -5, -99));
        }

        [Test]
        public void GetStarChancePercent_HalvesPerStar()
        {
            // base 100 => 1*=100,2*=50,3*=25,4*=12.5,5*=6.25
            Assert.AreEqual(100f, LevelCalculationService.GetStarChancePercent(1, 100f, 0f, 48, 0f), 0.001f);
            Assert.AreEqual(50f, LevelCalculationService.GetStarChancePercent(2, 100f, 0f, 48, 0f), 0.001f);
            Assert.AreEqual(25f, LevelCalculationService.GetStarChancePercent(3, 100f, 0f, 48, 0f), 0.001f);
            Assert.AreEqual(12.5f, LevelCalculationService.GetStarChancePercent(4, 100f, 0f, 48, 0f), 0.001f);
            Assert.AreEqual(6.25f, LevelCalculationService.GetStarChancePercent(5, 100f, 0f, 48, 0f), 0.001f);
        }

        [Test]
        public void RollLevel_RespectsBounds()
        {
            var rng = new System.Random(12345);
            for (int i = 0; i < 200; i++)
            {
                int level = LevelCalculationService.RollLevel(-2, 5, 100f, 100f, 48, 2f, 35f, rng);
                Assert.GreaterOrEqual(level, -2);
                Assert.LessOrEqual(level, 5);
            }
        }

        [Test]
        public void RollLevel_CanProduceHighLevels_WhenBaseHigh()
        {
            var rng = new System.Random(1);
            bool saw5 = false;
            for (int i = 0; i < 500; i++)
            {
                int level = LevelCalculationService.RollLevel(0, 5, 100f, 100f, 48, 10f, 0f, rng);
                if (level == 5) { saw5 = true; break; }
            }
            Assert.IsTrue(saw5, "Expected level 5 to appear with high base chance");
        }

        [Test]
        public void GetScaleMultiplier_GrowsForPositive_AndShrinksForNegative()
        {
            Assert.AreEqual(1.5f, LevelCalculationService.GetScaleMultiplier(5, 0.1f), 0.001f);
            Assert.AreEqual(0.5f, LevelCalculationService.GetScaleMultiplier(-5, 0.1f), 0.001f);
        }

        [Test]
        public void HealthMultiplier_CapsReductionAtConfiguredPercent()
        {
            // 75% max reduction => floor at 0.25
            Assert.AreEqual(0.25f, LevelCalculationService.GetHealthMultiplier(-5, 50f, 75f), 0.001f);
            Assert.AreEqual(0.25f, LevelCalculationService.GetHealthMultiplier(-2, 50f, 75f), 0.001f);
            Assert.AreEqual(0.5f, LevelCalculationService.GetHealthMultiplier(-1, 50f, 75f), 0.001f);
        }

        [Test]
        public void ClampNegativeDelta_CapsPenalty()
        {
            Assert.AreEqual(-15f, LevelCalculationService.ClampNegativeDelta(-30f, 15f), 0.001f);
            Assert.AreEqual(-10f, LevelCalculationService.ClampNegativeDelta(-10f, 15f), 0.001f);
            Assert.AreEqual(5f, LevelCalculationService.ClampNegativeDelta(5f, 15f), 0.001f);
        }
    }
}
