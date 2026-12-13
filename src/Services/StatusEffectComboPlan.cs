using System;

namespace OutwardEnemiesLevels.Services
{
    public sealed class StatusEffectComboPlan
    {
        public bool Apply;
        /// <summary>Dependent status that requires the Required status (e.g. Blaze/HolyBlaze).</summary>
        public string MainStatusId;
        /// <summary>Required prerequisite status (e.g. Burning).</summary>
        public string RequiredStatusId;
        /// <summary>Multiplier applied to original source buildup for the required status (Burning).</summary>
        public float RequiredBuildupMultiplier = 2.0f;
        /// <summary>Multiplier applied to original source buildup for the main/dependent status (Blaze/HolyBlaze).</summary>
        public float MainBuildupMultiplier = 1.0f;
    }
}
