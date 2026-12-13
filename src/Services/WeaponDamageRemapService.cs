using System;
using System.Collections.Generic;
using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Utility.Extensions;
using UnityEngine;

namespace OutwardEnemiesLevels.Services
{
    /// <summary>
    /// Remaps non-physical damage on enemy-owned damage components.
    /// Component-based (Unity-style): mutates actual scene component instances, no fuzzy reflection walks.
    /// </summary>
    public static class WeaponDamageRemapService
    {
        public static void ApplyToCharacter(Character character, EnemyLevelData data)
        {
            if (character == null || data == null || data.Level == 0)
                return;

            EnemyLevelMarker marker = character.GetComponent<EnemyLevelMarker>();
            if (marker == null) return;

            DamageType.Types target = (DamageType.Types)data.ElementType;
            bool canRemap = data.Level != 0 && ColorTintService.IsEligibleElement(target);
            if (!canRemap)
            {
                RestoreCharacter(character, marker);
                return;
            }

            int changedDamageLists = 0;
            int changedPunctual = 0;
            HashSet<int> visitedLists = new HashSet<int>();
            HashSet<int> visitedComponents = new HashSet<int>();

            // 1) Actual Weapon/Equipment DamageList components (public typed fields/properties).
            try
            {
                List<Weapon> weapons = EnemyComponentScanService.GetComponents<Weapon>(character);
                for (int i = 0; i < weapons.Count; i++)
                    changedDamageLists += RemapWeaponDamageLists(weapons[i], marker, target, visitedLists, visitedComponents);
            }
            catch { }

            // 2) Actual PunctualDamage effect components (includes WeaponDamage). Public typed fields.
            try
            {
                List<PunctualDamage> punctuals = EnemyComponentScanService.GetComponents<PunctualDamage>(character);
                for (int i = 0; i < punctuals.Count; i++)
                {
                    PunctualDamage pd = punctuals[i];
                    if (pd == null) continue;
                    if (pd.gameObject == null || !pd.gameObject.scene.IsValid()) continue;
                    int id = pd.GetInstanceID();
                    if (!visitedComponents.Add(id)) continue;

                    CapturePunctualDamageSnapshot(marker, pd);
                    changedPunctual += RemapDamageTypeArray(pd.Damages, target);
                    changedPunctual += RemapDamageTypeArray(pd.DamagesAI, target);
                }
            }
            catch { }

            OutwardEnemiesLevelsPlugin.LogDebug($"WeaponDamageRemapService uid={EnemyLevelService.GetCharacterUid(character)} lvl={data.Level} elem={target} changedDamageLists={changedDamageLists} changedPunctual={changedPunctual} roots={EnemyComponentScanService.CollectRoots(character).Count}");
        }

        public static void RestoreCharacter(Character character, EnemyLevelMarker marker)
        {
            if (marker == null) return;

            try
            {
                if (marker.OriginalDamageLists.Count > 0)
                {
                    foreach (var kv in marker.OriginalDamageLists)
                    {
                        DamageListRestoreRecord rec = kv.Value;
                        if (rec == null || rec.List == null || rec.Original == null) continue;
                        try
                        {
                            DamageList list = rec.List;
                            list.Clear();
                            for (int i = 0; i < rec.Original.Count; i++)
                            {
                                DamageTypeValueSnapshot snap = rec.Original[i];
                                if (snap == null) continue;
                                list.Add(new DamageType(snap.Type, snap.Damage));
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
            finally
            {
                marker.OriginalDamageLists.Clear();
            }

            try
            {
                RestorePunctualDamageSnapshots(character, marker);
            }
            catch { }
            finally
            {
                marker.OriginalPunctualDamages.Clear();
            }
        }

        private static int RemapWeaponDamageLists(Weapon weapon, EnemyLevelMarker marker, DamageType.Types target, HashSet<int> visitedLists, HashSet<int> visitedComponents)
        {
            if (weapon == null) return 0;
            int compId = weapon.GetInstanceID();
            if (!visitedComponents.Add(compId)) return 0;
            if (weapon.gameObject == null || !weapon.gameObject.scene.IsValid()) return 0;

            int changed = 0;
            // Public typed fields/properties on Weapon (game API).
            try { changed += RemapDamageList(weapon.Damage, marker, target, visitedLists); } catch { }
            try { changed += RemapDamageList(weapon.m_baseDamage, marker, target, visitedLists); } catch { }
            try { changed += RemapDamageList(weapon.m_activeBaseDamage, marker, target, visitedLists); } catch { }
            try { changed += RemapDamageList(weapon.m_enchantmentDamageBonus, marker, target, visitedLists); } catch { }
            try { changed += RemapDamageList(weapon.baseDamage, marker, target, visitedLists); } catch { }
            try { changed += RemapDamageList(weapon.LastDealtDamages, marker, target, visitedLists); } catch { }
            return changed;
        }

        private static int RemapPunctualDamageComponents(Transform root, EnemyLevelMarker marker, DamageType.Types target, HashSet<int> visitedComponents)
        {
            if (root == null) return 0;
            PunctualDamage[] damages = root.GetComponentsInChildren<PunctualDamage>(true);
            int changed = 0;
            for (int i = 0; i < damages.Length; i++)
            {
                PunctualDamage pd = damages[i];
                if (pd == null) continue;
                if (pd.gameObject == null || !pd.gameObject.scene.IsValid()) continue;
                int id = pd.GetInstanceID();
                if (!visitedComponents.Add(id)) continue;

                CapturePunctualDamageSnapshot(marker, pd);
                changed += RemapDamageTypeArray(pd.Damages, target);
                changed += RemapDamageTypeArray(pd.DamagesAI, target);
            }
            return changed;
        }

        private static void CapturePunctualDamageSnapshot(EnemyLevelMarker marker, PunctualDamage pd)
        {
            if (marker == null || pd == null) return;
            int id = pd.GetInstanceID();
            if (marker.OriginalPunctualDamages.ContainsKey(id)) return;

            marker.OriginalPunctualDamages[id] = new PunctualDamageSnapshot
            {
                OriginalDamages = CloneDamageTypeArray(pd.Damages),
                OriginalDamagesAI = CloneDamageTypeArray(pd.DamagesAI),
            };
        }

        private static DamageType[] CloneDamageTypeArray(DamageType[] source)
        {
            if (source == null) return null;
            DamageType[] copy = new DamageType[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                DamageType dt = source[i];
                copy[i] = dt != null ? new DamageType(dt.Type, dt.Damage) : null;
            }
            return copy;
        }

        private static void RestorePunctualDamageSnapshots(Character character, EnemyLevelMarker marker)
        {
            if (marker == null || marker.OriginalPunctualDamages.Count == 0) return;

            // Restore by scanning current components (scene instances) and matching ids.
            HashSet<int> restored = new HashSet<int>();
            void RestoreFromRoot(Transform root)
            {
                if (root == null) return;
                PunctualDamage[] comps = root.GetComponentsInChildren<PunctualDamage>(true);
                for (int i = 0; i < comps.Length; i++)
                {
                    PunctualDamage pd = comps[i];
                    if (pd == null) continue;
                    int id = pd.GetInstanceID();
                    if (!marker.OriginalPunctualDamages.TryGetValue(id, out PunctualDamageSnapshot snap) || snap == null) continue;
                    if (!restored.Add(id)) continue;
                    try { RestoreDamageTypeArray(pd.Damages, snap.OriginalDamages); } catch { }
                    try { RestoreDamageTypeArray(pd.DamagesAI, snap.OriginalDamagesAI); } catch { }
                }
            }

            if (character != null)
            {
                RestoreFromRoot(character.transform);
                try { if (character.FXTransform != null) RestoreFromRoot(character.FXTransform); } catch { }
            }
        }

        private static void RestoreDamageTypeArray(DamageType[] current, DamageType[] original)
        {
            if (current == null || original == null) return;
            int n = Math.Min(current.Length, original.Length);
            for (int i = 0; i < n; i++)
            {
                DamageType c = current[i];
                DamageType o = original[i];
                if (c == null || o == null) continue;
                c.Type = o.Type;
                c.Damage = o.Damage;
            }
        }

        private static int RemapDamageList(DamageList list, EnemyLevelMarker marker, DamageType.Types target, HashSet<int> visitedLists)
        {
            if (list == null) return 0;
            CaptureDamageListSnapshot(marker, list, visitedLists);
            return RemapDamageListValues(list, target);
        }

        private static void CaptureDamageListSnapshot(EnemyLevelMarker marker, DamageList list, HashSet<int> visitedLists)
        {
            if (marker == null || list == null) return;
            int key = RuntimeHelpers_GetId(list);
            if (key == 0) return;
            if (!visitedLists.Add(key)) return;
            if (marker.OriginalDamageLists.ContainsKey(key)) return;

            var snaps = new List<DamageTypeValueSnapshot>(list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                DamageType dt = list[i];
                if (dt == null) continue;
                snaps.Add(new DamageTypeValueSnapshot { Type = dt.Type, Damage = dt.Damage });
            }
            // Don't snapshot empty lists; restoring an empty snapshot would wipe damage.
            if (snaps.Count == 0) return;

            marker.OriginalDamageLists[key] = new DamageListRestoreRecord
            {
                List = list,
                Original = snaps
            };
        }

        private static int RemapDamageListValues(DamageList list, DamageType.Types target)
        {
            if (list == null) return 0;
            int changed = 0;
            for (int i = 0; i < list.Count; i++)
            {
                DamageType dt = list[i];
                if (dt == null) continue;
                // Only remap non-physical damage types. Physical stays physical (user request).
                if (dt.Type == DamageType.Types.Physical) continue;
                if (dt.Type == target) continue;
                if (dt.Type == DamageType.Types.Count) continue;
                dt.Type = target;
                changed++;
            }
            return changed;
        }

        private static int RemapDamageTypeArray(DamageType[] arr, DamageType.Types target)
        {
            if (arr == null) return 0;
            int changed = 0;
            for (int i = 0; i < arr.Length; i++)
            {
                DamageType dt = arr[i];
                if (dt == null) continue;
                if (dt.Type == DamageType.Types.Physical) continue;
                if (dt.Type == target) continue;
                if (dt.Type == DamageType.Types.Count) continue;
                dt.Type = target;
                changed++;
            }
            return changed;
        }

        private static int RuntimeHelpers_GetId(object obj)
        {
            if (obj == null) return 0;
            if (obj is UnityEngine.Object uo) return uo.GetInstanceID();
            return System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }
    }
}
