namespace OutwardEnemiesLevels.Services
{
    public static class EnemyLevelPolicy
    {
        public static bool ShouldAssignElement(int level) => level > 0;

        public static int NormalizeElementForLevel(int level, int elementType)
        {
            // Negative levels keep their element type (used for weakness/visual identity),
            // but gameplay bonuses are still blocked by ShouldApplyElementalStats/ApplyStats logic.
            return elementType;
        }

        public static bool ShouldApplyElementalStats(int level, int elementType)
        {
            return level != 0 && IsEligibleElementValue(elementType);
        }

        public static bool IsEligibleElementValue(int elementType)
        {
            return elementType == (int)DamageType.Types.Physical
                || elementType == (int)DamageType.Types.Ethereal
                || elementType == (int)DamageType.Types.Decay
                || elementType == (int)DamageType.Types.Electric
                || elementType == (int)DamageType.Types.Frost
                || elementType == (int)DamageType.Types.Fire;
        }
    }
}
