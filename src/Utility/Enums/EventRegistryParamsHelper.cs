using System;
using System.Collections.Generic;

namespace OutwardEnemiesLevels.Utility.Enums
{
    public static class EventRegistryParamsHelper
    {
        private static readonly Dictionary<EventRegistryParams, (string key, Type type, string description)> _registry
            = new Dictionary<EventRegistryParams, (string key, Type type, string description)>
            {
                [EventRegistryParams.CallerGUID] = ("callerGUID", typeof(string), "Optional caller mod GUID."),
                [EventRegistryParams.SceneName] = ("sceneName", typeof(string), "Optional scene name. Empty/null means current scene."),
                [EventRegistryParams.EnemyUid] = ("enemyUid", typeof(string), "Target enemy UID."),
                [EventRegistryParams.EnemyName] = ("enemyName", typeof(string), "Optional enemy name for logs/matching."),
                [EventRegistryParams.Level] = ("level", typeof(int), "Fixed level to apply."),
                [EventRegistryParams.MinLevel] = ("minLevel", typeof(int), "Optional min level for random rolls."),
                [EventRegistryParams.MaxLevel] = ("maxLevel", typeof(int), "Optional max level for random rolls."),
                [EventRegistryParams.Random] = ("random", typeof(bool), "If true, pick a random level."),
                [EventRegistryParams.ElementType] = ("elementType", typeof(int), "Optional DamageType.Types value."),
                [EventRegistryParams.Persist] = ("persist", typeof(bool), "Persist applied level to save (default true)."),
                [EventRegistryParams.ApplyNow] = ("applyNow", typeof(bool), "Apply immediately to active enemies (default true)."),
                [EventRegistryParams.Reroll] = ("reroll", typeof(bool), "When resetting, reroll active enemies after clear (default true)."),
                [EventRegistryParams.ApplyToActive] = ("applyToActive", typeof(bool), "Apply operation to active scene enemies (default true)."),
                [EventRegistryParams.Reason] = ("reason", typeof(string), "Optional reason for logs/events.")
            };

        public static (string key, Type type, string description) Get(EventRegistryParams param) => _registry[param];

        public static (string key, Type type, string description)[] Combine(params object[] items)
        {
            List<(string key, Type type, string description)> list = new List<(string key, Type type, string description)>();
            foreach (object item in items)
            {
                if (item is ValueTuple<string, Type, string> single)
                {
                    list.Add(single);
                }
                else if (item is ValueTuple<string, Type, string>[] array)
                {
                    list.AddRange(array);
                }
                else if (item != null)
                {
                    throw new ArgumentException($"Unsupported item type: {item.GetType().FullName}");
                }
            }
            return list.ToArray();
        }
    }
}
