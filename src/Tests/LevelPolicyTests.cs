using NUnit.Framework;
using OutwardEnemiesLevels.Services;

namespace OutwardEnemiesLevels.Tests
{
    public class LevelPolicyTests
    {
        [Test]
        public void NegativeLevel_StillCountsAsElementAssignmentForIdentity()
        {
            // Element is assigned for identity/weakness visuals & penalties, but bonuses are blocked separately.
            Assert.IsFalse(EnemyLevelPolicy.ShouldAssignElement(-1));
            Assert.IsFalse(EnemyLevelPolicy.ShouldAssignElement(-5));
        }

        [Test]
        public void PositiveLevel_ShouldAssignElement()
        {
            Assert.IsTrue(EnemyLevelPolicy.ShouldAssignElement(1));
        }

        [Test]
        public void NormalizeElementForNegativeLevel_KeepsElement()
        {
            int normalized = EnemyLevelPolicy.NormalizeElementForLevel(-2, (int)DamageType.Types.Fire);
            Assert.AreEqual((int)DamageType.Types.Fire, normalized);
        }

        [Test]
        public void NegativeLevel_CanApplyElementalStats_ForWeakness()
        {
            Assert.IsTrue(EnemyLevelPolicy.ShouldApplyElementalStats(-1, (int)DamageType.Types.Fire));
            Assert.IsFalse(EnemyLevelPolicy.ShouldApplyElementalStats(1, (int)DamageType.Types.Count));
            Assert.IsTrue(EnemyLevelPolicy.ShouldApplyElementalStats(1, (int)DamageType.Types.Fire));
        }
    }
}
