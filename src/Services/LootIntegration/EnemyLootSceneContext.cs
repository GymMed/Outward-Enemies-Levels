using System;
using UnityEngine.SceneManagement;

namespace OutwardEnemiesLevels.Services.LootIntegration
{
    /// <summary>
    /// Resolves current scene/area context for OLM rule scoping.
    /// </summary>
    public static class EnemyLootSceneContext
    {
        public static AreaManager.AreaEnum? GetCurrentAreaEnum()
        {
            try
            {
                AreaManager areaManager = AreaManager.Instance;
                if (areaManager == null)
                    return null;

                Area currentArea = areaManager.CurrentArea;
                if (currentArea != null)
                    return (AreaManager.AreaEnum)currentArea.ID;

                string sceneName = SceneManager.GetActiveScene().name;
                if (!string.IsNullOrEmpty(sceneName))
                {
                    foreach (Area area in areaManager.Areas)
                    {
                        if (area == null) continue;
                        string areaScene = area.SceneName;
                        if (!string.IsNullOrEmpty(areaScene) && string.Equals(areaScene, sceneName, StringComparison.OrdinalIgnoreCase))
                            return (AreaManager.AreaEnum)area.ID;
                    }
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"EnemyLootSceneContext.GetCurrentAreaEnum error: {ex.Message}");
            }

            return null;
        }

        public static string GetCurrentSceneName()
        {
            try { return SceneManager.GetActiveScene().name ?? string.Empty; }
            catch { return string.Empty; }
        }
    }
}
