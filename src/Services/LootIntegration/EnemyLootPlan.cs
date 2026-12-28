using System.Collections.Generic;

namespace OutwardEnemiesLevels.Services.LootIntegration
{
    public class EnemyLootPlan
    {
        public bool ApplyUnderlevelRemoval;
        public float UnderlevelRemovalPercent;
        public List<EnemyLootDropSpec> BonusDrops = new List<EnemyLootDropSpec>();
    }
}
