using NUnit.Framework;
using OutwardEnemiesLevels.Services;

namespace OutwardEnemiesLevels.Tests
{
    public class StatusEffectRemapPolicyTests
    {
        [Test]
        public void Burning_DoesNotRemapToPain_WhenTargetPhysical()
        {
            // Burning is DoT (fire). Physical DoT is Bleeding.
            bool ok = StatusEffectRemapPolicy.TryResolve("Burning", DamageType.Types.Physical, out string target, out var category);
            Assert.AreEqual(StatusEffectCategory.DoT, category);
            Assert.IsTrue(ok);
            Assert.AreEqual("Bleeding", target);
        }

        [Test]
        public void Poisoned_MapsToBurning_ForFire()
        {
            bool ok = StatusEffectRemapPolicy.TryResolve("Poisoned", DamageType.Types.Fire, out string target, out var category);
            Assert.AreEqual(StatusEffectCategory.DoT, category);
            Assert.IsTrue(ok);
            Assert.AreEqual("Burning", target);
        }

        [Test]
        public void Pain_Hex_StaysHex_WhenRemappedToFrost()
        {
            // Pain is a physical hex (wiki). Remap to Frost should stay Hex => Chill.
            bool ok = StatusEffectRemapPolicy.TryResolve("Pain", DamageType.Types.Frost, out string target, out var category);
            Assert.AreEqual(StatusEffectCategory.Hex, category);
            Assert.IsTrue(ok);
            Assert.AreEqual("Chill", target);
        }

        [Test]
        public void Chill_Hex_FireLevel_MapsToScorched_NotBurn()
        {
            // User-confirmed: Scorched hex IdentifierName is "Burn" (name "Scorched"). Burning is the DoT.
            bool ok = StatusEffectRemapPolicy.TryResolve("Chill", DamageType.Types.Fire, out string target, out var category);
            Assert.AreEqual(StatusEffectCategory.Hex, category);
            Assert.IsTrue(ok);
            Assert.AreEqual("Burn", target); // real prefab identifier
        }

        [Test]
        public void Chill_Hex_FrostLevel_StaysChill_NoRemap()
        {
            // Reported bug: Chill + frost level should stay Chill (same element).
            bool ok = StatusEffectRemapPolicy.TryResolve("Chill", DamageType.Types.Frost, out string target, out var category);
            Assert.IsFalse(ok);
            Assert.IsNull(target);
        }

        [Test]
        public void Chill_Hex_PhysicalLevel_MapsToPain()
        {
            // Reported bug: Physical level should flip Chill hex to Pain.
            bool ok = StatusEffectRemapPolicy.TryResolve("Chill", DamageType.Types.Physical, out string target, out var category);
            Assert.AreEqual(StatusEffectCategory.Hex, category);
            Assert.IsTrue(ok);
            Assert.AreEqual("Pain", target);
        }

        [Test]
        public void Chill_Hex_ElectricLevel_MapsToDoomed()
        {
            bool ok = StatusEffectRemapPolicy.TryResolve("Chill", DamageType.Types.Electric, out string target, out var category);
            Assert.AreEqual(StatusEffectCategory.Hex, category);
            Assert.IsTrue(ok);
            Assert.AreEqual("Doomed", target);
        }

        [Test]
        public void Curse_Hex_ElectricLevel_MapsToDoomed()
        {
            // Curse is Decay hex (wiki). Electric hex is Doomed.
            bool ok = StatusEffectRemapPolicy.TryResolve("Curse", DamageType.Types.Electric, out string target, out var category);
            Assert.AreEqual(StatusEffectCategory.Hex, category);
            Assert.IsTrue(ok);
            Assert.AreEqual("Doomed", target);
        }

        [Test]
        public void DoT_Mapping_MatchesUserTable()
        {
            Assert.IsTrue(StatusEffectRemapPolicy.TryResolve("Burning", DamageType.Types.Ethereal, out var t1, out _));
            Assert.AreEqual("Plague", t1);
            Assert.IsTrue(StatusEffectRemapPolicy.TryResolve("Burning", DamageType.Types.Physical, out var t2, out _));
            Assert.AreEqual("Bleeding", t2);
            Assert.IsTrue(StatusEffectRemapPolicy.TryResolve("Bleeding", DamageType.Types.Fire, out var t3, out _));
            Assert.AreEqual("Burning", t3);
            Assert.IsTrue(StatusEffectRemapPolicy.TryResolve("Bleeding", DamageType.Types.Frost, out var t4, out _));
            Assert.AreEqual("Blaze", t4);
            Assert.IsTrue(StatusEffectRemapPolicy.TryResolve("Bleeding", DamageType.Types.Electric, out var t5, out _));
            Assert.AreEqual("HolyBlaze", t5);
            Assert.IsTrue(StatusEffectRemapPolicy.TryResolve("Bleeding", DamageType.Types.Decay, out var t6, out _));
            Assert.AreEqual("Poisoned", t6);
        }

        [Test]
        public void Boon_MapsWithinBoons()
        {
            bool ok = StatusEffectRemapPolicy.TryResolve("Bless", DamageType.Types.Ethereal, out string target, out var category);
            Assert.AreEqual(StatusEffectCategory.Boon, category);
            Assert.IsTrue(ok);
            Assert.AreEqual("Mist", target);
        }

        [Test]
        public void SameElement_ReturnsFalse()
        {
            bool ok = StatusEffectRemapPolicy.TryResolve("Burning", DamageType.Types.Fire, out _, out _);
            Assert.IsFalse(ok);
        }

        [Test]
        public void Burn_Identifier_IsScorchedHex_NotDoT()
        {
            // User-confirmed: Burn = Scorched (hex), Burning = DoT.
            var p = StatusEffectRemapPolicy.Classify("Burn", "Scorched");
            Assert.AreEqual(StatusEffectCategory.Hex, p.Category);
            Assert.AreEqual(DamageType.Types.Fire, p.Element);
        }

        [Test]
        public void Burning_Identifier_IsDoT()
        {
            var p = StatusEffectRemapPolicy.Classify("Burning", "Burning");
            Assert.AreEqual(StatusEffectCategory.DoT, p.Category);
            Assert.AreEqual(DamageType.Types.Fire, p.Element);
        }

        [Test]
        public void Burn_ScorchedHex_RemapsToOtherHexElements()
        {
            bool ok = StatusEffectRemapPolicy.TryResolve("Burn", DamageType.Types.Frost, out string target, out var category);
            Assert.AreEqual(StatusEffectCategory.Hex, category);
            Assert.IsTrue(ok);
            Assert.AreEqual("Chill", target);

            ok = StatusEffectRemapPolicy.TryResolve("Burn", DamageType.Types.Decay, out target, out category);
            Assert.AreEqual(StatusEffectCategory.Hex, category);
            Assert.IsTrue(ok);
            Assert.AreEqual("Curse", target);
        }

        [Test]
        public void FireHex_TargetCandidates_IncludeBurnIdentifier()
        {
            bool ok = StatusEffectRemapPolicy.TryResolveCandidates("Chill", DamageType.Types.Fire, out string[] candidates, out var category);
            Assert.IsTrue(ok);
            Assert.AreEqual(StatusEffectCategory.Hex, category);
            Assert.IsNotNull(candidates);
            Assert.AreEqual("Burn", candidates[0]); // real prefab identifier first
        }

        [Test]
        public void DoTComboPlan_FrostAndElectric_UseBurningRequired_AndSeparateMultipliers()
        {
            // 0.5 = half buildup per hit (2x slower). Both required (Burning) and main (Blaze/HolyBlaze) are slower.
            var frost = StatusEffectRemapPolicy.GetDoTComboPlan(StatusEffectCategory.DoT, DamageType.Types.Frost);
            Assert.IsTrue(frost.Apply);
            Assert.AreEqual("Blaze", frost.MainStatusId);
            Assert.AreEqual("Burning", frost.RequiredStatusId);
            Assert.AreEqual(0.5f, frost.RequiredBuildupMultiplier);
            Assert.AreEqual(0.5f, frost.MainBuildupMultiplier);

            var elec = StatusEffectRemapPolicy.GetDoTComboPlan(StatusEffectCategory.DoT, DamageType.Types.Electric);
            Assert.IsTrue(elec.Apply);
            Assert.AreEqual("HolyBlaze", elec.MainStatusId);
            Assert.AreEqual("Burning", elec.RequiredStatusId);
            Assert.AreEqual(0.5f, elec.RequiredBuildupMultiplier);
            Assert.AreEqual(0.5f, elec.MainBuildupMultiplier);

            var fire = StatusEffectRemapPolicy.GetDoTComboPlan(StatusEffectCategory.DoT, DamageType.Types.Fire);
            Assert.IsFalse(fire.Apply);
        }

        [Test]
        public void CreateBlazeComboPlan_DefaultsToBurningRequired_WhenPrefabUnavailable()
        {
            var plan = StatusEffectRemapPolicy.CreateBlazeComboPlan("Blaze");
            Assert.IsTrue(plan.Apply);
            Assert.AreEqual("Blaze", plan.MainStatusId);
            Assert.AreEqual("Burning", plan.RequiredStatusId);
            Assert.AreEqual(0.5f, plan.RequiredBuildupMultiplier);
            Assert.AreEqual(0.5f, plan.MainBuildupMultiplier);
        }
    }
}
