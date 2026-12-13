using System;
using OutwardEnemyLevels.Services;

namespace EnemyLevelLogicTests
{
    internal static class Program
    {
        private static int _failed;

        static int Main()
        {
            TestStarChance();
            TestRollDeterminismBounds();
            TestHealthAndScale();
#if DEBUG
            TestDebugOnlyCases();
#endif
            Console.WriteLine(_failed == 0 ? "ALL TESTS PASSED" : $"FAILED: {_failed}");
            return _failed == 0 ? 0 : 1;
        }

        private static void Assert(bool condition, string name)
        {
            if (!condition)
            {
                _failed++;
                Console.WriteLine("FAIL: " + name);
            }
            else
            {
                Console.WriteLine("ok: " + name);
            }
        }

        private static void TestStarChance()
        {
            float day0Star1 = LevelCalculationService.GetStarChancePercent(1, 10f, 0f, 48, 0f);
            float day0Star2 = LevelCalculationService.GetStarChancePercent(2, 10f, 0f, 48, 0f);
            float day0Star3 = LevelCalculationService.GetStarChancePercent(3, 10f, 0f, 48, 0f);
            Assert(Math.Abs(day0Star1 - 10f) < 0.001f, "star1 base 10%");
            Assert(Math.Abs(day0Star2 - 5f) < 0.001f, "star2 base 5%");
            Assert(Math.Abs(day0Star3 - 2.5f) < 0.001f, "star3 base 2.5%");

            float grown = LevelCalculationService.GetStarChancePercent(1, 10f, 49f, 48, 2f); // capped at 48 days = 6.857 weeks
            float grownAt48 = LevelCalculationService.GetStarChancePercent(1, 10f, 48f, 48, 2f);
            Assert(Math.Abs(grown - grownAt48) < 0.001f, "growth capped at window");
            Assert(grownAt48 > 10f, "growth increases chance");
        }

        private static void TestRollDeterminismBounds()
        {
            Random rng = new Random(12345);
            for (int i = 0; i < 500; i++)
            {
                int level = LevelCalculationService.RollLevel(-3, 3, 100f, 0f, 48, 0f, 50f, rng);
                Assert(level >= -3 && level <= 3, "level in bounds");
            }

            Random rng2 = new Random(1);
            int alwaysZero = LevelCalculationService.RollLevel(0, 0, 100f, 999f, 48, 10f, 50f, rng2);
            Assert(alwaysZero == 0, "min/max zero returns zero");
        }

        private static void TestHealthAndScale()
        {
            Assert(Math.Abs(LevelCalculationService.GetHealthMultiplier(2, 50f) - 2.0f) < 0.001f, "health +50% per level => 200% at level 2");
            Assert(Math.Abs(LevelCalculationService.GetHealthMultiplier(-1, 50f) - 0.5f) < 0.001f, "shrink halves health at -1");
            Assert(LevelCalculationService.GetScaleMultiplier(-2, 0.05f) > 1.0f, "scale increases for shrink too (abs level)");
            Assert(Math.Abs(LevelCalculationService.GetScaleMultiplier(2, 0.05f) - 1.1f) < 0.001f, "scale +5% per level");
            Assert(Math.Abs(LevelCalculationService.GetScaleMultiplier(1, 0.1f) - 1.1f) < 0.001f, "scale default 1.1 at level 1");
            Assert(Math.Abs(LevelCalculationService.GetScaleMultiplier(3, 0.1f) - 1.3f) < 0.001f, "scale +0.1 per level");
        }

#if DEBUG
        private static void TestDebugOnlyCases()
        {
            // Max stars default scenario (5)
            Random rng = new Random(7);
            for (int i = 0; i < 200; i++)
            {
                int level = LevelCalculationService.RollLevel(-5, 5, 100f, 48f, 48, 0f, 50f, rng);
                Assert(level >= -5 && level <= 5, "debug: level within -5..5");
            }

            // Opposite defense penalty math (configurable ratio, live-updatable behavior uses same formula).
            Assert(Math.Abs(LevelCalculationService.GetOppositeDefensePenalty(7f, 0.5f) - (-3.5f)) < 0.001f, "debug: opposite penalty +7 * 0.5 => -3.5");
            Assert(Math.Abs(LevelCalculationService.GetOppositeDefensePenalty(-7f, 0.5f) - (3.5f)) < 0.001f, "debug: opposite penalty for shrink reverses sign");
            Assert(Math.Abs(LevelCalculationService.GetOppositeDefensePenalty(7f, 0f) - 0f) < 0.001f, "debug: opposite penalty ratio 0 disables");
            Assert(Math.Abs(LevelCalculationService.GetOppositeDefensePenalty(7f, -1f) - 0f) < 0.001f, "debug: negative ratio clamped");

            Console.WriteLine("ok: debug-only bounds tests executed");
        }
#endif
    }
}
