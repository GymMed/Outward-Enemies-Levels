using System;
using System.Collections.Generic;
using OutwardEnemiesLevels.BepInEx.Configs;
using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Utility.Extensions;
using OutwardModsCommunicator;
using OutwardModsCommunicator.EventBus;

namespace OutwardEnemiesLevels.Services.LootIntegration
{
    /// <summary>
    /// Publishes loot rules to OutwardLootManager via OMC EventBus.
    /// Uses rule-registration events (AddLoot / RemoveOriginalLoot) scoped by enemy UID + scene area.
    /// Rules are upserted by lootId in OLM, so re-publishing on scene load is safe.
    /// </summary>
    public static class EnemyLootIntegrationService
    {
        private const string OlmEventBusNamespace = "gymmed.loot_manager_*";
        private const string SourceId = "gymmed.enemy_levels";
        private const string AddLootEvent = "AddLoot";
        private const string RemoveOriginalLootEvent = "RemoveOriginalLoot";
        private const string RemoveLootRuleByIdEvent = "RemoveLootRuleById";

        public static void ApplyForCharacter(Character character, EnemyLevelData data)
        {
            try
            {
                if (!IsEnabled())
                {
                    OutwardEnemiesLevelsPlugin.LogDebug("LootIntegration: skipped (EnableLootIntegration=false).");
                    return;
                }
                if (character == null || data == null) return;
                if (string.IsNullOrEmpty(data.EnemyUid)) return;

                EnemyStatusRemapProfile remapProfile = EnemyStatusRemapProfileService.Evaluate(character, (DamageType.Types)data.ElementType);
                SyncRulesForData(data, remapProfile, EnemyLootSceneContext.GetCurrentAreaEnum());
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"EnemyLootIntegrationService.ApplyForCharacter error: {ex.Message}");
            }
        }

        /// <summary>
        /// Re-registers loot rules for all saved level entries in the current character+scene.
        /// Call on scene load so rules survive scene restarts/session reloads.
        /// </summary>
        public static void SyncCurrentSceneRulesFromSave()
        {
            try
            {
                if (!IsEnabled())
                {
                    OutwardEnemiesLevelsPlugin.LogMessage("LootIntegration: scene sync skipped (EnableLootIntegration=false).");
                    return;
                }

                if (!SceneLevelPersistenceService.TryGetLocalCharacterUID(out string characterUid))
                {
                    OutwardEnemiesLevelsPlugin.LogMessage("LootIntegration: scene sync skipped (local character UID not available).");
                    return;
                }

                string sceneName = EnemyLootSceneContext.GetCurrentSceneName();
                AreaManager.AreaEnum? area = EnemyLootSceneContext.GetCurrentAreaEnum();
                IReadOnlyList<EnemyLevelData> entries = SceneLevelPersistenceService.GetEntries(characterUid, sceneName);
                if (entries == null || entries.Count == 0)
                {
                    OutwardEnemiesLevelsPlugin.LogDebug($"LootIntegration: scene sync no saved entries scene={sceneName}.");
                    return;
                }

                int synced = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    EnemyLevelData data = entries[i];
                    if (data == null || string.IsNullOrEmpty(data.EnemyUid))
                        continue;

                    // No live character here: use safe remap profile (no-switch => cheap legacy cap) unless level data proves otherwise.
                    EnemyStatusRemapProfile remapProfile = new EnemyStatusRemapProfile
                    {
                        CanSwitchDoTHexDebuff = false,
                        SwitchableStatusCount = 0
                    };
                    SyncRulesForData(data, remapProfile, area);
                    synced++;
                }

                OutwardEnemiesLevelsPlugin.LogMessage($"LootIntegration: scene sync complete scene={sceneName} area={area?.ToString() ?? "null"} entries={synced}");
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyLootIntegrationService.SyncCurrentSceneRulesFromSave error: {ex.Message}");
            }
        }

        public static void RemoveForCharacter(string uid)
        {
            try
            {
                if (string.IsNullOrEmpty(uid)) return;
                RemoveManagedRulesForUid(uid);
                OutwardEnemiesLevelsPlugin.LogDebug($"LootIntegration: removed loot rules for uid={uid}");
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"EnemyLootIntegrationService.RemoveForCharacter error: {ex.Message}");
            }
        }

        /// <summary>
        /// Removes all managed OLM loot rules for saved enemies in the current character+scene.
        /// Used when restarting/resetting enemy levels.
        /// </summary>
        public static void RemoveRulesForCurrentSceneSave()
        {
            try
            {
                if (!SceneLevelPersistenceService.TryGetLocalCharacterUID(out string characterUid))
                {
                    OutwardEnemiesLevelsPlugin.LogDebug("LootIntegration: reset cleanup skipped (no local character UID).");
                    return;
                }

                string sceneName = EnemyLootSceneContext.GetCurrentSceneName();
                IReadOnlyList<EnemyLevelData> entries = SceneLevelPersistenceService.GetEntries(characterUid, sceneName);
                if (entries == null || entries.Count == 0)
                {
                    OutwardEnemiesLevelsPlugin.LogDebug($"LootIntegration: reset cleanup no saved entries scene={sceneName}.");
                    return;
                }

                int removed = 0;
                for (int i = 0; i < entries.Count; i++)
                {
                    EnemyLevelData data = entries[i];
                    if (data == null || string.IsNullOrEmpty(data.EnemyUid)) continue;
                    RemoveRuleById(GetUnderlevelRuleId(data.EnemyUid));
                    RemoveRuleById(GetBonusRuleId(data.EnemyUid));
                    removed++;
                }

                OutwardEnemiesLevelsPlugin.LogMessage($"LootIntegration: removed loot rules for scene reset scene={sceneName} entries={removed}.");
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"EnemyLootIntegrationService.RemoveRulesForCurrentSceneSave error: {ex.Message}");
            }
        }

        private static void SyncRulesForData(EnemyLevelData data, EnemyStatusRemapProfile remapProfile, AreaManager.AreaEnum? area)
        {
            if (data == null || string.IsNullOrEmpty(data.EnemyUid))
                return;

            string uid = data.EnemyUid;
            EnemyLootPlan plan = EnemyLootRuleBuilder.Build(data, remapProfile);
            OutwardEnemiesLevelsPlugin.LogDebug($"LootIntegration: sync uid={uid} level={data.Level} area={area?.ToString() ?? "null"} canSwitchDoT/Hex/Debuff={remapProfile?.CanSwitchDoTHexDebuff ?? false} switchable={remapProfile?.SwitchableStatusCount ?? 0}");

            // Clean restart for this enemy: remove both managed IDs, then publish only the applicable rule.
            RemoveManagedRulesForUid(uid);

            if (plan != null && plan.ApplyUnderlevelRemoval && plan.UnderlevelRemovalPercent > 0f)
            {
                PublishUnderlevelRule(uid, area, plan);
                return;
            }

            PublishBonusRule(uid, data.Level, area, plan);
        }

        private static void RemoveManagedRulesForUid(string uid)
        {
            if (string.IsNullOrEmpty(uid)) return;
            RemoveRuleById(GetUnderlevelRuleId(uid));
            RemoveRuleById(GetBonusRuleId(uid));
        }

        private static void PublishUnderlevelRule(string uid, AreaManager.AreaEnum? area, EnemyLootPlan plan)
        {
            string ruleId = GetUnderlevelRuleId(uid);
            EventPayload payload = CreateBaseRulePayload(uid, ruleId, area);
            payload["removalMode"] = "ChanceBudgetPercent";
            payload["removalPercent"] = plan.UnderlevelRemovalPercent;
            payload["removalBudgetBasis"] = "DropChanceWeight";
            payload["useChanceWeightWhenAvailable"] = true; // compat

            EventBus.Publish(OlmEventBusNamespace, RemoveOriginalLootEvent, payload);
            OutwardEnemiesLevelsPlugin.LogDebug($"LootIntegration: underlevel rule uid={uid} pct={plan.UnderlevelRemovalPercent:0.##} basis=DropChanceWeight");
        }

        private static void PublishBonusRule(string uid, int level, AreaManager.AreaEnum? area, EnemyLootPlan plan)
        {
            if (plan == null || plan.BonusDrops == null || plan.BonusDrops.Count == 0)
                return;

            List<ItemDropChance> drops = new List<ItemDropChance>(plan.BonusDrops.Count);
            for (int i = 0; i < plan.BonusDrops.Count; i++)
            {
                EnemyLootDropSpec spec = plan.BonusDrops[i];
                if (spec == null || spec.ItemId <= 0 || spec.DropChance <= 0) continue;
                drops.Add(CreateDrop(spec.ItemId, spec.DropChance, spec.MinCount, spec.MaxCount));
            }
            if (drops.Count == 0)
                return;

            string ruleId = GetBonusRuleId(uid);
            EventPayload payload = CreateBaseRulePayload(uid, ruleId, area);
            payload["listOfItemDropChances"] = drops;
            // One roll per loot generation: at most 1 bonus item from this bundle.
            payload["emptyDropChance"] = 0;
            payload["maxDiceValue"] = 100;
            payload["minNumberOfDrops"] = 1;
            payload["maxNumberOfDrops"] = 1;

            EventBus.Publish(OlmEventBusNamespace, AddLootEvent, payload);
            OutwardEnemiesLevelsPlugin.LogDebug($"LootIntegration: bonus rule uid={uid} level={level} drops={drops.Count}");
        }

        private static void RemoveRuleById(string ruleId)
        {
            if (string.IsNullOrEmpty(ruleId)) return;
            EventPayload payload = new EventPayload
            {
                ["lootId"] = ruleId,
            };
            EventBus.Publish(OlmEventBusNamespace, RemoveLootRuleByIdEvent, payload);
        }

        private static EventPayload CreateBaseRulePayload(string enemyUid, string ruleId, AreaManager.AreaEnum? area)
        {
            EventPayload payload = new EventPayload
            {
                ["lootId"] = ruleId,
                ["sourceId"] = SourceId,
                ["enemyId"] = enemyUid,
            };

            if (area.HasValue)
                payload["area"] = area.Value;

            return payload;
        }

        private static string GetUnderlevelRuleId(string uid) => "elvl.under." + uid;
        private static string GetBonusRuleId(string uid) => "elvl.bonus." + uid;

        private static ItemDropChance CreateDrop(int itemId, int chance, int min, int max)
        {
            ItemDropChance drop = new ItemDropChance();
            drop.ItemID = itemId;
            drop.DropChance = chance;
            drop.MinDropCount = min < 1 ? 1 : min;
            drop.MaxDropCount = max < drop.MinDropCount ? drop.MinDropCount : max;
            drop.MinDiceRollValue = 0;
            drop.MaxDiceRollValue = 0;
            return drop;
        }

        private static bool IsEnabled()
        {
            return LootDropConfig.EnableLootIntegration == null || LootDropConfig.EnableLootIntegration.Value;
        }
    }
}
