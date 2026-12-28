using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using OutwardEnemiesLevels.BepInEx.Configs;
using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Utility.Extensions;
using UnityEngine;

namespace OutwardEnemiesLevels.Services
{
    public static class EnemyLevelService
    {
        private static readonly HashSet<int> ProcessedInstanceIds = new HashSet<int>();
        private static readonly Dictionary<int, EnemyLevelMarker> TrackedMarkers = new Dictionary<int, EnemyLevelMarker>();
        private static readonly System.Random Random = new System.Random();

        public const string StatStackSource = "OutwardEnemiesLevels.Level";
        public const string OppositeStatStackSource = "OutwardEnemiesLevels.Level.Opposite";

        public static void ClearSessionCache()
        {
            ProcessedInstanceIds.Clear();
            TrackedMarkers.Clear();
        }

        public static void TrackMarker(EnemyLevelMarker marker)
        {
            if (marker == null) return;
            TrackedMarkers[marker.GetInstanceID()] = marker;
        }

        private static EnemyLevelMarker GetOrAddMarker(Character character)
        {
            if (character == null) return null;
            EnemyLevelMarker[] markers = character.GetComponents<EnemyLevelMarker>();
            if (markers == null || markers.Length == 0)
                return character.gameObject.AddComponent<EnemyLevelMarker>();

            EnemyLevelMarker keep = markers[0];
            for (int i = 1; i < markers.Length; i++)
            {
                EnemyLevelMarker m = markers[i];
                if (m == null) continue;
                if (keep.Data == null && m.Data != null) keep = m;
            }
            for (int i = 0; i < markers.Length; i++)
            {
                EnemyLevelMarker m = markers[i];
                if (m == null || ReferenceEquals(m, keep)) continue;
                try { UnityEngine.Object.Destroy(m); } catch { }
            }
            return keep;
        }

        public static void ReapplyAllActive()
        {
            try
            {
                ReapplyAllActiveInternal();
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyLevelService@ReapplyAllActive error: {ex.Message}");
            }
        }

        private static int ReapplyAllActiveInternal()
        {
            int applied = 0;
            List<EnemyLevelMarker> markers = CollectTrackedMarkers();
            for (int i = 0; i < markers.Count; i++)
            {
                EnemyLevelMarker marker = markers[i];
                if (marker == null || marker.Data == null || marker.Data.Level == 0)
                    continue;
                Character c = marker.GetComponent<Character>();
                if (c == null || c.IsDead)
                    continue;
                ApplyData(c, marker.Data, force: true);
                marker.Applied = true;
                applied++;
            }
            return applied;
        }

        /// <summary>
        /// Coroutine-friendly reapply that spreads work across frames to avoid stutter on config changes.
        /// </summary>
        public static IEnumerator ReapplyAllActiveRoutine(Action<int> onDone = null, int batchSize = 6)
        {
            int applied = 0;
            List<EnemyLevelMarker> markers = CollectTrackedMarkers();
            if (batchSize < 1) batchSize = 1;
            for (int i = 0; i < markers.Count; i++)
            {
                EnemyLevelMarker marker = markers[i];
                if (marker == null || marker.Data == null || marker.Data.Level == 0)
                    continue;
                Character c = marker.GetComponent<Character>();
                if (c == null || c.IsDead)
                    continue;

                try
                {
                    ApplyData(c, marker.Data, force: true);
                    marker.Applied = true;
                    applied++;
                }
                catch (Exception ex)
                {
                    OutwardEnemiesLevelsPlugin.LogMessage($"EnemyLevelService@ReapplyAllActiveRoutine item error: {ex.Message}");
                }

                if ((i + 1) % batchSize == 0)
                    yield return null;
            }

            onDone?.Invoke(applied);
        }

        private static List<EnemyLevelMarker> CollectTrackedMarkers()
        {
            List<EnemyLevelMarker> result = new List<EnemyLevelMarker>(TrackedMarkers.Count);
            if (TrackedMarkers.Count > 0)
            {
                List<int> deadKeys = null;
                foreach (KeyValuePair<int, EnemyLevelMarker> pair in TrackedMarkers)
                {
                    EnemyLevelMarker marker = pair.Value;
                    if (marker == null)
                    {
                        if (deadKeys == null) deadKeys = new List<int>();
                        deadKeys.Add(pair.Key);
                        continue;
                    }
                    result.Add(marker);
                }
                if (deadKeys != null)
                {
                    for (int i = 0; i < deadKeys.Count; i++) TrackedMarkers.Remove(deadKeys[i]);
                }
            }

            // Fallback/discovery: include any markers not yet tracked (e.g. after reload).
            if (result.Count == 0)
            {
                List<EnemyLevelMarker> markers = SceneObjectLocator.GetSceneComponents<EnemyLevelMarker>(true);
                if (markers != null)
                {
                    for (int i = 0; i < markers.Count; i++)
                    {
                        if (markers[i] != null)
                        {
                            TrackMarker(markers[i]);
                            result.Add(markers[i]);
                        }
                    }
                }
            }
            return result;
        }

        public static void ReapplyTintForAllActive()
        {
            try
            {
                List<EnemyLevelMarker> markers = CollectTrackedMarkers();
                for (int i = 0; i < markers.Count; i++)
                {
                    EnemyLevelMarker marker = markers[i];
                    if (marker == null || marker.Data == null || marker.Data.Level == 0)
                        continue;
                    Character c = marker.GetComponent<Character>();
                    if (c == null || c.IsDead)
                        continue;
                    ApplyTint(c, marker.Data, marker, force: false);
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyLevelService@ReapplyTintForAllActive error: {ex.Message}");
            }
        }

        public static void ScanScene()
        {
            try
            {
                SceneLevelPersistenceService.LoadForCurrentCharacterSceneIfNeeded();

                List<Character> characters = SceneObjectLocator.GetSceneComponents<Character>(true);
                if (characters == null)
                    return;

                for (int i = 0; i < characters.Count; i++)
                {
                    TryApplyToCharacter(characters[i]);
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyLevelService@ScanScene error: {ex.Message}\n{ex.StackTrace}");
            }
        }

        public static IEnumerator ScanSceneRoutine(int batchSize = 10)
        {
            SceneLevelPersistenceService.LoadForCurrentCharacterSceneIfNeeded();

            List<Character> characters = null;
            try { characters = SceneObjectLocator.GetSceneComponents<Character>(true); }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyLevelService@ScanSceneRoutine error: {ex.Message}");
                yield break;
            }
            if (characters == null) yield break;
            if (batchSize < 1) batchSize = 1;

            for (int i = 0; i < characters.Count; i++)
            {
                TryApplyToCharacter(characters[i]);
                if ((i + 1) % batchSize == 0)
                    yield return null;
            }
        }

        public static void TryApplyToCharacter(Character character)
        {
            if (character == null)
                return;
            if (!IsEligibleEnemy(character))
                return;

            EnemyLevelMarker existingMarker = GetOrAddMarker(character);
            if (existingMarker != null && existingMarker.Applied && existingMarker.Data != null && existingMarker.Data.Level != 0)
            {
                TrackMarker(existingMarker);
                // Keep visuals/stats in sync (cheap signature checks prevent redundant work).
                ApplyData(character, existingMarker.Data, force: false);
                return;
            }

            EnemyLevelData data = GetOrCreateData(character);
            if (data == null || data.Level == 0)
                return;

            ApplyData(character, data, force: true);

            EnemyLevelMarker marker = existingMarker ?? GetOrAddMarker(character);
            marker.Data = data;
            marker.Applied = true;
            TrackMarker(marker);
        }

        public static bool IsEligibleEnemy(Character character)
        {
            if (character == null)
                return false;
            if (character.IsDead)
                return false;
            // Avoid local players / player characters.
            if (IsPlayerCharacter(character))
                return false;
            // AI enemies/NPCs: only AI.
            if (!character.IsAI)
                return false;
            if (LevelGenerationConfig.ExcludeSideLoaderCharacters != null && LevelGenerationConfig.ExcludeSideLoaderCharacters.Value && IsSideLoaderCustomCharacter(character))
                return false;
            return true;
        }

        private static bool IsSideLoaderCustomCharacter(Character character)
        {
            try
            {
                string uid = GetCharacterUid(character);
                if (string.IsNullOrEmpty(uid))
                    return false;

                // SideLoader.CustomCharacters.Templates contains template UIDs used by SL_Character spawns.
                Type t = Type.GetType("SideLoader.CustomCharacters, SideLoader", false);
                if (t == null)
                {
                    // Try loaded assemblies.
                    foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                    {
                        t = asm.GetType("SideLoader.CustomCharacters", false);
                        if (t != null) break;
                    }
                }
                if (t == null) return false;

                var field = t.GetField("Templates", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                object templates = field != null ? field.GetValue(null) : null;
                if (templates is System.Collections.IDictionary dict)
                {
                    if (dict.Contains(uid))
                        return true;
                    // Case-insensitive fallback
                    foreach (object key in dict.Keys)
                    {
                        if (key is string s && string.Equals(s, uid, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }
            catch { }
            return false;
        }

        public static string GetCharacterUid(Character character)
        {
            if (character == null)
                return null;
            try
            {
                string uid = character.UID.ToString();
                return string.IsNullOrEmpty(uid) ? null : uid;
            }
            catch
            {
                return null;
            }
        }

        private static bool IsPlayerCharacter(Character character)
        {
            try
            {
                if (character.IsLocalPlayer)
                    return true;
            }
            catch { }

            try
            {
                // Fallback: local player UID match.
                if (SceneLevelPersistenceService.TryGetLocalCharacterUID(out string localUid))
                {
                    string uid = GetCharacterUid(character);
                    if (!string.IsNullOrEmpty(uid) && string.Equals(uid, localUid, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }
            catch { }

            return false;
        }

        public static EnemyLevelData GetOrCreateData(Character character)
        {
            string uid = GetCharacterUid(character);
            if (string.IsNullOrEmpty(uid))
                return null;

            if (SceneLevelPersistenceService.TryGet(uid, out EnemyLevelData existing) && existing != null)
            {
                int clamped = LevelCalculationService.ClampLevel(LevelGenerationConfig.MinLevel.Value, LevelGenerationConfig.MaxLevel.Value, existing.Level);
                if (clamped != existing.Level)
                    existing.Level = clamped;

                // Negative levels keep an element (used as weakness/type identity and for remap/tint).
                // Repair legacy/corrupt data where a leveled enemy has no eligible element.
                if (existing.Level != 0 && !ColorTintService.IsEligibleElement((DamageType.Types)existing.ElementType))
                    existing.ElementType = (int)ColorTintService.GetRandomEligibleElement(Random);

                SceneLevelPersistenceService.SetAndSave(existing);
                return existing;
            }

            int level = RollLevel();
            // Assign an element for both growth and under-leveled enemies (under-leveled uses it as weakness/type identity).
            DamageType.Types element = ColorTintService.GetRandomEligibleElement(Random);

            EnemyLevelData data = new EnemyLevelData
            {
                EnemyUid = uid,
                Level = level,
                ElementType = (int)element
            };

            SceneLevelPersistenceService.SetAndSave(data);
            OutwardEnemiesLevelsPlugin.LogDebug($"Rolled level uid={uid} level={level} element={element} days={GetCurrentGameDays().ToString("0.##", CultureInfo.InvariantCulture)} min={LevelGenerationConfig.MinLevel.Value} max={LevelGenerationConfig.MaxLevel.Value} base={SpawnChanceConfig.BaseStarChancePercent.Value}%");
            return data;
        }

        public static int RollLevel()
        {
            float days = GetCurrentGameDays();
            int rolled = LevelCalculationService.RollLevel(
                LevelGenerationConfig.MinLevel.Value,
                LevelGenerationConfig.MaxLevel.Value,
                SpawnChanceConfig.BaseStarChancePercent.Value,
                days,
                SpawnChanceConfig.ChanceGrowthWindowDays.Value,
                SpawnChanceConfig.ChanceGrowthPerWeekPercent.Value,
                LevelGenerationConfig.ShrinkChancePercent.Value,
                Random);
            return rolled;
        }

        public static float GetCurrentGameDays()
        {
            try
            {
                // EnvironmentConditions.GameTime is in game hours.
                return (float)(EnvironmentConditions.GameTime / 24.0);
            }
            catch
            {
                return 0f;
            }
        }

        public static void ApplyData(Character character, EnemyLevelData data)
        {
            ApplyData(character, data, force: true);
        }

        public static void ApplyDataToCharacter(Character character, EnemyLevelData data, bool force)
        {
            if (character == null || data == null || data.Level == 0)
                return;
            if (!IsEligibleEnemy(character))
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"ApplyDataToCharacter skipped ineligible uid={GetCharacterUid(character)} name={character.Name}");
                return;
            }

            EnemyLevelMarker marker = GetOrAddMarker(character);
            marker.Data = data;
            marker.Applied = false;

            ApplyData(character, data, force);
            marker.Applied = true;
            TrackMarker(marker);
        }

        public static Character FindActiveCharacterByUid(string uid)
        {
            if (string.IsNullOrEmpty(uid))
                return null;
            try
            {
                List<Character> chars = SceneObjectLocator.GetSceneComponents<Character>(true);
                if (chars == null) return null;
                for (int i = 0; i < chars.Count; i++)
                {
                    Character c = chars[i];
                    if (c == null) continue;
                    string cUid = GetCharacterUid(c);
                    if (!string.IsNullOrEmpty(cUid) && string.Equals(cUid, uid, StringComparison.OrdinalIgnoreCase))
                        return c;
                }
            }
            catch { }
            return null;
        }

        public static void ResetActiveAndSavedLevels()
        {
            try
            {
                List<EnemyLevelMarker> markers = CollectTrackedMarkers();
                for (int i = 0; i < markers.Count; i++)
                {
                    EnemyLevelMarker marker = markers[i];
                    if (marker == null) continue;
                    Character c = marker.GetComponent<Character>();
                    if (c != null)
                    {
                        RestoreAppliedStats(c, marker);
                        RestoreScale(c, marker);
                        RestoreTintSnapshot(c, marker);
                        RestoreStatusEffectInstances(marker);
                        WeaponDamageRemapService.RestoreCharacter(c, marker);
                    }
                    else
                    {
                        marker.OriginalDamageLists.Clear();
                        marker.OriginalPunctualDamages.Clear();
                        marker.StatusEffectSnapshots.Clear();
                    }
                    marker.Data = null;
                    marker.Applied = false;
                    marker.AppliedStatsSignature = null;
                    marker.AppliedTintSignature = null;
                }

                // Remove OLM loot rules for current scene before clearing save (restart enemy levels => restart loot rules).
                try { LootIntegration.EnemyLootIntegrationService.RemoveRulesForCurrentSceneSave(); } catch { }

                ProcessedInstanceIds.Clear();
                TrackedMarkers.Clear();
                SceneLevelPersistenceService.ClearCurrentCharacterSceneSave();
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyLevelService@ResetActiveAndSavedLevels error: {ex.Message}");
            }
        }

        private static void RestoreAppliedStats(Character character, EnemyLevelMarker marker)
        {
            try
            {
                CharacterStats stats = character != null ? character.Stats : null;
                if (stats == null) return;

                if (marker != null && marker.StatBaselinesCaptured)
                {
                    Stat maxHealth = CharacterStatAccessor.GetStat(stats, CharacterStats.StatType.MaxHealth);
                    if (maxHealth != null) CharacterStatAccessor.SetStatBaseValue(maxHealth, marker.OriginalMaxHealthBase);
                    Stat impact = CharacterStatAccessor.GetStat(stats, CharacterStats.StatType.ImpactResistance);
                    if (impact != null) CharacterStatAccessor.SetStatBaseValue(impact, marker.OriginalImpactResistanceBase);
                    foreach (DamageType.Types dt in ColorTintService.EligibleElementTypes)
                    {
                        int k = (int)dt;
                        Stat d = CharacterStatAccessor.GetDamageStat(stats, dt);
                        if (d != null && marker.OriginalDamageBase.TryGetValue(k, out float dv)) CharacterStatAccessor.SetStatBaseValue(d, dv);
                        Stat p = CharacterStatAccessor.GetProtectionStat(stats, dt);
                        if (p != null && marker.OriginalProtectionBase.TryGetValue(k, out float pv)) CharacterStatAccessor.SetStatBaseValue(p, pv);
                        Stat r = CharacterStatAccessor.GetResistanceStat(stats, dt);
                        if (r != null && marker.OriginalResistanceBase.TryGetValue(k, out float rv)) CharacterStatAccessor.SetStatBaseValue(r, rv);
                    }
                }

                // Also clear legacy stack names if they exist.
                Stat impactLegacy = CharacterStatAccessor.GetStat(stats, CharacterStats.StatType.ImpactResistance);
                StatStackService.RemoveRawStack(impactLegacy, StatStackSource);
                Stat maxHealthLegacy = CharacterStatAccessor.GetStat(stats, CharacterStats.StatType.MaxHealth);
                if (maxHealthLegacy != null) { maxHealthLegacy.RemoveMultiplierStack(StatStackSource); maxHealthLegacy.Update(); }
                foreach (DamageType.Types dt in ColorTintService.EligibleElementTypes)
                {
                    Stat d = CharacterStatAccessor.GetDamageStat(stats, dt); StatStackService.RemoveRawStack(d, StatStackSource);
                    Stat p = CharacterStatAccessor.GetProtectionStat(stats, dt); StatStackService.RemoveRawStack(p, StatStackSource); StatStackService.RemoveRawStack(p, OppositeStatStackSource);
                    Stat r = CharacterStatAccessor.GetResistanceStat(stats, dt); StatStackService.RemoveRawStack(r, StatStackSource); StatStackService.RemoveRawStack(r, OppositeStatStackSource);
                }

                stats.UpdateStats();
                stats.RefreshVitalMaxStat(false);
            }
            catch { }
        }

        private static void RestoreStatusEffectInstances(EnemyLevelMarker marker)
        {
            if (marker == null || marker.StatusEffectSnapshots.Count == 0)
                return;
            try
            {
                Character character = marker.GetComponent<Character>();
                if (character != null)
                {
                    AddStatusEffectBuildUp[] buildUps = character.GetComponentsInChildren<AddStatusEffectBuildUp>(true);
                    for (int i = 0; i < buildUps.Length; i++)
                    {
                        AddStatusEffectBuildUp b = buildUps[i];
                        if (b == null) continue;
                        if (marker.StatusEffectSnapshots.TryGetValue(b.GetInstanceID(), out StatusEffectSnapshot snap) && snap != null)
                        {
                            if (snap.OriginalStatus == null)
                            {
                                // Mod-created companion: destroy its GO (owns marker) or component.
                                try
                                {
                                    var own = b.GetComponent<OutwardEnemiesLevels.Utility.Extensions.EnemyLevelEffectCompanion>();
                                    if (own != null && own.gameObject != null)
                                        UnityEngine.Object.Destroy(own.gameObject);
                                    else
                                        UnityEngine.Object.Destroy(b);
                                }
                                catch { }
                            }
                            else
                            {
                                b.Status = snap.OriginalStatus;
                                b.BuildUpValue = snap.OriginalBuildUpValue;
                            }
                        }
                    }

                    AddStatusEffect[] direct = character.GetComponentsInChildren<AddStatusEffect>(true);
                    for (int i = 0; i < direct.Length; i++)
                    {
                        AddStatusEffect d = direct[i];
                        if (d == null) continue;
                        if (marker.StatusEffectSnapshots.TryGetValue(d.GetInstanceID(), out StatusEffectSnapshot snap) && snap != null)
                        {
                            if (snap.OriginalStatus == null)
                            {
                                try
                                {
                                    var own = d.GetComponent<OutwardEnemiesLevels.Utility.Extensions.EnemyLevelEffectCompanion>();
                                    if (own != null && own.gameObject != null)
                                        UnityEngine.Object.Destroy(own.gameObject);
                                    else
                                        UnityEngine.Object.Destroy(d);
                                }
                                catch { }
                            }
                            else
                            {
                                d.Status = snap.OriginalStatus;
                                if (snap.OriginalBaseChancesToContract >= 0)
                                    d.SetChanceToContract(snap.OriginalBaseChancesToContract);
                            }
                        }
                    }

                    // Defensive cleanup for any orphaned companions owned by this mod.
                    EffectCompanionService.RemoveAllCompanions(character);
                }
            }
            catch { }
            finally
            {
                marker.StatusEffectSnapshots.Clear();
            }
        }

        private static void RestoreScale(Character character, EnemyLevelMarker marker)
        {
            try
            {
                if (character == null || marker == null || !marker.HasOriginalScale) return;
                character.transform.localScale = marker.OriginalLocalScale;
                marker.AppliedScaleMultiplier = 1f;
                RestoreControllerScale(marker, character);
            }
            catch { }
        }


        public static void ApplyData(Character character, EnemyLevelData data, bool force)
        {
            if (character == null || data == null || data.Level == 0)
                return;
            if (!IsEligibleEnemy(character))
                return;

            EnemyLevelMarker marker = GetOrAddMarker(character);
            TrackMarker(marker);

            ApplyStats(character, data, marker, force);
            ApplyScale(character, data);
            ApplyTint(character, data, marker, force);
            StatusEffectInstanceApplier.ApplyToCharacter(character, data);
            WeaponDamageRemapService.ApplyToCharacter(character, data);
            EnemyBarLevelService.ApplyLevelIndicator(character, data);
            marker.LastApplyTime = Time.realtimeSinceStartup;

            try { LootIntegration.EnemyLootIntegrationService.ApplyForCharacter(character, data); } catch { }
        }

        private static string BuildStatsSignature(EnemyLevelData data)
        {
            // Include config values so live config changes reapply even for same level.
            return string.Join("|",
                data.Level.ToString(),
                data.ElementType.ToString(),
                StatScalingConfig.HealthPercentPerLevel.Value.ToString("0.####", CultureInfo.InvariantCulture),
                (StatScalingConfig.MaxHealthReductionPercent != null ? StatScalingConfig.MaxHealthReductionPercent.Value : 75f).ToString("0.####", CultureInfo.InvariantCulture),
                (StatScalingConfig.MinHealthFlat != null ? StatScalingConfig.MinHealthFlat.Value : 75f).ToString("0.####", CultureInfo.InvariantCulture),
                StatScalingConfig.ImpactResistancePerLevel.Value.ToString("0.####", CultureInfo.InvariantCulture),
                (StatScalingConfig.MaxStabilityReduction != null ? StatScalingConfig.MaxStabilityReduction.Value : 15f).ToString("0.####", CultureInfo.InvariantCulture),
                StatScalingConfig.DamagePerLevel.Value.ToString("0.####", CultureInfo.InvariantCulture),
                (StatScalingConfig.DamagePerLevelShrink != null ? StatScalingConfig.DamagePerLevelShrink.Value : 0.1f).ToString("0.####", CultureInfo.InvariantCulture),
                StatScalingConfig.DamageProtectionPerLevel.Value.ToString("0.####", CultureInfo.InvariantCulture),
                (StatScalingConfig.DamageResistancePerLevel != null ? StatScalingConfig.DamageResistancePerLevel.Value : 0f).ToString("0.####", CultureInfo.InvariantCulture),
                (StatScalingConfig.OppositeDamageResistancePerLevel != null ? StatScalingConfig.OppositeDamageResistancePerLevel.Value : 3.5f).ToString("0.####", CultureInfo.InvariantCulture),
                (StatScalingConfig.NeutralResistanceTowardCapPerLevel != null ? StatScalingConfig.NeutralResistanceTowardCapPerLevel.Value : 7f).ToString("0.####", CultureInfo.InvariantCulture),
                (StatScalingConfig.NeutralResistanceCap != null ? StatScalingConfig.NeutralResistanceCap.Value : 0f).ToString("0.####", CultureInfo.InvariantCulture),
                (StatScalingConfig.MaxDefenseReduction != null ? StatScalingConfig.MaxDefenseReduction.Value : 35f).ToString("0.####", CultureInfo.InvariantCulture),
                (StatScalingConfig.OppositeDefensePenaltyRatio != null ? StatScalingConfig.OppositeDefensePenaltyRatio.Value : 0.5f).ToString("0.####", CultureInfo.InvariantCulture)
            );
        }

        public static void ApplyStats(Character character, EnemyLevelData data)
        {
            EnemyLevelMarker marker = character != null ? character.GetComponent<EnemyLevelMarker>() : null;
            ApplyStats(character, data, marker, true);
        }

        public static void ApplyStats(Character character, EnemyLevelData data, EnemyLevelMarker marker, bool force)
        {
            try
            {
                if (character == null || data == null || data.Level == 0)
                    return;
                CharacterStats stats = character.Stats;
                if (stats == null)
                    return;

                string sig = BuildStatsSignature(data);
                if (!force && marker != null && string.Equals(marker.AppliedStatsSignature, sig, StringComparison.Ordinal))
                    return;

                if (marker != null)
                    CaptureStatBaselines(stats, marker);

                ApplyStatsLocally(character, data, marker, stats);

                if (marker != null)
                    marker.AppliedStatsSignature = sig;
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyLevelService@ApplyStats error uid='{character?.UID}': {ex.Message}");
            }
        }

        private static void ApplyStatsLocally(Character character, EnemyLevelData data, EnemyLevelMarker marker, CharacterStats stats)
        {
            int level = data.Level;
            float healthPct = StatScalingConfig.HealthPercentPerLevel.Value;
            float maxHealthReduction = StatScalingConfig.MaxHealthReductionPercent != null ? StatScalingConfig.MaxHealthReductionPercent.Value : 75f;
            float minHealthFlat = StatScalingConfig.MinHealthFlat != null ? StatScalingConfig.MinHealthFlat.Value : 75f;
            float impactDelta = StatScalingConfig.ImpactResistancePerLevel.Value * level;
            float maxStabilityReduction = StatScalingConfig.MaxStabilityReduction != null ? StatScalingConfig.MaxStabilityReduction.Value : 15f;
            if (level < 0)
                impactDelta = LevelCalculationService.ClampNegativeDelta(impactDelta, maxStabilityReduction);

            float damagePerLevel = level >= 0
                ? StatScalingConfig.DamagePerLevel.Value
                : (StatScalingConfig.DamagePerLevelShrink != null ? StatScalingConfig.DamagePerLevelShrink.Value : 0.1f);
            // Raw per-level points (e.g. 1 => lvl4 gives +4, lvl5 gives +5).
            float damage = damagePerLevel * Math.Abs(level) * (level >= 0 ? 1f : -1f);

            float protection = StatScalingConfig.DamageProtectionPerLevel.Value * level;
            float resistance = (StatScalingConfig.DamageResistancePerLevel != null ? StatScalingConfig.DamageResistancePerLevel.Value : 0f) * level;
            float maxDefenseReduction = StatScalingConfig.MaxDefenseReduction != null ? StatScalingConfig.MaxDefenseReduction.Value : 35f;

            // Under-leveled enemies must not receive bonuses.
            if (level < 0)
            {
                if (damage > 0f) damage = 0f;
                if (protection > 0f) protection = 0f;
                if (resistance > 0f) resistance = 0f;
                damage = LevelCalculationService.ClampNegativeDelta(damage, maxDefenseReduction);
                protection = LevelCalculationService.ClampNegativeDelta(protection, maxDefenseReduction);
                resistance = LevelCalculationService.ClampNegativeDelta(resistance, maxDefenseReduction);
            }

            // Max health: apply from original baseline (idempotent).
            ApplyMaxHealthFromBaseline(stats, character, marker, level, healthPct, maxHealthReduction, minHealthFlat);

            // Impact resistance from original baseline.
            Stat impactStat = CharacterStatAccessor.GetStat(stats, CharacterStats.StatType.ImpactResistance);
            if (impactStat == null)
                impactStat = CharacterStatAccessor.GetStatByFieldName(stats, "m_impactResistance");
            if (impactStat != null)
            {
                float baseVal = marker != null && marker.StatBaselinesCaptured ? marker.OriginalImpactResistanceBase : CharacterStatAccessor.GetStatBaseValue(impactStat);
                CharacterStatAccessor.SetStatBaseValue(impactStat, baseVal + impactDelta);
            }

            DamageType.Types element = (DamageType.Types)data.ElementType;
            bool hasElement = EnemyLevelPolicy.ShouldApplyElementalStats(level, (int)element);

            // Reset elemental deltas to baseline first (idempotent, also clears previous opposite).
            foreach (DamageType.Types dt in ColorTintService.EligibleElementTypes)
            {
                ApplyElementDeltaFromBaseline(stats, marker, dt, 0f, 0f, 0f);
            }

            if (hasElement)
            {
                ApplyElementDeltaFromBaseline(stats, marker, element, damage, protection, resistance);

                if (DamageTypeOppositionService.TryGetOpposite(element, out DamageType.Types opposite))
                {
                    float ratio = StatScalingConfig.OppositeDefensePenaltyRatio != null ? StatScalingConfig.OppositeDefensePenaltyRatio.Value : 0.5f;
                    float oppResPerLevel = StatScalingConfig.OppositeDamageResistancePerLevel != null ? StatScalingConfig.OppositeDamageResistancePerLevel.Value : 3.5f;
                    float oppProt = -(Math.Abs(protection) * ratio);
                    float oppRes = -(Math.Abs(oppResPerLevel) * Math.Abs(level));
                    if (level < 0)
                    {
                        // Under-leveled enemies never receive bonuses, even as opposite-element side effects.
                        if (oppProt > 0f) oppProt = 0f;
                        if (oppRes > 0f) oppRes = 0f;
                    }
                    oppProt = LevelCalculationService.ClampNegativeDelta(oppProt, maxDefenseReduction);
                    oppRes = LevelCalculationService.ClampNegativeDelta(oppRes, maxDefenseReduction);
                    ApplyElementDeltaFromBaseline(stats, marker, opposite, 0f, oppProt, oppRes);
                }

                // Normalize neutral resistances (not assigned, not opposite) toward cap from original baseline.
                ApplyNeutralResistanceNormalization(stats, marker, element, level);
            }

            try { stats.UpdateStats(); } catch { }

            OutwardEnemiesLevelsPlugin.LogMessage($"Applied stats uid={GetCharacterUid(character)} lvl={level} elem={(hasElement ? element.ToString() : "None")} hpMult={LevelCalculationService.GetHealthMultiplier(level, healthPct, maxHealthReduction):0.###} dmg={damage:+0.##;-0.##;0} prot={protection:+0.##;-0.##;0} res={resistance:+0.##;-0.##;0} impact={impactDelta:+0.##;-0.##;0}");
        }

        private static void CaptureStatBaselines(CharacterStats stats, EnemyLevelMarker marker)
        {
            if (stats == null || marker == null || marker.StatBaselinesCaptured)
                return;
            try
            {
                Stat maxHealth = CharacterStatAccessor.GetStat(stats, CharacterStats.StatType.MaxHealth);
                marker.OriginalMaxHealthBase = maxHealth != null ? CharacterStatAccessor.GetStatBaseValue(maxHealth) : stats.MaxHealth;

                Stat impact = CharacterStatAccessor.GetStat(stats, CharacterStats.StatType.ImpactResistance);
                marker.OriginalImpactResistanceBase = impact != null ? CharacterStatAccessor.GetStatBaseValue(impact) : 0f;

                foreach (DamageType.Types dt in ColorTintService.EligibleElementTypes)
                {
                    int k = (int)dt;
                    Stat d = CharacterStatAccessor.GetDamageStat(stats, dt);
                    Stat p = CharacterStatAccessor.GetProtectionStat(stats, dt);
                    Stat r = CharacterStatAccessor.GetResistanceStat(stats, dt);
                    marker.OriginalDamageBase[k] = d != null ? CharacterStatAccessor.GetStatBaseValue(d) : 0f;
                    marker.OriginalProtectionBase[k] = p != null ? CharacterStatAccessor.GetStatBaseValue(p) : 0f;
                    marker.OriginalResistanceBase[k] = r != null ? CharacterStatAccessor.GetStatBaseValue(r) : 0f;
                }
                marker.StatBaselinesCaptured = true;
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"CaptureStatBaselines failed: {ex.Message}");
            }
        }

        private static void ApplyMaxHealthFromBaseline(CharacterStats stats, Character character, EnemyLevelMarker marker, int level, float healthPctPerLevel, float maxHealthReductionPercent, float minHealthFlat)
        {
            try
            {
                Stat maxHealthStat = CharacterStatAccessor.GetStat(stats, CharacterStats.StatType.MaxHealth);
                if (maxHealthStat == null)
                    maxHealthStat = CharacterStatAccessor.GetStatByFieldName(stats, "m_maxHealthStat");
                if (maxHealthStat == null)
                    return;
                float originalBase = marker != null && marker.StatBaselinesCaptured ? marker.OriginalMaxHealthBase : CharacterStatAccessor.GetStatBaseValue(maxHealthStat);
                float mult = LevelCalculationService.GetHealthMultiplier(level, healthPctPerLevel, maxHealthReductionPercent);
                float targetBase = originalBase * mult;
                if (level < 0 && minHealthFlat > 0f && targetBase < minHealthFlat)
                    targetBase = minHealthFlat;
                CharacterStatAccessor.SetStatBaseValue(maxHealthStat, targetBase);
                try { stats.RefreshVitalMaxStat(false); } catch { }
                try { stats.UpdateStats(); } catch { }

                float activeMax = stats.ActiveMaxHealth;
                if (character != null)
                {
                    if (level > 0 && character.Health < activeMax)
                        character.Stats.SetHealth(activeMax);
                    else if (level < 0 && character.Health > activeMax)
                        character.Stats.SetHealth(activeMax);
                }
            }
            catch { }
        }

        private static void ApplyElementDeltaFromBaseline(CharacterStats stats, EnemyLevelMarker marker, DamageType.Types element, float damageDelta, float protectionDelta, float resistanceDelta)
        {
            int k = (int)element;
            Stat d = CharacterStatAccessor.GetDamageStat(stats, element);
            if (d != null)
            {
                float b = marker != null && marker.OriginalDamageBase.TryGetValue(k, out float dv) ? dv : CharacterStatAccessor.GetStatBaseValue(d);
                CharacterStatAccessor.SetStatBaseValue(d, b + damageDelta);
            }
            Stat p = CharacterStatAccessor.GetProtectionStat(stats, element);
            if (p != null)
            {
                float b = marker != null && marker.OriginalProtectionBase.TryGetValue(k, out float pv) ? pv : CharacterStatAccessor.GetStatBaseValue(p);
                CharacterStatAccessor.SetStatBaseValue(p, b + protectionDelta);
            }
            Stat r = CharacterStatAccessor.GetResistanceStat(stats, element);
            if (r != null)
            {
                float b = marker != null && marker.OriginalResistanceBase.TryGetValue(k, out float rv) ? rv : CharacterStatAccessor.GetStatBaseValue(r);
                CharacterStatAccessor.SetStatBaseValue(r, b + resistanceDelta);
            }
        }

        private static void ApplyNeutralResistanceNormalization(CharacterStats stats, EnemyLevelMarker marker, DamageType.Types assignedElement, int level)
        {
            if (stats == null || marker == null || level == 0) return;
            float step = StatScalingConfig.NeutralResistanceTowardCapPerLevel != null ? StatScalingConfig.NeutralResistanceTowardCapPerLevel.Value : 0f;
            float cap = StatScalingConfig.NeutralResistanceCap != null ? StatScalingConfig.NeutralResistanceCap.Value : 0f;
            if (step <= 0f) return;

            DamageType.Types opposite = DamageType.Types.Count;
            DamageTypeOppositionService.TryGetOpposite(assignedElement, out opposite);

            foreach (DamageType.Types dt in ColorTintService.EligibleElementTypes)
            {
                if (dt == assignedElement || dt == opposite) continue;
                int k = (int)dt;
                Stat r = CharacterStatAccessor.GetResistanceStat(stats, dt);
                if (r == null) continue;
                float original = marker.OriginalResistanceBase.TryGetValue(k, out float rv) ? rv : CharacterStatAccessor.GetStatBaseValue(r);

                // Move negative/low values upward toward cap (reversible; computed from original baseline).
                float total = Math.Abs(level) * step;
                float target = original;
                if (original < cap)
                    target = Math.Min(cap, original + total);
                // Values already at/above cap are left unchanged.

                CharacterStatAccessor.SetStatBaseValue(r, target);
            }
        }

        private static void ClearElementalStacks(CharacterStats stats)
        {
            try
            {
                foreach (DamageType.Types dt in ColorTintService.EligibleElementTypes)
                {
                    Stat d = CharacterStatAccessor.GetDamageStat(stats, dt);
                    StatStackService.RemoveRawStack(d, StatStackSource);
                    Stat p = CharacterStatAccessor.GetProtectionStat(stats, dt);
                    StatStackService.RemoveRawStack(p, StatStackSource);
                    StatStackService.RemoveRawStack(p, OppositeStatStackSource);
                    Stat r = CharacterStatAccessor.GetResistanceStat(stats, dt);
                    StatStackService.RemoveRawStack(r, StatStackSource);
                    StatStackService.RemoveRawStack(r, OppositeStatStackSource);
                }
                stats.UpdateStats();
            }
            catch { }
        }

        // Stat-type mapping helpers moved to CharacterStatAccessor. Kept no-op wrappers removed intentionally.

        public static CharacterStats.StatType? GetProtectionStatType(DamageType.Types element) => CharacterStatAccessor.GetProtectionStatType(element);
        public static CharacterStats.StatType? GetResistanceStatType(DamageType.Types element) => CharacterStatAccessor.GetResistanceStatType(element);
        public static CharacterStats.StatType? GetDamageStatType(DamageType.Types element) => CharacterStatAccessor.GetDamageStatType(element);

        public static void ApplyScale(Character character, EnemyLevelData data)
        {
            try
            {
                if (data == null || data.Level == 0)
                    return;
                float mult = LevelCalculationService.GetScaleMultiplier(data.Level, VisualConfig.ScalePerLevel.Value);
                ApplyScaleMultiplier(character, mult);
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyLevelService@ApplyScale error uid='{character?.UID}': {ex.Message}");
            }
        }

        public static void ApplyScaleMultiplier(Character character, float mult)
        {
            if (character == null)
                return;
            if (mult <= 0.01f)
                mult = 0.01f;

            var marker = character.GetComponent<OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker>();
            if (marker == null)
                marker = character.gameObject.AddComponent<OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker>();

            Transform t = character.transform;
            if (t == null)
                return;

            if (!marker.HasOriginalScale)
            {
                marker.OriginalLocalScale = t.localScale;
                marker.HasOriginalScale = true;
                CaptureBaseController(marker, character);
            }

            // Apply from original scale so config live-updates don't compound.
            t.localScale = marker.OriginalLocalScale * mult;
            marker.AppliedScaleMultiplier = mult;

            bool scaleController = VisualConfig.ScaleCharacterController != null && VisualConfig.ScaleCharacterController.Value;
            if (scaleController)
            {
                // Optional/manual mode. Unity already scales CharacterController with transform.localScale,
                // so this can double-scale and is OFF by default.
                ApplyControllerScale(marker, character, mult);
            }
            else if (marker.HasOriginalController)
            {
                // Ensure we are not leaving stale manual scaling behind.
                RestoreControllerScale(marker, character);
            }

            LogScaleDiagnostics(character, marker, mult, scaleController);
        }

        private static void CaptureBaseController(OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker, Character character)
        {
            CharacterController cc = character != null ? character.GetComponent<CharacterController>() : null;
            if (cc == null)
                return;
            marker.HasOriginalController = true;
            marker.OriginalControllerHeight = cc.height;
            marker.OriginalControllerRadius = cc.radius;
            marker.OriginalControllerCenter = cc.center;
            marker.OriginalControllerStepOffset = cc.stepOffset;
        }

        private static void ApplyControllerScale(OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker, Character character, float mult)
        {
            if (marker == null || !marker.HasOriginalController)
                return;
            CharacterController cc = character != null ? character.GetComponent<CharacterController>() : null;
            if (cc == null)
                return;
            cc.height = marker.OriginalControllerHeight * mult;
            cc.radius = marker.OriginalControllerRadius * mult;
            cc.center = marker.OriginalControllerCenter * mult;
            cc.stepOffset = marker.OriginalControllerStepOffset * mult;
        }

        private static void RestoreControllerScale(OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker, Character character)
        {
            if (marker == null || !marker.HasOriginalController)
                return;
            CharacterController cc = character != null ? character.GetComponent<CharacterController>() : null;
            if (cc == null)
                return;
            cc.height = marker.OriginalControllerHeight;
            cc.radius = marker.OriginalControllerRadius;
            cc.center = marker.OriginalControllerCenter;
            cc.stepOffset = marker.OriginalControllerStepOffset;
        }

        private static void LogScaleDiagnostics(Character character, EnemyLevelMarker marker, float mult, bool scaleController)
        {
            try
            {
                if (character == null) return;
                CharacterController cc = character.GetComponent<CharacterController>();
                string ccInfo = cc == null ? "cc=<none>" : $"cc(h={cc.height:0.###},r={cc.radius:0.###},c={cc.center.y:0.###},step={cc.stepOffset:0.###},detect={cc.detectCollisions})";

                string agentInfo = "agent=<none>";
                try
                {
                    // UnityEngine.AI.NavMeshAgent is common; avoid hard dependency by reflection-less type lookup via component name.
                    Component agent = character.GetComponent("NavMeshAgent");
                    if (agent != null)
                    {
                        Type t = agent.GetType();
                        object h = t.GetProperty("height")?.GetValue(agent, null);
                        object r = t.GetProperty("radius")?.GetValue(agent, null);
                        object bo = t.GetProperty("baseOffset")?.GetValue(agent, null);
                        agentInfo = $"agent(h={h},r={r},baseOffset={bo})";
                    }
                }
                catch { agentInfo = "agent=<err>"; }

                OutwardEnemiesLevelsPlugin.LogDebug($"Scale uid={GetCharacterUid(character)} name={character.Name} lvl={(marker?.Data != null ? marker.Data.Level : 0)} mult={mult:0.###} scaleController={scaleController} localScale={character.transform.localScale} {ccInfo} {agentInfo}");
            }
            catch { }
        }

        public static void ApplyTint(Character character, EnemyLevelData data)
        {
            EnemyLevelMarker marker = character != null ? character.GetComponent<EnemyLevelMarker>() : null;
            ApplyTint(character, data, marker, true);
        }

        public static void RefreshAppliedVisuals(EnemyLevelMarker marker)
        {
            if (marker == null || !marker.Applied || marker.Data == null || marker.Data.Level == 0)
                return;

            try
            {
                Character character = marker.GetComponent<Character>();
                if (character == null)
                    return;
                ApplyTint(character, marker.Data, marker, force: true);
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"EnemyLevelService.RefreshAppliedVisuals error: {ex.Message}");
            }
        }

        public static void ApplyTint(Character character, EnemyLevelData data, EnemyLevelMarker marker, bool force)
        {
            try
            {
                if (character == null || data == null || data.Level == 0)
                    return;

                if (marker == null)
                    marker = character.GetComponent<EnemyLevelMarker>();

                bool tintEnabled = VisualConfig.EnableTint != null && VisualConfig.EnableTint.Value;
                float tintIntensity = VisualConfig.TintIntensityPerLevel != null ? VisualConfig.TintIntensityPerLevel.Value : 0.35f;
                bool deepScan = VisualConfig.DeepTintScan != null && VisualConfig.DeepTintScan.Value;
                bool hasElement = data.Level != 0 && ColorTintService.IsEligibleElement((DamageType.Types)data.ElementType);
                int fxId = GetFxRootId(character);
                int fxToken = GetFxContentToken(character);
                string sig = string.Join("|",
                    tintEnabled ? "1" : "0",
                    hasElement ? "E" : "N",
                    data.ElementType.ToString(),
                    data.AbsoluteLevel.ToString(),
                    tintIntensity.ToString("0.####", CultureInfo.InvariantCulture),
                    deepScan ? "D" : "R",
                    fxId.ToString(),
                    fxToken.ToString());

                if (!force && marker != null && string.Equals(marker.AppliedTintSignature, sig, StringComparison.Ordinal))
                    return;

                // No tint when disabled or no eligible element.
                if (!tintEnabled || !hasElement)
                {
                    if (marker != null && marker.TintSnapshotTaken)
                        RestoreTintSnapshot(character, marker);
                    if (marker != null)
                    {
                        marker.AppliedTintSignature = sig;
                        marker.AppliedFxRootId = fxId;
                    }
                    return;
                }

                List<GameObject> roots = GetTintRoots(character);
                for (int i = 0; i < roots.Count; i++)
                {
                    ColorTintService.ApplyTintToHierarchy(
                        roots[i],
                        (DamageType.Types)data.ElementType,
                        data.AbsoluteLevel,
                        tintIntensity,
                        marker,
                        deepScan);
                }

                if (marker != null)
                {
                    marker.AppliedTintSignature = sig;
                    marker.AppliedFxRootId = fxId;
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyLevelService@ApplyTint error uid='{character?.UID}': {ex.Message}");
            }
        }

        private static int GetFxRootId(Character character)
        {
            try
            {
                Transform fx = character != null ? character.FXTransform : null;
                return fx != null ? fx.GetInstanceID() : 0;
            }
            catch { return 0; }
        }

        private static int GetFxContentToken(Character character)
        {
            // Cheap token that changes when skill/projectile FX objects are spawned/despawned under FX root.
            try
            {
                Transform fx = character != null ? character.FXTransform : null;
                if (fx == null) return 0;
                unchecked
                {
                    int token = fx.childCount * 397;
                    // Sample a few child ids for cases where count stays same but objects swap.
                    int count = fx.childCount;
                    for (int i = 0; i < count && i < 12; i++)
                    {
                        Transform c = fx.GetChild(i);
                        if (c != null) token = (token * 31) ^ c.GetInstanceID();
                    }
                    return token;
                }
            }
            catch { return 0; }
        }

        public static List<GameObject> GetTintRoots(Character character)
        {
            List<GameObject> roots = new List<GameObject>(4);
            if (character == null)
                return roots;

            void AddRoot(GameObject go)
            {
                if (go == null) return;
                for (int i = 0; i < roots.Count; i++)
                    if (ReferenceEquals(roots[i], go)) return;
                roots.Add(go);
            }

            AddRoot(character.gameObject);

            // FX are instantiated outside the character hierarchy (see Character.InitFXs / FXTransform).
            try
            {
                Transform fx = character.FXTransform;
                if (fx != null)
                    AddRoot(fx.gameObject);
            }
            catch { }

            // Also try common FX component/property names via reflection (scene instances only).
            TryAddSceneObjectRootByMember(character, "CharacterFX", roots, AddRoot);
            TryAddSceneObjectRootByMember(character, "SpecialEffects", roots, AddRoot);

            return roots;
        }

        private static void TryAddSceneObjectRootByMember(Character character, string memberName, List<GameObject> roots, Action<GameObject> addRoot)
        {
            try
            {
                Type t = character.GetType();
                const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
                System.Reflection.PropertyInfo p = t.GetProperty(memberName, flags);
                object val = null;
                if (p != null && p.CanRead && p.GetIndexParameters().Length == 0)
                    val = p.GetValue(character, null);
                else
                {
                    System.Reflection.FieldInfo f = t.GetField(memberName, flags);
                    if (f != null) val = f.GetValue(character);
                }

                if (val is Component c && c != null && c.gameObject != null && c.gameObject.scene.IsValid())
                    addRoot(c.gameObject);
                else if (val is GameObject go && go != null && go.scene.IsValid())
                    addRoot(go);
                else if (val is Transform tr && tr != null && tr.gameObject != null && tr.gameObject.scene.IsValid())
                    addRoot(tr.gameObject);
            }
            catch { }
        }

        private static void RestoreTintSnapshot(Character character, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker)
        {
            if (character == null || marker == null)
                return;
            try
            {
                HashSet<int> visitedRenderers = new HashSet<int>();
                HashSet<int> visitedMaterials = new HashSet<int>();
                List<GameObject> roots = GetTintRoots(character);
                for (int rIndex = 0; rIndex < roots.Count; rIndex++)
                {
                    GameObject root = roots[rIndex];
                    if (root == null) continue;

                    Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        Renderer r = renderers[i];
                        if (r == null) continue;
                        int rid = r.GetInstanceID();
                        if (!visitedRenderers.Add(rid))
                            continue;

                        if (r is SpriteRenderer sr)
                        {
                            if (marker.OriginalRendererColors.TryGetValue(sid(sr), out Color c))
                                sr.color = c;
                            continue;
                        }

                        Material[] mats = r.materials;
                        for (int m = 0; m < mats.Length; m++)
                        {
                            Material mat = mats[m];
                            if (mat == null) continue;
                            int mid = mat.GetInstanceID();
                            if (!visitedMaterials.Add(mid))
                                continue;
                            if (!marker.OriginalMaterialColors.TryGetValue(mid, out Dictionary<string, Color> props))
                                continue;
                            foreach (var kv in props)
                            {
                                if (mat.HasProperty(kv.Key))
                                    mat.SetColor(kv.Key, kv.Value);
                            }
                        }
                    }
                }

                // Restore particle system start colors.
                if (marker.OriginalParticleStartColors.Count > 0)
                {
                    for (int rIndex = 0; rIndex < roots.Count; rIndex++)
                    {
                        GameObject root = roots[rIndex];
                        if (root == null) continue;
                        ParticleSystem[] particles = root.GetComponentsInChildren<ParticleSystem>(true);
                        for (int i = 0; i < particles.Length; i++)
                        {
                            ParticleSystem ps = particles[i];
                            if (ps == null) continue;
                            if (marker.OriginalParticleStartColors.TryGetValue(ps.GetInstanceID(), out var original))
                            {
                                var main = ps.main;
                                main.startColor = original;
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private static int sid(SpriteRenderer sr) => sr != null ? sr.GetInstanceID() : 0;
    }
}
