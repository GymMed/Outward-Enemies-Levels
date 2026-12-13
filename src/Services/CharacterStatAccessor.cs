using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OutwardEnemiesLevels.Services
{
    /// <summary>
    /// Safe stat access for Outward CharacterStats.
    /// OutwardEnemiesBalancer shows GetStat(StatType) is not publicly callable in practice; use reflection and direct arrays.
    /// </summary>
    public static class CharacterStatAccessor
    {
        private static MethodInfo _getStatMethod;
        private static bool _getStatSearched;
        private static readonly object LockObj = new object();

        public static Stat GetStat(CharacterStats stats, CharacterStats.StatType statType)
        {
            if (stats == null)
                return null;

            try
            {
                EnsureGetStatMethod(stats.GetType());
                if (_getStatMethod != null)
                    return _getStatMethod.Invoke(stats, new object[] { statType }) as Stat;
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"CharacterStatAccessor@GetStat reflection failed for {statType}: {ex.Message}");
            }

            // Fallback: try any public method with same signature (future-proof).
            try
            {
                MethodInfo m = stats.GetType().GetMethod("GetStat", BindingFlags.Public | BindingFlags.Instance, null, new[] { typeof(CharacterStats.StatType) }, null);
                if (m != null)
                    return m.Invoke(stats, new object[] { statType }) as Stat;
            }
            catch { }

            return null;
        }

        private static void EnsureGetStatMethod(Type statsType)
        {
            if (_getStatSearched)
                return;
            lock (LockObj)
            {
                if (_getStatSearched)
                    return;
                _getStatMethod = FindGetStatMethod(statsType);
                _getStatSearched = true;
            }
        }

        private static MethodInfo FindGetStatMethod(Type statsType)
        {
            Type t = statsType;
            while (t != null)
            {
                MethodInfo[] methods = t.GetMethods(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];
                    if (!string.Equals(m.Name, "GetStat", StringComparison.Ordinal))
                        continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 1 && ps[0].ParameterType == typeof(CharacterStats.StatType) && typeof(Stat).IsAssignableFrom(m.ReturnType))
                        return m;
                }
                t = t.BaseType;
            }
            return null;
        }

        public static void UpsertRawStack(CharacterStats stats, CharacterStats.StatType statType, string source, float value)
        {
            Stat stat = GetStat(stats, statType);
            if (stat == null)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"CharacterStatAccessor: stat not found {statType}");
                return;
            }
            StatStackService.UpsertRawStack(stat, source, value);
        }

        public static void UpsertMultiplierStack(CharacterStats stats, CharacterStats.StatType statType, string source, float value)
        {
            Stat stat = GetStat(stats, statType);
            if (stat == null)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"CharacterStatAccessor: stat not found {statType}");
                return;
            }
            StatStackService.UpsertMultiplierStack(stat, source, value);
        }

        public static void ApplyDamageBonus(CharacterStats stats, DamageType.Types element, string source, float value)
        {
            Stat stat = GetDamageStat(stats, element);
            if (stat != null)
            {
                StatStackService.UpsertRawStack(stat, source, value);
                return;
            }
            // Fallback by stat enum.
            CharacterStats.StatType? st = GetDamageStatType(element);
            if (st.HasValue) UpsertRawStack(stats, st.Value, source, value);
        }

        public static void ApplyProtectionBonus(CharacterStats stats, DamageType.Types element, string source, float value)
        {
            Stat stat = GetProtectionStat(stats, element);
            if (stat != null)
            {
                StatStackService.UpsertRawStack(stat, source, value);
                return;
            }
            CharacterStats.StatType? st = GetProtectionStatType(element);
            if (st.HasValue) UpsertRawStack(stats, st.Value, source, value);
        }

        public static void ApplyResistanceBonus(CharacterStats stats, DamageType.Types element, string source, float value)
        {
            Stat stat = GetResistanceStat(stats, element);
            if (stat != null)
            {
                StatStackService.UpsertRawStack(stat, source, value);
                return;
            }
            CharacterStats.StatType? st = GetResistanceStatType(element);
            if (st.HasValue) UpsertRawStack(stats, st.Value, source, value);
        }

        public static Stat GetDamageStat(CharacterStats stats, DamageType.Types element)
        {
            return GetIndexedStat(stats, "m_damageTypesModifier", element);
        }

        public static Stat GetProtectionStat(CharacterStats stats, DamageType.Types element)
        {
            return GetIndexedStat(stats, "m_damageProtection", element);
        }

        public static Stat GetResistanceStat(CharacterStats stats, DamageType.Types element)
        {
            return GetIndexedStat(stats, "m_damageResistance", element);
        }

        private static Stat GetIndexedStat(CharacterStats stats, string fieldName, DamageType.Types element)
        {
            if (stats == null)
                return null;
            try
            {
                FieldInfo f = typeof(CharacterStats).GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f == null)
                    return null;
                object value = f.GetValue(stats);
                if (value is Stat[] arr)
                {
                    int idx = (int)element;
                    if (idx >= 0 && idx < arr.Length)
                        return arr[idx];
                }
                if (value is IList<Stat> list)
                {
                    int idx = (int)element;
                    if (idx >= 0 && idx < list.Count)
                        return list[idx];
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogDebug($"CharacterStatAccessor@GetIndexedStat {fieldName} {element} failed: {ex.Message}");
            }
            return null;
        }

        public static void ApplyMaxHealthMultiplier(CharacterStats stats, Character character, string source, int level, float healthPercentPerLevel)
        {
            if (stats == null)
                return;

            float mult = (healthPercentPerLevel / 100f) * level;
            bool applied = false;
            Stat maxHealthStat = GetStat(stats, CharacterStats.StatType.MaxHealth);
            if (maxHealthStat != null)
            {
                StatStackService.UpsertMultiplierStack(maxHealthStat, source, mult);
                applied = true;
            }

            // Fallback: m_maxHealthStat field directly (OEB touches this field).
            if (!applied)
            {
                Stat direct = GetFieldStat(stats, "m_maxHealthStat");
                if (direct != null)
                {
                    StatStackService.UpsertMultiplierStack(direct, source, mult);
                    applied = true;
                }
            }

            if (!applied)
                return;

            try { stats.RefreshVitalMaxStat(false); } catch { }
            try { stats.UpdateStats(); } catch { }

            try
            {
                float activeMaxHealth = stats.ActiveMaxHealth;
                if (character != null)
                {
                    if (level > 0 && character.Health < activeMaxHealth)
                        character.Stats.SetHealth(activeMaxHealth);
                    else if (level < 0 && character.Health > activeMaxHealth)
                        character.Stats.SetHealth(activeMaxHealth);
                }
            }
            catch { }
        }

        public static Stat GetStatByFieldName(object obj, string fieldName)
        {
            return GetFieldStat(obj, fieldName);
        }

        private static Stat GetFieldStat(object obj, string fieldName)
        {
            if (obj == null) return null;
            try
            {
                FieldInfo f = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                return f?.GetValue(obj) as Stat;
            }
            catch { return null; }
        }

        public static CharacterStats.StatType? GetDamageStatType(DamageType.Types element)
        {
            switch (element)
            {
                case DamageType.Types.Physical: return CharacterStats.StatType.PhysicalDamage;
                case DamageType.Types.Ethereal: return CharacterStats.StatType.EtherealDamage;
                case DamageType.Types.Decay:    return CharacterStats.StatType.DecayDamage;
                case DamageType.Types.Electric: return CharacterStats.StatType.ElectricDamage;
                case DamageType.Types.Frost:    return CharacterStats.StatType.FrostDamage;
                case DamageType.Types.Fire:     return CharacterStats.StatType.FireDamage;
                default: return null;
            }
        }

        public static CharacterStats.StatType? GetProtectionStatType(DamageType.Types element)
        {
            switch (element)
            {
                case DamageType.Types.Physical: return CharacterStats.StatType.PhysicalProtection;
                case DamageType.Types.Ethereal: return CharacterStats.StatType.EtherealProtection;
                case DamageType.Types.Decay:    return CharacterStats.StatType.DecayProtection;
                case DamageType.Types.Electric: return CharacterStats.StatType.ElectricProtection;
                case DamageType.Types.Frost:    return CharacterStats.StatType.FrostProtection;
                case DamageType.Types.Fire:     return CharacterStats.StatType.FireProtection;
                default: return null;
            }
        }

        public static CharacterStats.StatType? GetResistanceStatType(DamageType.Types element)
        {
            switch (element)
            {
                case DamageType.Types.Physical: return CharacterStats.StatType.PhysicalResistance;
                case DamageType.Types.Ethereal: return CharacterStats.StatType.EtherealResistance;
                case DamageType.Types.Decay:    return CharacterStats.StatType.DecayResistance;
                case DamageType.Types.Electric: return CharacterStats.StatType.ElectricResistance;
                case DamageType.Types.Frost:    return CharacterStats.StatType.FrostResistance;
                case DamageType.Types.Fire:     return CharacterStats.StatType.FireResistance;
                default: return null;
            }
        }

        public static float GetStatBaseValue(Stat stat)
        {
            if (stat == null) return 0f;
            try
            {
                FieldInfo f = typeof(Stat).GetField("BaseValue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null && f.FieldType == typeof(float)) return (float)f.GetValue(stat);
            }
            catch { }
            return 0f;
        }

        public static void SetStatBaseValue(Stat stat, float value)
        {
            if (stat == null) return;
            try
            {
                FieldInfo f = typeof(Stat).GetField("BaseValue", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (f != null && f.FieldType == typeof(float))
                {
                    f.SetValue(stat, value);
                    stat.Update();
                }
            }
            catch { }
        }
    }
}
