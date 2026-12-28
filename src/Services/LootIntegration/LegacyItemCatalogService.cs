using System;
using System.Collections.Generic;

namespace OutwardEnemiesLevels.Services.LootIntegration
{
    /// <summary>
    /// Lazy RAM lookup for legacy item IDs/mappings.
    /// A legacy item is an item whose ID is referenced by another prefab's LegacyItemID.
    /// </summary>
    public static class LegacyItemCatalogService
    {
        private static readonly object Sync = new object();
        private static bool _built;
        private static readonly HashSet<int> LegacyItemIds = new HashSet<int>();
        private static readonly Dictionary<int, int> NewToLegacy = new Dictionary<int, int>();
        private static readonly Dictionary<int, int> LegacyToNew = new Dictionary<int, int>();
        private static readonly List<int> LegacyItemIdList = new List<int>();

        public static void EnsureBuilt()
        {
            if (_built) return;
            lock (Sync)
            {
                if (_built) return;
                try
                {
                    Dictionary<string, Item> prefabs = ResourcesPrefabManager.ITEM_PREFABS;
                    if (prefabs != null)
                    {
                        foreach (var pair in prefabs)
                        {
                            Item prefab = pair.Value;
                            if (prefab == null) continue;
                            int legacyId = 0;
                            try { legacyId = prefab.LegacyItemID; } catch { legacyId = 0; }
                            if (legacyId <= 0) continue;

                            if (LegacyItemIds.Add(legacyId))
                                LegacyItemIdList.Add(legacyId);

                            int newId = prefab.ItemID;
                            if (newId > 0)
                            {
                                NewToLegacy[newId] = legacyId;
                                LegacyToNew[legacyId] = newId;
                            }
                        }
                    }
                    OutwardEnemiesLevelsPlugin.LogDebug($"LegacyItemCatalogService: built legacy catalog count={LegacyItemIds.Count}");
                }
                catch (Exception ex)
                {
                    OutwardEnemiesLevelsPlugin.LogDebug($"LegacyItemCatalogService build error: {ex.Message}");
                }
                _built = true;
            }
        }

        public static bool IsLegacyItem(int itemId)
        {
            if (itemId <= 0) return false;
            EnsureBuilt();
            return LegacyItemIds.Contains(itemId);
        }

        public static bool TryGetLegacyForNewItem(int newItemId, out int legacyItemId)
        {
            legacyItemId = 0;
            if (newItemId <= 0) return false;
            EnsureBuilt();
            return NewToLegacy.TryGetValue(newItemId, out legacyItemId) && legacyItemId > 0;
        }

        public static List<int> GetLegacyCandidates(int maxSilverSellValue)
        {
            EnsureBuilt();
            var result = new List<int>(LegacyItemIdList.Count);
            for (int i = 0; i < LegacyItemIdList.Count; i++)
            {
                int id = LegacyItemIdList[i];
                if (id <= 0) continue;
                if (maxSilverSellValue > 0)
                {
                    int sellSilver = GetSellSilverValue(id);
                    if (sellSilver >= maxSilverSellValue) continue;
                }
                result.Add(id);
            }
            return result;
        }

        public static int GetSellSilverValue(int itemId)
        {
            try
            {
                EnsureBuilt();
                // Prefer getting from prefab manager
                Item prefab = null;
                try { prefab = ResourcesPrefabManager.Instance != null ? ResourcesPrefabManager.Instance.GetItemPrefab(itemId) : null; } catch { }
                if (prefab == null)
                {
                    // fallback: search loaded prefabs by ItemID
                    try
                    {
                        Dictionary<string, Item> prefabs = ResourcesPrefabManager.ITEM_PREFABS;
                        if (prefabs != null)
                        {
                            foreach (var kv in prefabs)
                            {
                                Item it = kv.Value;
                                if (it != null && it.ItemID == itemId) { prefab = it; break; }
                            }
                        }
                    }
                    catch { }
                }
                if (prefab == null) return int.MaxValue;
                // In Outward, Value is the base value (silver). RawCurrentValue can vary; use Value for stable filter.
                try { return prefab.Value; } catch { }
                try { return (int)prefab.RawCurrentValue; } catch { }
            }
            catch { }
            return int.MaxValue;
        }
    }
}
