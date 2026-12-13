namespace OutwardEnemiesLevels.Services
{
    public static class DamageTypeOppositionService
    {
        public static bool TryGetOpposite(DamageType.Types type, out DamageType.Types opposite)
        {
            switch (type)
            {
                case DamageType.Types.Physical:
                    opposite = DamageType.Types.Ethereal;
                    return true;
                case DamageType.Types.Ethereal:
                    opposite = DamageType.Types.Physical;
                    return true;
                case DamageType.Types.Fire:
                    opposite = DamageType.Types.Frost;
                    return true;
                case DamageType.Types.Frost:
                    opposite = DamageType.Types.Fire;
                    return true;
                case DamageType.Types.Electric:
                    opposite = DamageType.Types.Decay;
                    return true;
                case DamageType.Types.Decay:
                    opposite = DamageType.Types.Electric;
                    return true;
                default:
                    opposite = type;
                    return false;
            }
        }
    }
}
