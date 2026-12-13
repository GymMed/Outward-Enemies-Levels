using System;
using System.Collections.Generic;
using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Utility.Extensions;
using UnityEngine;

namespace OutwardEnemiesLevels.Services
{
    /// <summary>
    /// Mutates enemy-owned status effect component instances (not global prefabs).
    /// Creates at most one minimal companion component per source when a combo requires two statuses.
    /// No GO cloning, no source-GO toggling, no EffectSynchronizer dictionary mutation.
    /// </summary>
    public static class StatusEffectInstanceApplier
    {
        public static void ApplyToCharacter(Character character, EnemyLevelData data)
        {
            if (character == null || data == null || data.Level == 0)
                return;

            if (!EnemyLevelService.IsEligibleEnemy(character))
                return;

            EnemyLevelMarker marker = character.GetComponent<EnemyLevelMarker>();
            if (marker == null)
                marker = character.gameObject.AddComponent<EnemyLevelMarker>();

            DamageType.Types element = (DamageType.Types)data.ElementType;
            bool canRemap = data.Level != 0 && ColorTintService.IsEligibleElement(element);
            DamageType.Types targetElement = canRemap ? element : DamageType.Types.Count;
            float multiplier = GetBuildupMultiplier(data.Level);

            int changed = 0;
            int companions = 0;
            List<AddStatusEffectBuildUp> buildUps = EnemyComponentScanService.GetComponents<AddStatusEffectBuildUp>(character);
            for (int i = 0; i < buildUps.Count; i++)
            {
                if (ApplyBuildUp(buildUps[i], marker, canRemap, targetElement, multiplier, ref companions))
                    changed++;
            }

            List<AddStatusEffect> direct = EnemyComponentScanService.GetComponents<AddStatusEffect>(character);
            for (int i = 0; i < direct.Count; i++)
            {
                if (ApplyDirect(direct[i], marker, canRemap, targetElement))
                    changed++;
            }

            OutwardEnemiesLevelsPlugin.LogDebug($"StatusEffectInstanceApplier uid={EnemyLevelService.GetCharacterUid(character)} lvl={data.Level} elem={targetElement} canRemap={canRemap} buildUps={buildUps.Count} direct={direct.Count} changed={changed} companions={companions}");
        }

        private static float GetBuildupMultiplier(int level)
        {
            var cfg = OutwardEnemiesLevels.BepInEx.Configs.StatusEffectConfig.StatusBuildupPercentPerLevel;
            bool enabled = OutwardEnemiesLevels.BepInEx.Configs.StatusEffectConfig.ScaleStatusBuildupByLevel != null
                && OutwardEnemiesLevels.BepInEx.Configs.StatusEffectConfig.ScaleStatusBuildupByLevel.Value;
            if (!enabled)
                return 1f;
            float perLevel = cfg != null ? cfg.Value : 0f;
            float mult = 1f + (level * (perLevel / 100f));
            if (mult < 0.05f) mult = 0.05f;
            if (mult > 10f) mult = 10f;
            return mult;
        }

        private static bool ApplyBuildUp(AddStatusEffectBuildUp effect, EnemyLevelMarker marker, bool canRemap, DamageType.Types targetElement, float multiplier, ref int companions)
        {
            if (effect == null || effect.gameObject == null || !effect.gameObject.scene.IsValid())
                return false;

            // Never mutate our own companion components here; they are managed by their source.
            if (IsOwnedCompanion(effect))
                return false;

            StatusEffectSnapshot snap = GetOrCreateSnapshot(marker, effect);
            if (snap == null)
                return false;

            bool changed = false;
            float targetBuildUp = snap.OriginalBuildUpValue * multiplier;
            StatusEffect desired = snap.OriginalStatus;

            if (canRemap && snap.OriginalStatus != null
                && OutwardEnemiesLevels.BepInEx.Configs.StatusEffectConfig.RemapElementalStatuses != null
                && OutwardEnemiesLevels.BepInEx.Configs.StatusEffectConfig.RemapElementalStatuses.Value)
            {
                string sourceId = StatusEffectCatalogService.GetIdentifier(snap.OriginalStatus);
                string sourceName = StatusEffectCatalogService.GetDisplayName(snap.OriginalStatus);
                StatusEffectProfile sourceProfile = StatusEffectRemapPolicy.Classify(sourceId, sourceName);

                StatusEffectComboPlan combo = StatusEffectRemapPolicy.GetDoTComboPlan(sourceProfile.Category, targetElement);
                if (combo != null && combo.Apply)
                {
                    StatusEffect mainResolved = StatusEffectCatalogService.Resolve(combo.MainStatusId);
                    StatusEffect requiredResolved = StatusEffectCatalogService.Resolve(combo.RequiredStatusId);

                    if (mainResolved != null && requiredResolved != null)
                    {
                        // Source becomes the required status (e.g. Burning) so it is registered/evaluated first.
                        // Companion becomes the dependent main (e.g. Blaze/HolyBlaze) which requires Burning.
                        desired = requiredResolved;
                        targetBuildUp = snap.OriginalBuildUpValue * multiplier * Math.Max(0.05f, combo.RequiredBuildupMultiplier);

                        float mainBuildUp = snap.OriginalBuildUpValue * multiplier * Math.Max(0.05f, combo.MainBuildupMultiplier);
                        AddStatusEffectBuildUp comp = EffectCompanionService.EnsureBuildUpCompanion(effect, mainResolved, mainBuildUp);
                        if (comp != null)
                        {
                            companions++;
                            // Track companion snapshot as owned (OriginalStatus null => remove on reset).
                            int compId = comp.GetInstanceID();
                            if (!marker.StatusEffectSnapshots.ContainsKey(compId))
                            {
                                marker.StatusEffectSnapshots[compId] = new StatusEffectSnapshot
                                {
                                    OriginalStatus = null,
                                    OriginalBuildUpValue = 0f,
                                };
                            }
                        }

                        OutwardEnemiesLevelsPlugin.LogDebug($"StatusEffectInstanceApplier: DoT combo sourceId='{sourceId}' sourceName='{sourceName}' target={targetElement} required='{combo.RequiredStatusId}' main='{combo.MainStatusId}' reqBuildup={targetBuildUp:0.###} mainBuildup={mainBuildUp:0.###} comp={(comp != null ? comp.GetInstanceID().ToString() : "null")}");
                    }
                    else
                    {
                        // Fallback: if we cannot resolve both, remap source to main only (no companion).
                        StatusEffect fallback = mainResolved ?? requiredResolved;
                        if (fallback != null)
                        {
                            desired = fallback;
                            targetBuildUp = snap.OriginalBuildUpValue * multiplier * Math.Max(0.05f, combo.MainBuildupMultiplier);
                            OutwardEnemiesLevelsPlugin.LogDebug($"StatusEffectInstanceApplier: combo partial resolve sourceId='{sourceId}' target={targetElement} main='{combo.MainStatusId}' required='{combo.RequiredStatusId}'");
                        }
                        EffectCompanionService.RemoveCompanionsForSource(effect);
                    }
                }
                else
                {
                    // No combo: normal remap and clean up any stale companion.
                    EffectCompanionService.RemoveCompanionsForSource(effect);
                    StatusEffect resolved = ResolveRemapStatus(sourceId, sourceName, targetElement, out string[] candidates);
                    if (resolved != null)
                        desired = resolved;
                    else
                        OutwardEnemiesLevelsPlugin.LogDebug($"StatusEffectInstanceApplier: remap miss sourceId='{sourceId}' sourceName='{sourceName}' cat={sourceProfile.Category} target={targetElement} candidates={(candidates == null ? "<none>" : string.Join(",", candidates))}");
                }
            }
            else
            {
                // Remap disabled/not eligible: restore original and remove companions.
                EffectCompanionService.RemoveCompanionsForSource(effect);
            }

            if (!Mathf.Approximately(effect.BuildUpValue, targetBuildUp))
            {
                effect.BuildUpValue = targetBuildUp;
                changed = true;
            }

            if (!ReferenceEquals(effect.Status, desired))
            {
                effect.Status = desired;
                changed = true;
            }

            return changed;
        }

        private static bool ApplyDirect(AddStatusEffect effect, EnemyLevelMarker marker, bool canRemap, DamageType.Types targetElement)
        {
            if (effect == null || effect.gameObject == null || !effect.gameObject.scene.IsValid())
                return false;

            // Never mutate our own companion components here; they are managed by their source.
            if (IsOwnedCompanion(effect))
                return false;

            StatusEffectSnapshot snap = GetOrCreateSnapshot(marker, effect);
            if (snap == null)
                return false;

            StatusEffect desired = snap.OriginalStatus;
            int desiredChance = snap.OriginalBaseChancesToContract >= 0 ? snap.OriginalBaseChancesToContract : effect.BaseChancesToContract;

            if (canRemap && snap.OriginalStatus != null
                && OutwardEnemiesLevels.BepInEx.Configs.StatusEffectConfig.RemapElementalStatuses != null
                && OutwardEnemiesLevels.BepInEx.Configs.StatusEffectConfig.RemapElementalStatuses.Value)
            {
                string sourceId = StatusEffectCatalogService.GetIdentifier(snap.OriginalStatus);
                string sourceName = StatusEffectCatalogService.GetDisplayName(snap.OriginalStatus);
                StatusEffectProfile sourceProfile = StatusEffectRemapPolicy.Classify(sourceId, sourceName);

                StatusEffectComboPlan combo = StatusEffectRemapPolicy.GetDoTComboPlan(sourceProfile.Category, targetElement);
                if (combo != null && combo.Apply)
                {
                    StatusEffect mainResolved = StatusEffectCatalogService.Resolve(combo.MainStatusId);
                    StatusEffect requiredResolved = StatusEffectCatalogService.Resolve(combo.RequiredStatusId);

                    if (mainResolved != null && requiredResolved != null)
                    {
                        // Instant effect: source becomes required (Burning), companion becomes main (Blaze/HolyBlaze).
                        // No buildup exists; use chance multiplier as "slower" analogue (Option A).
                        desired = requiredResolved;
                        desiredChance = ScaleChance(snap.OriginalBaseChancesToContract, combo.RequiredBuildupMultiplier);

                        int mainChance = ScaleChance(snap.OriginalBaseChancesToContract, combo.MainBuildupMultiplier);
                        AddStatusEffect comp = EffectCompanionService.EnsureInstantCompanion(effect, mainResolved, mainChance);
                        if (comp != null)
                        {
                            int compId = comp.GetInstanceID();
                            if (!marker.StatusEffectSnapshots.ContainsKey(compId))
                            {
                                marker.StatusEffectSnapshots[compId] = new StatusEffectSnapshot
                                {
                                    OriginalStatus = null,
                                    OriginalBuildUpValue = 0f,
                                    OriginalBaseChancesToContract = -1,
                                };
                            }
                        }

                        OutwardEnemiesLevelsPlugin.LogDebug($"StatusEffectInstanceApplier: instant DoT combo sourceId='{sourceId}' sourceName='{sourceName}' target={targetElement} required='{combo.RequiredStatusId}' main='{combo.MainStatusId}' reqChance={desiredChance} mainChance={mainChance} comp={(comp != null ? comp.GetInstanceID().ToString() : "null")}");
                    }
                    else
                    {
                        StatusEffect fallback = mainResolved ?? requiredResolved;
                        if (fallback != null)
                        {
                            desired = fallback;
                            desiredChance = ScaleChance(snap.OriginalBaseChancesToContract, combo.MainBuildupMultiplier);
                        }
                        EffectCompanionService.RemoveCompanionsForSource(effect);
                    }
                }
                else
                {
                    EffectCompanionService.RemoveCompanionsForSource(effect);
                    StatusEffect resolved = ResolveRemapStatus(sourceId, sourceName, targetElement, out _);
                    if (resolved != null)
                        desired = resolved;
                }
            }
            else
            {
                EffectCompanionService.RemoveCompanionsForSource(effect);
            }

            bool changed = false;
            if (!ReferenceEquals(effect.Status, desired))
            {
                effect.Status = desired;
                changed = true;
            }

            if (snap.OriginalBaseChancesToContract >= 0 && effect.BaseChancesToContract != desiredChance)
            {
                effect.SetChanceToContract(desiredChance);
                changed = true;
            }

            return changed;
        }


        private static bool IsOwnedCompanion(Effect effect)
        {
            if (effect == null) return false;
            try
            {
                // Whole-GO companion (build-up style).
                var own = effect.GetComponent<EnemyLevelEffectCompanion>();
                if (own != null && own.SourceEffectInstanceId != 0 && own.CompanionComponentId == 0)
                    return true;

                // Same-GO instant companion: marker is on a child GO referencing this component id.
                var markers = effect.GetComponentsInChildren<EnemyLevelEffectCompanion>(true);
                if (markers != null)
                {
                    int id = effect.GetInstanceID();
                    for (int i = 0; i < markers.Length; i++)
                    {
                        var m = markers[i];
                        if (m != null && m.CompanionComponentId == id)
                            return true;
                    }
                }
            }
            catch { }
            return false;
        }
        private static int ScaleChance(int originalChance, float multiplier)
        {
            if (originalChance < 0) return originalChance;
            int scaled = (int)Math.Round(originalChance * multiplier);
            if (scaled < 1) scaled = 1;
            if (scaled > 100) scaled = 100;
            return scaled;
        }

        private static StatusEffectSnapshot GetOrCreateSnapshot(EnemyLevelMarker marker, AddStatusEffectBuildUp effect)
        {
            if (marker == null) return null;
            int id = effect.GetInstanceID();
            if (!marker.StatusEffectSnapshots.TryGetValue(id, out StatusEffectSnapshot snap))
            {
                snap = new StatusEffectSnapshot
                {
                    OriginalStatus = effect.Status,
                    OriginalBuildUpValue = effect.BuildUpValue,
                    OriginalBaseChancesToContract = -1,
                };
                marker.StatusEffectSnapshots[id] = snap;
            }
            return snap;
        }

        private static StatusEffectSnapshot GetOrCreateSnapshot(EnemyLevelMarker marker, AddStatusEffect effect)
        {
            if (marker == null) return null;
            int id = effect.GetInstanceID();
            if (!marker.StatusEffectSnapshots.TryGetValue(id, out StatusEffectSnapshot snap))
            {
                snap = new StatusEffectSnapshot
                {
                    OriginalStatus = effect.Status,
                    OriginalBuildUpValue = 0f,
                    OriginalBaseChancesToContract = effect.BaseChancesToContract,
                };
                marker.StatusEffectSnapshots[id] = snap;
            }
            return snap;
        }

        private static StatusEffect ResolveRemapStatus(string sourceId, string sourceName, DamageType.Types targetElement, out string[] candidates)
        {
            candidates = null;
            if (string.IsNullOrEmpty(sourceId) && string.IsNullOrEmpty(sourceName))
                return null;

            StatusEffectProfile profile = StatusEffectRemapPolicy.Classify(sourceId, sourceName);
            if (profile == null)
                return null;
            if (!StatusEffectRemapPolicy.TryResolveCandidates(profile.Identifier, targetElement, out candidates, out _))
            {
                // Fallback: classify by display name if identifier was ambiguous.
                if (!string.IsNullOrEmpty(sourceName) && !string.Equals(sourceName, sourceId, StringComparison.OrdinalIgnoreCase))
                    StatusEffectRemapPolicy.TryResolveCandidates(sourceName, targetElement, out candidates, out _);
            }

            if (candidates == null || candidates.Length == 0)
                return null;

            for (int i = 0; i < candidates.Length; i++)
            {
                string id = candidates[i];
                if (string.IsNullOrEmpty(id)) continue;
                if (string.Equals(id, sourceId, StringComparison.OrdinalIgnoreCase) || string.Equals(id, sourceName, StringComparison.OrdinalIgnoreCase))
                    continue;
                StatusEffect resolved = StatusEffectCatalogService.Resolve(id);
                if (resolved != null)
                    return resolved;
            }

            OutwardEnemiesLevelsPlugin.LogDebug($"StatusEffectInstanceApplier: no prefab resolved for source='{sourceId}' name='{sourceName}' target={targetElement} candidates={string.Join(",", candidates)}");
            return null;
        }
    }

}
