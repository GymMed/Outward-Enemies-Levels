using UnityEngine;

namespace OutwardEnemiesLevels.Utility.Extensions
{
    /// <summary>
    /// Marks a runtime-created companion status-effect component owned by this mod.
    /// Used for safe cleanup/reset without touching unrelated effects.
    /// </summary>
    public class EnemyLevelEffectCompanion : MonoBehaviour
    {
        public int SourceEffectInstanceId;
        public string StatusId;
        public int CompanionComponentId;
    }
}
