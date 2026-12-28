using System;
using System.Collections.Generic;
using UnityEngine;

namespace OutwardEnemiesLevels.Services
{
    /// <summary>
    /// Finds scene components including inactive objects, excluding prefab assets.
    /// Active objects are returned first so delayed/staggered application prioritizes visible/rendered enemies.
    /// </summary>
    public static class SceneObjectLocator
    {
        public static List<T> GetSceneComponents<T>(bool includeInactive = true) where T : Component
        {
            var active = new List<T>(64);
            List<T> inactive = includeInactive ? new List<T>(32) : null;

            try
            {
                T[] all = includeInactive
                    ? Resources.FindObjectsOfTypeAll<T>()
                    : UnityEngine.Object.FindObjectsOfType<T>();

                if (all == null)
                    return active;

                var seen = new HashSet<int>();
                for (int i = 0; i < all.Length; i++)
                {
                    T obj = all[i];
                    if (obj == null) continue;

                    int id = obj.GetInstanceID();
                    if (!seen.Add(id)) continue;

                    GameObject go = obj.gameObject;
                    if (go == null) continue;
                    if (!go.scene.IsValid()) continue; // excludes prefab assets

                    if (go.activeInHierarchy)
                        active.Add(obj);
                    else if (inactive != null)
                        inactive.Add(obj);
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"SceneObjectLocator.GetSceneComponents<{typeof(T).Name}> error: {ex.Message}");
            }

            if (inactive != null && inactive.Count > 0)
                active.AddRange(inactive);

            return active;
        }
    }
}
