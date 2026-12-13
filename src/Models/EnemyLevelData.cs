using System;

namespace OutwardEnemiesLevels.Models
{
    [Serializable]
    public class EnemyLevelData
    {
        public string EnemyUid;
        public int Level;
        public int ElementType; // DamageType.Types as int

        public bool IsEmpty => string.IsNullOrEmpty(EnemyUid);
        public int AbsoluteLevel => Level < 0 ? -Level : Level;
        public bool IsGrowth => Level > 0;
        public bool IsShrink => Level < 0;
    }
}
