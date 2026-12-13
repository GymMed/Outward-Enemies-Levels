using System;

namespace OutwardEnemiesLevels.Services
{
    /// <summary>
    /// Pure remap policy: tries to remap any classified status to the target element.
    /// Prefers same-category mapping; falls back to same-polarity elemental mapping.
    /// If no mapping/prefab exists, caller leaves the original status as-is.
    /// </summary>
    public static class StatusEffectRemapPolicy
    {
        public static bool TryResolve(string sourceIdentifier, DamageType.Types targetElement, out string targetIdentifier, out StatusEffectCategory category)
        {
            targetIdentifier = null;
            if (!TryResolveCandidates(sourceIdentifier, targetElement, out string[] candidates, out category))
                return false;

            for (int i = 0; i < candidates.Length; i++)
            {
                string c = candidates[i];
                if (string.IsNullOrEmpty(c)) continue;
                if (string.Equals(c, sourceIdentifier, StringComparison.OrdinalIgnoreCase)) continue;
                targetIdentifier = c;
                return true;
            }
            return false;
        }

        public static StatusEffectComboPlan GetDoTComboPlan(StatusEffectCategory sourceCategory, DamageType.Types targetElement)
        {
            // Explicit rule: Frost/Electric DoT remap uses Blaze/HolyBlaze which require Burning.
            // Source component becomes Burning (required), a companion component becomes Blaze/HolyBlaze (main).
            if (sourceCategory != StatusEffectCategory.DoT)
                return new StatusEffectComboPlan();

            if (targetElement == DamageType.Types.Frost)
                return CreateBlazeComboPlan("Blaze");

            if (targetElement == DamageType.Types.Electric)
                return CreateBlazeComboPlan("HolyBlaze");

            return new StatusEffectComboPlan();
        }

        /// <summary>
        /// Builds a combo plan for a dependent main status (Blaze/HolyBlaze). Uses the game's RequiredStatus
        /// when available; falls back to Burning.
        /// </summary>
        public static StatusEffectComboPlan CreateBlazeComboPlan(string mainStatusId)
        {
            float requiredMult = 0.5f;
            float mainMult = 0.5f;
            try
            {
                var cfgReq = OutwardEnemiesLevels.BepInEx.Configs.StatusEffectConfig.DoTComboRequiredBuildupMultiplier;
                var cfgMain = OutwardEnemiesLevels.BepInEx.Configs.StatusEffectConfig.DoTComboMainBuildupMultiplier;
                if (cfgReq != null) requiredMult = cfgReq.Value;
                if (cfgMain != null) mainMult = cfgMain.Value;
            }
            catch { }

            if (requiredMult < 0.05f) requiredMult = 0.05f;
            if (requiredMult > 10f) requiredMult = 10f;
            if (mainMult < 0.05f) mainMult = 0.05f;
            if (mainMult > 10f) mainMult = 10f;

            string requiredId = "Burning";
            try
            {
                StatusEffect mainPrefab = StatusEffectCatalogService.Resolve(mainStatusId);
                if (mainPrefab != null && mainPrefab.RequiredStatus != null)
                {
                    string id = StatusEffectCatalogService.GetIdentifier(mainPrefab.RequiredStatus);
                    if (!string.IsNullOrEmpty(id))
                        requiredId = id;
                }
            }
            catch { }

            return new StatusEffectComboPlan
            {
                Apply = true,
                MainStatusId = mainStatusId,
                RequiredStatusId = requiredId,
                RequiredBuildupMultiplier = requiredMult,
                MainBuildupMultiplier = mainMult,
            };
        }

        public static StatusEffectProfile ClassifyIdentifier(string identifier)
        {
            return Classify(identifier, null);
        }

        public static StatusEffectProfile Classify(string identifier, string displayName)
        {
            StatusEffectProfile p = new StatusEffectProfile { Identifier = identifier ?? string.Empty, IsMalus = true, Category = StatusEffectCategory.Unknown, Element = DamageType.Types.Count };
            string id = (identifier ?? string.Empty).Trim();
            string name = (displayName ?? string.Empty).Trim();
            string n = id.ToLowerInvariant();
            string dn = name.ToLowerInvariant();
            string combined = (n + " " + dn).Trim();
            if (string.IsNullOrEmpty(n) && string.IsNullOrEmpty(dn))
                return p;

            // Known explicit identities (user-confirmed): Burn = Scorched (hex), Burning = DoT.
            if (IsScorchedHex(n, dn))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Hex, DamageType.Types.Fire, true);
            if (IsBurningDot(n, dn))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.DoT, DamageType.Types.Fire, true);

            // DoTs / elemental ailments
            if (n.Contains("blaze") || dn.Contains("blaze"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.DoT, DamageType.Types.Fire, true);
            if (n.Contains("poison") || n.Contains("blight") || n.Contains("plague") || n.Contains("infection") || n.Contains("food poison")
                || dn.Contains("poison") || dn.Contains("blight") || dn.Contains("plague") || dn.Contains("infection") || dn.Contains("food poison"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.DoT, DamageType.Types.Decay, true);
            if (n.Contains("bleed") || dn.Contains("bleed"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.DoT, DamageType.Types.Physical, true);

            // Hexes (wiki): Doomed=Lightning, Curse=Decay, Haunted=Ethereal, Scorched=Fire
            if (n.Contains("doom") || dn.Contains("doom"))
            {
                // "Doomed" is the Lightning hex per wiki; plain "Doom" exists as Decay in game data.
                if (n.Contains("doomed") || dn.Contains("doomed"))
                    return P(id.Length > 0 ? id : name, StatusEffectCategory.Hex, DamageType.Types.Electric, true);
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Hex, DamageType.Types.Decay, true);
            }
            if (n.Contains("curse") || dn.Contains("curse"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Hex, DamageType.Types.Decay, true);
            if (n.Contains("haunt") || dn.Contains("haunt"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Hex, DamageType.Types.Ethereal, true);

            // Boons
            if (n.Contains("bless") || dn.Contains("bless"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Boon, DamageType.Types.Electric, false);
            if (n.Contains("mist") || dn.Contains("mist"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Boon, DamageType.Types.Ethereal, false);
            if (n.Contains("warm") || dn.Contains("warm"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Boon, DamageType.Types.Fire, false);
            if (n.Contains("cool") || dn.Contains("cool"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Boon, DamageType.Types.Frost, false);
            if (n.Contains("possess") || dn.Contains("possess"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Boon, DamageType.Types.Decay, false);
            if (n.Contains("steady") || n.Contains("steadfast") || dn.Contains("steady") || dn.Contains("steadfast"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Boon, DamageType.Types.Physical, false);
            if (HasAny(combined, "discipline", "rage", "invigor", "impact up"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Boon, InferElement(combined) == DamageType.Types.Count ? DamageType.Types.Physical : InferElement(combined), false);

            // Hexes / negative statuses
            if (n.Contains("chill") || n.Contains("freeze") || n.Contains("frozen") || dn.Contains("chill") || dn.Contains("freeze") || dn.Contains("frozen"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Hex, DamageType.Types.Frost, true);
            if (n.Contains("pain") || dn.Contains("pain"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Hex, DamageType.Types.Physical, true);
            if (n.Contains("confus") || dn.Contains("confus"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Hex, DamageType.Types.Count, true);

            // Debuffs / negative statuses (try to map by element when possible)
            if (n.Contains("slow down") || dn.Contains("slow down"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Debuff, DamageType.Types.Frost, true);
            if (n.Contains("crippl") || n.Contains("hamper") || dn.Contains("crippl") || dn.Contains("hamper"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Debuff, DamageType.Types.Physical, true);
            if (n.Contains("sapped") || n.Contains("shock") || dn.Contains("sapped") || dn.Contains("shock"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Debuff, DamageType.Types.Electric, true);
            if (n.Contains("weak") || n.Contains("vulnerab") || n.Contains("sicken") || n.Contains("doze")
                || dn.Contains("weak") || dn.Contains("vulnerab") || dn.Contains("sicken") || dn.Contains("doze"))
                return P(id.Length > 0 ? id : name, StatusEffectCategory.Debuff, InferElement(combined) == DamageType.Types.Count ? DamageType.Types.Decay : InferElement(combined), true);

            // Fallback by element keywords: classify as negative/positive best-effort (so it can still be mapped).
            DamageType.Types e = InferElement(combined);
            if (e != DamageType.Types.Count)
            {
                bool boon = IsBoonName(combined);
                p.Element = e;
                p.IsMalus = !boon;
                p.Category = boon ? StatusEffectCategory.Boon : StatusEffectCategory.Debuff;
                return p;
            }

            p.IsMalus = !IsBoonName(combined);
            p.Category = p.IsMalus ? StatusEffectCategory.Unknown : StatusEffectCategory.Boon;
            return p;
        }

        private static bool IsScorchedHex(string n, string dn)
        {
            // User-confirmed: Burn = Scorched (Fire hex). Burning is a separate DoT.
            if (n.Contains("scorch") || dn.Contains("scorch")) return true;
            if (n == "burn" && !dn.Contains("burning")) return true;
            if (dn == "burn" && !n.Contains("burning")) return true;
            return false;
        }

        private static bool IsBurningDot(string n, string dn)
        {
            if (n.Contains("burning") || dn.Contains("burning")) return true;
            // "burn" that is not the Scorched-hex identity is treated as DoT.
            if ((n.Contains("burn") || dn.Contains("burn")) && !IsScorchedHex(n, dn)) return true;
            return false;
        }

        private static bool HasAny(string s, params string[] values)
        {
            if (string.IsNullOrEmpty(s) || values == null) return false;
            for (int i = 0; i < values.Length; i++)
                if (!string.IsNullOrEmpty(values[i]) && s.Contains(values[i])) return true;
            return false;
        }

        private static StatusEffectProfile P(string id, StatusEffectCategory cat, DamageType.Types el, bool malus)
        {
            return new StatusEffectProfile { Identifier = id, Category = cat, Element = el, IsMalus = malus };
        }

        public static bool TryResolveCandidates(string sourceIdentifier, DamageType.Types targetElement, out string[] candidates, out StatusEffectCategory category)
        {
            candidates = null;
            category = StatusEffectCategory.Unknown;
            StatusEffectProfile profile = ClassifyIdentifier(sourceIdentifier);
            category = profile.Category;
            if (profile == null || string.IsNullOrEmpty(profile.Identifier))
                return false;
            if (!IsEligibleElement(targetElement))
                return false;
            if (profile.Element == targetElement)
                return false;

            candidates = GetCandidates(profile.Category, profile.IsMalus, targetElement);
            if (candidates == null || candidates.Length == 0)
                return false;
            return true;
        }

        private static string GetMappedId(StatusEffectCategory category, bool isMalus, DamageType.Types targetElement)
        {
            string[] candidates = GetCandidates(category, isMalus, targetElement);
            return candidates != null && candidates.Length > 0 ? candidates[0] : null;
        }

        private static string GetFallbackMappedId(StatusEffectCategory category, bool isMalus, DamageType.Types targetElement)
        {
            return GetMappedId(category, isMalus, targetElement);
        }

        private static string[] GetCandidates(StatusEffectCategory category, bool isMalus, DamageType.Types targetElement)
        {
            if (!isMalus)
                return GetBoonCandidates(targetElement);

            // Strict same-family remap: Hex stays Hex, DoT stays DoT, Debuff stays Debuff.
            // No cross-family fallback unless explicitly added in a family table.
            switch (category)
            {
                case StatusEffectCategory.DoT:
                    return GetDoTCandidates(targetElement);
                case StatusEffectCategory.Hex:
                    return GetHexCandidates(targetElement);
                case StatusEffectCategory.Debuff:
                    return GetDebuffCandidates(targetElement);
                default:
                    return null; // unknown family: leave as-is
            }
        }

        private static string[] GetNegativeCandidates(DamageType.Types element)
        {
            // User-confirmed priorities:
            // - Decay -> Curse first
            // - Electric/Lightning -> Doom(ed) first
            // - Ethereal -> Haunted, Frost -> Chill
            switch (element)
            {
                case DamageType.Types.Decay: return new[] { "Curse", "Doom", "Doomed", "Poisoned", "Sapped" };
                case DamageType.Types.Ethereal: return new[] { "Haunted", "Curse", "Confusion" };
                case DamageType.Types.Frost: return new[] { "Chill", "SlowDown", "Cripple" };
                case DamageType.Types.Fire: return new[] { "Burning", "Scorched" };
                case DamageType.Types.Electric: return new[] { "Doom", "Doomed", "Sapped" };
                case DamageType.Types.Physical: return new[] { "Pain", "Bleeding", "Cripple" };
                default: return null;
            }
        }

        private static string[] GetDoTCandidates(DamageType.Types element)
        {
            // Explicit user mapping (exact prefab IDs from Diagnostics/StatusEffects_Report.txt):
            // Ethereal->Plague, Physical->Bleeding, Fire->Burning, Frost->Blaze, Electric/Lightning->HolyBlaze, Decay->Poisoned
            switch (element)
            {
                case DamageType.Types.Physical: return new[] { "Bleeding", "Bleeding +", "ExtremeBleeding", "Bleed" };
                case DamageType.Types.Fire: return new[] { "Burning" }; // Burn = Scorched (hex), not DoT
                case DamageType.Types.Frost: return new[] { "Blaze" };
                case DamageType.Types.Electric: return new[] { "HolyBlaze" };
                case DamageType.Types.Decay: return new[] { "Poisoned", "Poisoned +", "Plague", "Poison" };
                case DamageType.Types.Ethereal: return new[] { "Plague" };
                default: return null;
            }
        }

        private static string[] GetHexCandidates(DamageType.Types element)
        {
            // Hex stays Hex. Mapping follows wiki effect element (resistance/damage affected).
            switch (element)
            {
                case DamageType.Types.Decay: return new[] { "Curse", "Doom" };
                case DamageType.Types.Ethereal: return new[] { "Haunted" };
                case DamageType.Types.Fire: return new[] { "Burn", "Scorched" }; // Identifier is Burn, display/name is Scorched
                case DamageType.Types.Frost: return new[] { "Chill" };
                case DamageType.Types.Electric: return new[] { "Doomed", "Doom" };
                case DamageType.Types.Physical: return new[] { "Pain" };
                default: return null;
            }
        }

        private static string[] GetDebuffCandidates(DamageType.Types element)
        {
            // Debuff stays Debuff.
            switch (element)
            {
                case DamageType.Types.Frost: return new[] { "SlowDown" };
                case DamageType.Types.Physical: return new[] { "Pain", "Cripple" };
                case DamageType.Types.Ethereal: return new[] { "Confusion" };
                case DamageType.Types.Electric: return new[] { "Sapped" };
                case DamageType.Types.Decay: return new[] { "Sapped" };
                case DamageType.Types.Fire: return new[] { "Sweating" }; // best-effort; resolver leaves as-is if missing
                default: return null;
            }
        }

        private static string[] GetBoonCandidates(DamageType.Types element)
        {
            switch (element)
            {
                case DamageType.Types.Electric: return new[] { "Bless" };
                case DamageType.Types.Ethereal: return new[] { "Mist" };
                case DamageType.Types.Fire: return new[] { "Warm" };
                case DamageType.Types.Frost: return new[] { "Cool" };
                case DamageType.Types.Decay: return new[] { "Possessed" };
                case DamageType.Types.Physical: return new[] { "Steady", "Steadfast" };
                default: return null;
            }
        }

        private static string[] Concat(string[] a, string[] b)
        {
            if (a == null || a.Length == 0) return b;
            if (b == null || b.Length == 0) return a;
            var list = new System.Collections.Generic.List<string>(a.Length + b.Length);
            for (int i = 0; i < a.Length; i++) if (!string.IsNullOrEmpty(a[i]) && !list.Contains(a[i])) list.Add(a[i]);
            for (int i = 0; i < b.Length; i++) if (!string.IsNullOrEmpty(b[i]) && !list.Contains(b[i])) list.Add(b[i]);
            return list.ToArray();
        }

        private static bool IsBoonName(string n)
        {
            return n.Contains("bless") || n.Contains("mist") || n.Contains("cool") || n.Contains("warm") || n.Contains("possess") || n.Contains("steadfast") || n.Contains("rage") || n.Contains("discipline") || n.Contains("invigor");
        }

        private static DamageType.Types InferElement(string hay)
        {
            if (string.IsNullOrEmpty(hay)) return DamageType.Types.Count;
            if (hay.Contains("fire") || hay.Contains("burn") || hay.Contains("blaze")) return DamageType.Types.Fire;
            if (hay.Contains("frost") || hay.Contains("ice") || hay.Contains("chill") || hay.Contains("freeze") || hay.Contains("cold")) return DamageType.Types.Frost;
            if (hay.Contains("electric") || hay.Contains("shock") || hay.Contains("lightning")) return DamageType.Types.Electric;
            if (hay.Contains("decay") || hay.Contains("poison") || hay.Contains("rot") || hay.Contains("blight") || hay.Contains("plague") || hay.Contains("doom")) return DamageType.Types.Decay;
            if (hay.Contains("ethereal") || hay.Contains("mist") || hay.Contains("ghost") || hay.Contains("spirit") || hay.Contains("curse") || hay.Contains("haunt")) return DamageType.Types.Ethereal;
            if (hay.Contains("impact") || hay.Contains("physical") || hay.Contains("bleed") || hay.Contains("pain")) return DamageType.Types.Physical;
            return DamageType.Types.Count;
        }

        private static bool IsEligibleElement(DamageType.Types type)
        {
            // Pure check (no Unity types) so tests can run without UnityEngine.Color static init.
            return type == DamageType.Types.Physical
                || type == DamageType.Types.Ethereal
                || type == DamageType.Types.Decay
                || type == DamageType.Types.Electric
                || type == DamageType.Types.Frost
                || type == DamageType.Types.Fire;
        }
    }
}
