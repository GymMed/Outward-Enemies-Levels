using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OutwardEnemiesLevels.Services
{
    /// <summary>
    /// Resolves StatusEffect prefabs by IdentifierName or display/name aliases.
    /// Reusable, case-insensitive, no fuzzy graph walk.
    /// </summary>
    public static class StatusEffectCatalogService
    {
        private static readonly Dictionary<string, StatusEffect> ByKey = new Dictionary<string, StatusEffect>(StringComparer.OrdinalIgnoreCase);
        private static int _builtFromCount = -1;
        private static FieldInfo _statusPrefabsField;

        public static string GetIdentifier(StatusEffect status)
        {
            if (status == null) return null;
            try
            {
                string id = status.IdentifierName;
                if (!string.IsNullOrEmpty(id)) return id;
            }
            catch { }
            try { return status.name; } catch { return null; }
        }

        public static string GetDisplayName(StatusEffect status)
        {
            if (status == null) return null;
            try
            {
                // StatusName is a localized/display property in Outward.
                string n = status.StatusName;
                if (!string.IsNullOrEmpty(n)) return n;
            }
            catch { }
            try { return status.name; } catch { return null; }
        }

        public static StatusEffect Resolve(string key)
        {
            if (string.IsNullOrEmpty(key))
                return null;

            EnsureIndex();

            if (ByKey.TryGetValue(key.Trim(), out StatusEffect cached) && cached != null)
                return cached;

            // Direct API lookup (authoritative for IdentifierName keys).
            try
            {
                ResourcesPrefabManager rpm = ResourcesPrefabManager.Instance;
                if (rpm != null)
                {
                    StatusEffect direct = rpm.GetStatusEffectPrefab(key);
                    if (direct != null)
                    {
                        IndexStatus(direct);
                        return direct;
                    }
                }
            }
            catch { }

            // Last-resort scan (handles name/alias mismatches like Burn/Scorched).
            try
            {
                StatusEffect[] all = Resources.FindObjectsOfTypeAll<StatusEffect>();
                for (int i = 0; i < all.Length; i++)
                {
                    StatusEffect s = all[i];
                    if (s == null) continue;
                    if (MatchesKey(s, key))
                    {
                        IndexStatus(s);
                        return s;
                    }
                }
            }
            catch { }

            return null;
        }

        public static bool MatchesKey(StatusEffect status, string key)
        {
            if (status == null || string.IsNullOrEmpty(key)) return false;
            string k = key.Trim();
            return string.Equals(GetIdentifier(status), k, StringComparison.OrdinalIgnoreCase)
                || string.Equals(GetDisplayName(status), k, StringComparison.OrdinalIgnoreCase)
                || string.Equals(status.name, k, StringComparison.OrdinalIgnoreCase);
        }

        private static void EnsureIndex()
        {
            try
            {
                Dictionary<string, StatusEffect> dict = GetStatusPrefabDictionary();
                int count = dict != null ? dict.Count : -1;
                if (count == _builtFromCount && ByKey.Count > 0)
                    return;

                if (dict != null)
                {
                    foreach (var kv in dict)
                    {
                        if (!string.IsNullOrEmpty(kv.Key) && kv.Value != null)
                            ByKey[kv.Key] = kv.Value;
                        IndexStatus(kv.Value);
                    }
                    _builtFromCount = count;
                }
            }
            catch { }
        }

        private static void IndexStatus(StatusEffect status)
        {
            if (status == null) return;
            AddKey(GetIdentifier(status), status);
            AddKey(GetDisplayName(status), status);
            try { AddKey(status.name, status); } catch { }
        }

        private static void AddKey(string key, StatusEffect status)
        {
            if (string.IsNullOrEmpty(key) || status == null) return;
            if (!ByKey.ContainsKey(key))
                ByKey[key] = status;
        }

        private static Dictionary<string, StatusEffect> GetStatusPrefabDictionary()
        {
            try
            {
                if (_statusPrefabsField == null)
                    _statusPrefabsField = typeof(ResourcesPrefabManager).GetField("STATUSEFFECT_PREFABS", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

                if (_statusPrefabsField != null)
                    return _statusPrefabsField.GetValue(null) as Dictionary<string, StatusEffect>;
            }
            catch { }
            return null;
        }
    }
}
