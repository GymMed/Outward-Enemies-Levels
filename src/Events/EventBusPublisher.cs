using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Utility.Enums;
using OutwardModsCommunicator.EventBus;
using System;
using System.Collections.Generic;

namespace OutwardEnemiesLevels.Events
{
    public static class EventBusPublisher
    {
        public const string Event_LevelsReset = "EnemiesLevels@LevelsReset";
        public const string Event_LevelApplied = "EnemiesLevels@LevelApplied";

        public static void PublishLevelsReset(string callerGuid, string sceneName, string reason)
        {
            try
            {
                EventPayload p = new EventPayload();
                AddIfNotEmpty(p, EventRegistryParamsHelper.Get(EventRegistryParams.CallerGUID).key, callerGuid);
                AddIfNotEmpty(p, EventRegistryParamsHelper.Get(EventRegistryParams.SceneName).key, sceneName);
                AddIfNotEmpty(p, EventRegistryParamsHelper.Get(EventRegistryParams.Reason).key, reason);
                EventBus.Publish(OutwardEnemiesLevelsPlugin.GUID, Event_LevelsReset, p);
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EventBusPublisher@PublishLevelsReset error: {ex.Message}");
            }
        }

        public static void PublishLevelApplied(string callerGuid, EnemyLevelData data, string sceneName, string reason)
        {
            if (data == null) return;
            try
            {
                EventPayload p = new EventPayload();
                AddIfNotEmpty(p, EventRegistryParamsHelper.Get(EventRegistryParams.CallerGUID).key, callerGuid);
                AddIfNotEmpty(p, EventRegistryParamsHelper.Get(EventRegistryParams.EnemyUid).key, data.EnemyUid);
                AddIfNotEmpty(p, EventRegistryParamsHelper.Get(EventRegistryParams.SceneName).key, sceneName);
                p[EventRegistryParamsHelper.Get(EventRegistryParams.Level).key] = data.Level;
                p[EventRegistryParamsHelper.Get(EventRegistryParams.ElementType).key] = data.ElementType;
                AddIfNotEmpty(p, EventRegistryParamsHelper.Get(EventRegistryParams.Reason).key, reason);
                EventBus.Publish(OutwardEnemiesLevelsPlugin.GUID, Event_LevelApplied, p);
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EventBusPublisher@PublishLevelApplied error: {ex.Message}");
            }
        }

        private static void AddIfNotEmpty(EventPayload payload, string key, string value)
        {
            if (payload == null || string.IsNullOrEmpty(key) || string.IsNullOrEmpty(value))
                return;
            payload[key] = value;
        }
    }
}
