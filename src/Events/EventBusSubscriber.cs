using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Services;
using OutwardEnemiesLevels.Utility.Enums;
using OutwardModsCommunicator.EventBus;
using System;

namespace OutwardEnemiesLevels.Events
{
    public static class EventBusSubscriber
    {
        public const string Event_ResetLevels = "EnemiesLevels@ResetLevels";
        public const string Event_SetEnemyLevel = "EnemiesLevels@SetEnemyLevel";

        public static void AddSubscribers()
        {
            EventBus.Subscribe(OutwardEnemiesLevelsPlugin.EVENTS_LISTENER_GUID, Event_ResetLevels, OnResetLevels);
            EventBus.Subscribe(OutwardEnemiesLevelsPlugin.EVENTS_LISTENER_GUID, Event_SetEnemyLevel, OnSetEnemyLevel);
        }

        private static void OnResetLevels(EventPayload payload)
        {
            try
            {
                string caller = GetString(payload, EventRegistryParams.CallerGUID);
                string scene = GetString(payload, EventRegistryParams.SceneName);
                bool reroll = GetBool(payload, EventRegistryParams.Reroll, true);
                bool applyToActive = GetBool(payload, EventRegistryParams.ApplyToActive, true);
                string reason = GetString(payload, EventRegistryParams.Reason);

                OutwardEnemiesLevelsPlugin.Instance?.QueueResetLevels(reroll, applyToActive, scene, caller, string.IsNullOrEmpty(reason) ? "omc reset" : reason);
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EventBusSubscriber@OnResetLevels error: {ex.Message}");
            }
        }

        private static void OnSetEnemyLevel(EventPayload payload)
        {
            try
            {
                string caller = GetString(payload, EventRegistryParams.CallerGUID);
                string enemyUid = GetString(payload, EventRegistryParams.EnemyUid);
                string scene = GetString(payload, EventRegistryParams.SceneName);
                string reason = GetString(payload, EventRegistryParams.Reason);
                bool random = GetBool(payload, EventRegistryParams.Random, false);
                bool persist = GetBool(payload, EventRegistryParams.Persist, true);
                bool applyNow = GetBool(payload, EventRegistryParams.ApplyNow, true);

                if (string.IsNullOrEmpty(enemyUid))
                {
                    OutwardEnemiesLevelsPlugin.LogMessage("EventBusSubscriber@OnSetEnemyLevel missing enemyUid.");
                    return;
                }

                int? element = GetNullableInt(payload, EventRegistryParams.ElementType);
                int level;
                if (random || !HasValue(payload, EventRegistryParams.Level))
                {
                    int min = GetInt(payload, EventRegistryParams.MinLevel, OutwardEnemiesLevels.BepInEx.Configs.LevelGenerationConfig.MinLevel.Value);
                    int max = GetInt(payload, EventRegistryParams.MaxLevel, OutwardEnemiesLevels.BepInEx.Configs.LevelGenerationConfig.MaxLevel.Value);
                    float days = EnemyLevelService.GetCurrentGameDays();
                    level = LevelCalculationService.RollLevel(
                        min,
                        max,
                        OutwardEnemiesLevels.BepInEx.Configs.SpawnChanceConfig.BaseStarChancePercent.Value,
                        days,
                        OutwardEnemiesLevels.BepInEx.Configs.SpawnChanceConfig.ChanceGrowthWindowDays.Value,
                        OutwardEnemiesLevels.BepInEx.Configs.SpawnChanceConfig.ChanceGrowthPerWeekPercent.Value,
                        OutwardEnemiesLevels.BepInEx.Configs.LevelGenerationConfig.ShrinkChancePercent.Value,
                        new System.Random());
                }
                else
                {
                    level = GetInt(payload, EventRegistryParams.Level, 0);
                    int min = OutwardEnemiesLevels.BepInEx.Configs.LevelGenerationConfig.MinLevel.Value;
                    int max = OutwardEnemiesLevels.BepInEx.Configs.LevelGenerationConfig.MaxLevel.Value;
                    level = LevelCalculationService.ClampLevel(min, max, level);
                }

                if (level == 0)
                {
                    OutwardEnemiesLevelsPlugin.LogMessage($"EventBusSubscriber@OnSetEnemyLevel resolved level 0 for uid={enemyUid}; skipping.");
                    return;
                }

                DamageType.Types elementType = element.HasValue
                    ? (DamageType.Types)element.Value
                    : ColorTintService.GetRandomEligibleElement(new System.Random());

                if (!ColorTintService.IsEligibleElement(elementType))
                    elementType = ColorTintService.GetRandomEligibleElement(new System.Random());

                EnemyLevelData data = new EnemyLevelData
                {
                    EnemyUid = enemyUid,
                    Level = level,
                    ElementType = (int)elementType
                };

                OutwardEnemiesLevelsPlugin.Instance?.QueueSetEnemyLevel(data, persist, applyNow, scene, caller, string.IsNullOrEmpty(reason) ? "omc set" : reason);
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EventBusSubscriber@OnSetEnemyLevel error: {ex.Message}");
            }
        }

        private static string GetString(EventPayload payload, EventRegistryParams param)
        {
            if (payload == null) return null;
            var meta = EventRegistryParamsHelper.Get(param);
            return payload.Get<string>(meta.key, null);
        }

        private static bool GetBool(EventPayload payload, EventRegistryParams param, bool defaultValue)
        {
            if (payload == null) return defaultValue;
            var meta = EventRegistryParamsHelper.Get(param);
            return payload.Get<bool>(meta.key, defaultValue);
        }

        private static int GetInt(EventPayload payload, EventRegistryParams param, int defaultValue)
        {
            if (payload == null) return defaultValue;
            var meta = EventRegistryParamsHelper.Get(param);
            return payload.Get<int>(meta.key, defaultValue);
        }

        private static int? GetNullableInt(EventPayload payload, EventRegistryParams param)
        {
            if (payload == null) return null;
            var meta = EventRegistryParamsHelper.Get(param);
            if (!payload.TryGetValue(meta.key, out object raw) || raw == null) return null;
            try
            {
                if (raw is int i) return i;
                if (raw is long l) return (int)l;
                if (raw is float f) return (int)f;
                if (raw is double d) return (int)d;
                if (raw is string s && int.TryParse(s, out int parsed)) return parsed;
            }
            catch { }
            return null;
        }

        private static bool HasValue(EventPayload payload, EventRegistryParams param)
        {
            if (payload == null) return false;
            var meta = EventRegistryParamsHelper.Get(param);
            return payload.TryGetValue(meta.key, out object raw) && raw != null;
        }
    }
}
