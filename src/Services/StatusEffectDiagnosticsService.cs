using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace OutwardEnemiesLevels.Services
{
    public static class StatusEffectDiagnosticsService
    {
        public static void GenerateReport()
        {
            try
            {
                StatusEffect[] effects = Resources.FindObjectsOfTypeAll<StatusEffect>();
                List<string> ids = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < effects.Length; i++)
                {
                    StatusEffect e = effects[i];
                    if (e == null) continue;
                    string id = e.IdentifierName ?? e.name;
                    if (string.IsNullOrEmpty(id) || !seen.Add(id))
                        continue;
                    ids.Add(id);
                }
                ids.Sort(StringComparer.OrdinalIgnoreCase);

                string root = SceneLevelPersistenceService.GetDiagnosticsRoot();
                Directory.CreateDirectory(root);
                string path = Path.Combine(root, "StatusEffects_Report.txt");

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("# StatusEffect diagnostics (generated)");
                sb.AppendLine("# Identifier | Category | ElementGuess | Polarity | RequiredStatus | Remap(Fire) | Remap(Decay) | Remap(Physical) | Remap(Electric) | Remap(Ethereal) | Remap(Frost)");
                foreach (string id in ids)
                {
                    var p = StatusEffectRemapPolicy.ClassifyIdentifier(id);
                    string required = SafeRequiredStatus(id);
                    sb.AppendLine(string.Join(" | ", new[]
                    {
                        id,
                        p.Category.ToString(),
                        p.Element.ToString(),
                        p.IsMalus ? "Malus" : "Boon",
                        required,
                        SafeRemap(id, DamageType.Types.Fire),
                        SafeRemap(id, DamageType.Types.Decay),
                        SafeRemap(id, DamageType.Types.Physical),
                        SafeRemap(id, DamageType.Types.Electric),
                        SafeRemap(id, DamageType.Types.Ethereal),
                        SafeRemap(id, DamageType.Types.Frost)
                    }));
                }

                File.WriteAllText(path, sb.ToString());
                OutwardEnemiesLevelsPlugin.LogMessage($"StatusEffect diagnostics: {ids.Count} effects written to {path}");
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"StatusEffectDiagnosticsService.GenerateReport error: {ex.Message}");
            }
        }

        private static string SafeRemap(string id, DamageType.Types element)
        {
            return StatusEffectRemapPolicy.TryResolve(id, element, out string target, out _) ? target : "-";
        }

        private static string SafeRequiredStatus(string id)
        {
            try
            {
                StatusEffect prefab = StatusEffectCatalogService.Resolve(id);
                if (prefab == null || prefab.RequiredStatus == null) return "-";
                string req = StatusEffectCatalogService.GetIdentifier(prefab.RequiredStatus);
                return string.IsNullOrEmpty(req) ? prefab.RequiredStatus.name : req;
            }
            catch { return "?"; }
        }
    }
}
