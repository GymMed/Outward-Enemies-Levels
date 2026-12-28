using System.Collections.Generic;

namespace OutwardEnemiesLevels.Services.LootIntegration
{
    public static class EnemyStatusRemapProfileService
    {
        public static EnemyStatusRemapProfile Evaluate(Character character, DamageType.Types targetElement)
        {
            var result = new EnemyStatusRemapProfile();
            if (character == null)
                return result;
            if (!Services.ColorTintService.IsEligibleElement(targetElement))
                return result;
            if (BepInEx.Configs.StatusEffectConfig.RemapElementalStatuses == null || !BepInEx.Configs.StatusEffectConfig.RemapElementalStatuses.Value)
                return result;

            try
            {
                List<AddStatusEffectBuildUp> buildUps = EnemyComponentScanService.GetComponents<AddStatusEffectBuildUp>(character);
                for (int i = 0; i < buildUps.Count; i++)
                {
                    var b = buildUps[i];
                    if (b == null || b.Status == null) continue;
                    if (IsSwitchableStatus(b.Status, targetElement)) result.SwitchableStatusCount++;
                }

                List<AddStatusEffect> direct = EnemyComponentScanService.GetComponents<AddStatusEffect>(character);
                for (int i = 0; i < direct.Count; i++)
                {
                    var d = direct[i];
                    if (d == null || d.Status == null) continue;
                    if (IsSwitchableStatus(d.Status, targetElement)) result.SwitchableStatusCount++;
                }
            }
            catch { }

            result.CanSwitchDoTHexDebuff = result.SwitchableStatusCount > 0;
            return result;
        }

        private static bool IsSwitchableStatus(StatusEffect status, DamageType.Types targetElement)
        {
            string id = StatusEffectCatalogService.GetIdentifier(status);
            string name = StatusEffectCatalogService.GetDisplayName(status);
            StatusEffectProfile profile = StatusEffectRemapPolicy.Classify(id, name);
            if (profile == null) return false;
            if (profile.Category != StatusEffectCategory.DoT
                && profile.Category != StatusEffectCategory.Hex
                && profile.Category != StatusEffectCategory.Debuff)
                return false;

            string[] candidates;
            StatusEffectCategory cat;
            if (StatusEffectRemapPolicy.TryResolveCandidates(id, targetElement, out candidates, out cat))
            {
                if (candidates != null && candidates.Length > 0)
                    return true;
            }
            // Name fallback
            if (!string.IsNullOrEmpty(name) && StatusEffectRemapPolicy.TryResolveCandidates(name, targetElement, out candidates, out cat))
            {
                if (candidates != null && candidates.Length > 0)
                    return true;
            }
            return false;
        }
    }
}
