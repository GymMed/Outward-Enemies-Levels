namespace OutwardEnemiesLevels.Services.LootIntegration
{
    public class EnemyLootDropSpec
    {
        public int ItemId;
        public int DropChance; // percent 0-100
        public int MinCount = 1;
        public int MaxCount = 1;
    }
}
