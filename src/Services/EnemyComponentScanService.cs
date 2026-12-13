using System.Collections.Generic;
using UnityEngine;

namespace OutwardEnemiesLevels.Services
{
    /// <summary>
    /// Collects enemy-owned roots/components for component-based remap.
    /// Read-only traversal; does NOT access lazy visual-loading properties.
    /// </summary>
    public static class EnemyComponentScanService
    {
        public static List<Transform> CollectRoots(Character character)
        {
            var roots = new List<Transform>(8);
            var seen = new HashSet<int>();
            if (character == null)
                return roots;

            AddRoot(roots, seen, character.transform);
            try { AddRoot(roots, seen, character.FXTransform); } catch { }

            // Equipped weapons only (actual combat sources). Do not scan generic Equipment/visual hierarchies.
            try { AddItemRoots(roots, seen, character.CurrentWeapon); } catch { }
            try { AddItemRoots(roots, seen, character.LeftHandWeapon); } catch { }

            return roots;
        }

        public static List<T> GetComponents<T>(Character character) where T : Component
        {
            var result = new List<T>(16);
            var seenComponents = new HashSet<int>();
            List<Transform> roots = CollectRoots(character);
            for (int r = 0; r < roots.Count; r++)
            {
                Transform root = roots[r];
                if (root == null) continue;
                T[] comps;
                try { comps = root.GetComponentsInChildren<T>(true); }
                catch { continue; }
                if (comps == null) continue;
                for (int i = 0; i < comps.Length; i++)
                {
                    T c = comps[i];
                    if (c == null) continue;
                    int id = c.GetInstanceID();
                    if (!seenComponents.Add(id)) continue;
                    result.Add(c);
                }
            }
            return result;
        }

        private static void AddItemRoots(List<Transform> roots, HashSet<int> seen, Item item)
        {
            if (item == null) return;
            try { AddRoot(roots, seen, item.transform); } catch { }
            // Intentionally do NOT access CurrentVisual/LoadedVisual here: they can trigger visual instantiation side effects.
        }

        private static void AddRoot(List<Transform> roots, HashSet<int> seen, Transform root)
        {
            if (root == null) return;
            try
            {
                if (root.gameObject == null || !root.gameObject.scene.IsValid())
                    return;
            }
            catch { }

            int id = root.GetInstanceID();
            if (!seen.Add(id)) return;
            roots.Add(root);
        }
    }
}
