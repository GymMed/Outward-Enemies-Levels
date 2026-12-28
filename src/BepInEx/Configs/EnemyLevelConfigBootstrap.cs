using BepInEx;

namespace OutwardEnemiesLevels.BepInEx.Configs
{
    /// <summary>
    /// Single init entry point for all enemy-level config groups.
    /// Config sections/keys remain unchanged for BepInEx config compatibility.
    /// </summary>
    public static class EnemyLevelConfigBootstrap
    {
        public static void Init(BaseUnityPlugin plugin)
        {
            LevelGenerationConfig.Init(plugin);
            SpawnChanceConfig.Init(plugin);
            StatScalingConfig.Init(plugin);
            VisualConfig.Init(plugin);
            StatusEffectConfig.Init(plugin);
            EventConfig.Init(plugin);
            LiveUpdateConfig.Init(plugin);
            DiagnosticsConfig.Init(plugin);
            LootDropConfig.Init(plugin);
        }
    }
}
