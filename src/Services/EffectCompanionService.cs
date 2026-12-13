using System;
using System.Reflection;
using OutwardEnemiesLevels.Utility.Extensions;
using UnityEngine;

namespace OutwardEnemiesLevels.Services
{
    /// <summary>
    /// Creates/removes small runtime companion effect components safely.
    /// No GO cloning, no source-GO toggling, no synchronizer dictionary mutation.
    /// </summary>
    public static class EffectCompanionService
    {
        private static FieldInfo _effectTypeSelectorField;
        private static FieldInfo _syncTypeField;
        private static FieldInfo _selectedEffectTypeNameField;

        public static AddStatusEffectBuildUp EnsureBuildUpCompanion(AddStatusEffectBuildUp source, StatusEffect status, float buildUpValue)
        {
            if (source == null || status == null || source.gameObject == null || !source.gameObject.scene.IsValid())
                return null;

            string wantedId = StatusEffectCatalogService.GetIdentifier(status);
            if (string.IsNullOrEmpty(wantedId))
                wantedId = status.name;

            AddStatusEffectBuildUp[] existing = source.GetComponents<AddStatusEffectBuildUp>();
            for (int i = 0; i < existing.Length; i++)
            {
                var e = existing[i];
                if (e == null || ReferenceEquals(e, source)) continue;
                var marker = e.GetComponent<EnemyLevelEffectCompanion>();
                if (marker == null || marker.SourceEffectInstanceId != source.GetInstanceID()) continue;
                if (!string.Equals(marker.StatusId, wantedId, StringComparison.OrdinalIgnoreCase)) continue;
                ConfigureBuildUp(e, status, buildUpValue);
                return e;
            }

            for (int i = 0; i < existing.Length; i++)
            {
                var e = existing[i];
                if (e == null || ReferenceEquals(e, source)) continue;
                var marker = e.GetComponent<EnemyLevelEffectCompanion>();
                if (marker == null || marker.SourceEffectInstanceId != source.GetInstanceID()) continue;
                if (StatusEffectCatalogService.MatchesKey(e.Status, wantedId) || string.Equals(StatusEffectCatalogService.GetIdentifier(e.Status), wantedId, StringComparison.OrdinalIgnoreCase))
                {
                    marker.StatusId = wantedId;
                    ConfigureBuildUp(e, status, buildUpValue);
                    return e;
                }
            }

            GameObject go = null;
            try
            {
                go = CreateCompanionGO(source, wantedId);
                var extra = go.AddComponent<AddStatusEffectBuildUp>();
                CopyCommonEffectConfig(source, extra);
                CopyBuildUpConfig(source, extra);
                ConfigureBuildUp(extra, status, buildUpValue);
                Mark(go, source.GetInstanceID(), wantedId);
                go.SetActive(true);
                OutwardEnemiesLevelsPlugin.LogDebug($"EffectCompanionService: created buildup companion status='{wantedId}' source={source.GetInstanceID()} comp={extra.GetInstanceID()} go={go.name}");
                return extra;
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"EffectCompanionService: create buildup failed for '{wantedId}': {ex.Message}");
                try { if (go != null) UnityEngine.Object.Destroy(go); } catch { }
                return null;
            }
        }

        public static AddStatusEffect EnsureInstantCompanion(AddStatusEffect source, StatusEffect status, int baseChancesToContract)
        {
            if (source == null || status == null || source.gameObject == null || !source.gameObject.scene.IsValid())
                return null;

            string wantedId = StatusEffectCatalogService.GetIdentifier(status);
            if (string.IsNullOrEmpty(wantedId))
                wantedId = status.name;

            // Prefer existing owned companion on same GO (subeffect-graph friendly) or child GO.
            AddStatusEffect[] existing = source.gameObject.GetComponents<AddStatusEffect>();
            for (int i = 0; i < existing.Length; i++)
            {
                var e = existing[i];
                if (e == null || ReferenceEquals(e, source)) continue;
                var marker = e.gameObject.GetComponent<EnemyLevelEffectCompanion>();
                if (marker == null || marker.SourceEffectInstanceId != source.GetInstanceID()) continue;
                if (!string.Equals(marker.StatusId, wantedId, StringComparison.OrdinalIgnoreCase)) continue;
                ConfigureInstant(e, status, baseChancesToContract);
                return e;
            }

            // Also check child-GO companions (older layout).
            AddStatusEffect[] childExisting = source.GetComponentsInChildren<AddStatusEffect>(true);
            for (int i = 0; i < childExisting.Length; i++)
            {
                var e = childExisting[i];
                if (e == null || ReferenceEquals(e, source)) continue;
                var marker = e.gameObject.GetComponent<EnemyLevelEffectCompanion>();
                if (marker == null || marker.SourceEffectInstanceId != source.GetInstanceID()) continue;
                if (StatusEffectCatalogService.MatchesKey(e.Status, wantedId) || string.Equals(StatusEffectCatalogService.GetIdentifier(e.Status), wantedId, StringComparison.OrdinalIgnoreCase))
                {
                    marker.StatusId = wantedId;
                    ConfigureInstant(e, status, baseChancesToContract);
                    return e;
                }
            }

            try
            {
                // Add to SAME GO (not child GO) so Blast/sub-effect graphs that inspect components on this GO can see it.
                var extra = source.gameObject.AddComponent<AddStatusEffect>();
                CopyCommonEffectConfig(source, extra);
                CopyInstantConfig(source, extra);
                ConfigureInstant(extra, status, baseChancesToContract);

                // Store ownership in a hidden marker component on the same GO only if none exists for this source.
                // We use a per-companion marker object on a tiny child GO for cleanup identity to avoid GO-wide deletion.
                var markerGo = new GameObject(source.gameObject.name + "_OEL_" + wantedId);
                markerGo.SetActive(false);
                markerGo.transform.SetParent(source.transform, false);
                markerGo.hideFlags = HideFlags.HideAndDontSave;
                var own = markerGo.AddComponent<EnemyLevelEffectCompanion>();
                own.SourceEffectInstanceId = source.GetInstanceID();
                own.StatusId = wantedId;
                own.CompanionComponentId = extra.GetInstanceID();
                markerGo.SetActive(true);

                OutwardEnemiesLevelsPlugin.LogDebug($"EffectCompanionService: created instant companion status='{wantedId}' source={source.GetInstanceID()} comp={extra.GetInstanceID()} sameGO={source.gameObject.name}");
                return extra;
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"EffectCompanionService: create instant failed for '{wantedId}': {ex.Message}");
                return null;
            }
        }

        public static void RemoveCompanionsForSource(Effect source)
        {
            if (source == null) return;
            try
            {
                var comps = source.GetComponentsInChildren<EnemyLevelEffectCompanion>(true);
                if (comps == null) return;
                for (int i = 0; i < comps.Length; i++)
                {
                    var m = comps[i];
                    if (m == null) continue;
                    if (m.SourceEffectInstanceId != source.GetInstanceID()) continue;
                    DestroyCompanionMarker(m, source);
                }
            }
            catch { }
        }

        public static void RemoveAllCompanions(Character character)
        {
            if (character == null) return;
            try
            {
                var markers = character.GetComponentsInChildren<EnemyLevelEffectCompanion>(true);
                if (markers == null) return;
                for (int i = 0; i < markers.Length; i++)
                {
                    var m = markers[i];
                    if (m == null) continue;
                    DestroyCompanionMarker(m, null);
                }
            }
            catch { }
        }

        private static void DestroyCompanionMarker(EnemyLevelEffectCompanion marker, Effect sourceHint)
        {
            if (marker == null) return;
            try
            {
                if (marker.CompanionComponentId != 0)
                {
                    // Companion component lives on source GO; marker is on a tiny child GO.
                    Effect src = sourceHint;
                    if (src == null)
                    {
                        // best effort: look up parent hierarchy
                        src = marker.GetComponentInParent<Effect>();
                    }
                    Transform root = src != null ? src.transform : marker.transform.parent;
                    DestroyComponentById<AddStatusEffect>(root, marker.CompanionComponentId);
                    DestroyComponentById<AddStatusEffectBuildUp>(root, marker.CompanionComponentId);
                }
            }
            catch { }

            try { if (marker.gameObject != null) UnityEngine.Object.Destroy(marker.gameObject); } catch { }
        }

        private static void DestroyComponentById<T>(Transform root, int instanceId) where T : Component
        {
            if (root == null || instanceId == 0) return;
            try
            {
                var comps = root.GetComponents<T>();
                for (int i = 0; i < comps.Length; i++)
                {
                    var c = comps[i];
                    if (c == null) continue;
                    if (c.GetInstanceID() == instanceId)
                    {
                        UnityEngine.Object.Destroy(c);
                        return;
                    }
                }
            }
            catch { }
        }

        private static GameObject CreateCompanionGO(Component source, string wantedId)
        {
            var go = new GameObject((source.gameObject.name ?? "Effect") + "_OEL_" + wantedId);
            go.SetActive(false);
            go.transform.SetParent(source.transform, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            return go;
        }

        private static void Mark(GameObject go, int sourceId, string wantedId)
        {
            var own = go.AddComponent<EnemyLevelEffectCompanion>();
            own.SourceEffectInstanceId = sourceId;
            own.StatusId = wantedId;
        }

        private static void ConfigureBuildUp(AddStatusEffectBuildUp effect, StatusEffect status, float buildUpValue)
        {
            effect.Status = status;
            effect.BuildUpValue = buildUpValue;
        }

        private static void ConfigureInstant(AddStatusEffect effect, StatusEffect status, int baseChancesToContract)
        {
            effect.Status = status;
            effect.SetChanceToContract(baseChancesToContract);
        }

        private static void CopyBuildUpConfig(AddStatusEffectBuildUp source, AddStatusEffectBuildUp target)
        {
            target.BuildUpMultiplier = source.BuildUpMultiplier;
            target.NoDealer = source.NoDealer;
            target.AffectController = source.AffectController;
            target.BypassCounter = source.BypassCounter;
        }

        private static void CopyInstantConfig(AddStatusEffect source, AddStatusEffect target)
        {
            // BaseChancesToContract is set by ConfigureInstant (scaled for combo).
            target.AffectController = source.AffectController;
            target.NoDealer = source.NoDealer;
            target.IgnoreStop = source.IgnoreStop;
            target.AdditionalLevel = source.AdditionalLevel;
            target.FxToTransferToStatus = source.FxToTransferToStatus;
        }

        private static void CopyCommonEffectConfig(Effect source, Effect target)
        {
            target.RequireRegistration = source.RequireRegistration;
            target.OverrideEffectCategory = source.OverrideEffectCategory;
            target.BasePotencyValue = source.BasePotencyValue;
            target.Delay = source.Delay;
            CopyEffectTypeSelector(source, target);
            CopySyncType(source, target);
        }

        private static void CopyEffectTypeSelector(Effect source, Effect target)
        {
            try
            {
                if (_effectTypeSelectorField == null)
                    _effectTypeSelectorField = typeof(Effect).GetField("m_effectType", BindingFlags.Instance | BindingFlags.NonPublic);

                if (_effectTypeSelectorField == null) return;
                object srcSelector = _effectTypeSelectorField.GetValue(source);
                object dstSelector = _effectTypeSelectorField.GetValue(target);

                if (srcSelector == null) return;

                if (dstSelector == null)
                {
                    dstSelector = Activator.CreateInstance(srcSelector.GetType());
                    _effectTypeSelectorField.SetValue(target, dstSelector);
                }

                if (dstSelector == null) return;

                if (_selectedEffectTypeNameField == null)
                    _selectedEffectTypeNameField = srcSelector.GetType().GetField("SelectedEffectTypeName", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

                if (_selectedEffectTypeNameField != null)
                {
                    object name = _selectedEffectTypeNameField.GetValue(srcSelector);
                    _selectedEffectTypeNameField.SetValue(dstSelector, name);
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"EffectCompanionService: copy effect type failed: {ex.Message}");
            }
        }

        private static void CopySyncType(Effect source, Effect target)
        {
            try
            {
                if (_syncTypeField == null)
                    _syncTypeField = typeof(Effect).GetField("m_SyncType", BindingFlags.Instance | BindingFlags.NonPublic);
                if (_syncTypeField == null) return;
                object v = _syncTypeField.GetValue(source);
                _syncTypeField.SetValue(target, v);
            }
            catch { }
        }
    }
}
