using System;

namespace OutwardEnemiesLevels.Services
{
    public sealed class StatusEffectProfile
    {
        public string Identifier;
        public DamageType.Types Element = DamageType.Types.Count;
        public bool IsMalus = true;
        public StatusEffectCategory Category = StatusEffectCategory.Unknown;
    }
}
