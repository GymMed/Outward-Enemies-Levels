using OutwardEnemiesLevels.Utility.Enums;
using OutwardModsCommunicator.EventBus;
using System;

namespace OutwardEnemiesLevels.Events
{
    public static class EventBusRegister
    {
        public static void RegisterEvents()
        {
            EventBus.RegisterEvent(
                OutwardEnemiesLevelsPlugin.GUID,
                EventBusPublisher.Event_LevelsReset,
                "Published after enemy levels were reset/rerolled.",
                EventRegistryParamsHelper.Combine(
                    EventRegistryParamsHelper.Get(EventRegistryParams.CallerGUID),
                    EventRegistryParamsHelper.Get(EventRegistryParams.SceneName),
                    EventRegistryParamsHelper.Get(EventRegistryParams.Reason)
                )
            );

            EventBus.RegisterEvent(
                OutwardEnemiesLevelsPlugin.GUID,
                EventBusPublisher.Event_LevelApplied,
                "Published after a level was applied to an enemy.",
                EventRegistryParamsHelper.Combine(
                    EventRegistryParamsHelper.Get(EventRegistryParams.CallerGUID),
                    EventRegistryParamsHelper.Get(EventRegistryParams.EnemyUid),
                    EventRegistryParamsHelper.Get(EventRegistryParams.SceneName),
                    EventRegistryParamsHelper.Get(EventRegistryParams.Level),
                    EventRegistryParamsHelper.Get(EventRegistryParams.ElementType),
                    EventRegistryParamsHelper.Get(EventRegistryParams.Reason)
                )
            );

            EventBus.RegisterEvent(
                OutwardEnemiesLevelsPlugin.EVENTS_LISTENER_GUID,
                EventBusSubscriber.Event_ResetLevels,
                "Reset saved/applied enemy levels for the current character and optionally reroll active enemies.",
                EventRegistryParamsHelper.Combine(
                    EventRegistryParamsHelper.Get(EventRegistryParams.CallerGUID),
                    EventRegistryParamsHelper.Get(EventRegistryParams.SceneName),
                    EventRegistryParamsHelper.Get(EventRegistryParams.Reroll),
                    EventRegistryParamsHelper.Get(EventRegistryParams.ApplyToActive),
                    EventRegistryParamsHelper.Get(EventRegistryParams.Reason)
                )
            );

            EventBus.RegisterEvent(
                OutwardEnemiesLevelsPlugin.EVENTS_LISTENER_GUID,
                EventBusSubscriber.Event_SetEnemyLevel,
                "Set or reroll a level for a specific enemy UID (and optionally apply to active scene enemy).",
                EventRegistryParamsHelper.Combine(
                    EventRegistryParamsHelper.Get(EventRegistryParams.CallerGUID),
                    EventRegistryParamsHelper.Get(EventRegistryParams.EnemyUid),
                    EventRegistryParamsHelper.Get(EventRegistryParams.SceneName),
                    EventRegistryParamsHelper.Get(EventRegistryParams.Level),
                    EventRegistryParamsHelper.Get(EventRegistryParams.Random),
                    EventRegistryParamsHelper.Get(EventRegistryParams.MinLevel),
                    EventRegistryParamsHelper.Get(EventRegistryParams.MaxLevel),
                    EventRegistryParamsHelper.Get(EventRegistryParams.ElementType),
                    EventRegistryParamsHelper.Get(EventRegistryParams.Persist),
                    EventRegistryParamsHelper.Get(EventRegistryParams.ApplyNow),
                    EventRegistryParamsHelper.Get(EventRegistryParams.Reason)
                )
            );
        }
    }
}
