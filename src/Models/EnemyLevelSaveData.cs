using System;
using System.Collections.Generic;

namespace OutwardEnemiesLevels.Models
{
    [Serializable]
    public class EnemyLevelSaveData
    {
        public List<EnemyLevelData> Entries = new List<EnemyLevelData>();
    }
}
