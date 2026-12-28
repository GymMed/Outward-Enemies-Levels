using System.Collections.Generic;

namespace OutwardEnemiesLevels.Services.LootIntegration
{
    /// <summary>
    /// Central item IDs/mappings for enemy-level bonus drops. IDs sourced from OEB enums.
    /// </summary>
    public static class EnemyLootCatalog
    {
        public const int EnchantmentTableItemId = 5000200;
        public const int EnchantmentPillarItemId = 5000203;
        public const int DreamersRootItemId = 4000360;
        public const int TourmalineItemId = 6200170;
        public const int PurifyingQuartzItemId = 6000170;

        // Elemental particles (OEB ElementalParticles)
        public const int ParticleFireItemId = 6000110;
        public const int ParticleIceItemId = 6000120;
        public const int ParticleLightElectricItemId = 6000130;
        public const int ParticleDecayItemId = 6000140;
        public const int ParticleEtherealItemId = 6000150;

        // Incenses (OEB IncensesTypes)
        public const int IncenseMonarch = 6000200;
        public const int IncenseCecropia = 6000270;
        public const int IncenseAdmiral = 6000190;
        public const int IncenseChrysalis = 6000220;
        public const int IncensePaleBeauty = 6000210;
        public const int IncenseApollo = 6000180;
        public const int IncenseComet = 6000260;
        public const int IncenseLuna = 6000230;
        public const int IncenseMorpho = 6000240;
        public const int IncenseSylphina = 6000250;

        public static int GetElementalParticleItemId(DamageType.Types element)
        {
            switch (element)
            {
                case DamageType.Types.Fire: return ParticleFireItemId;
                case DamageType.Types.Frost: return ParticleIceItemId;
                case DamageType.Types.Electric: return ParticleLightElectricItemId; // Electric/Lightning
                case DamageType.Types.Decay: return ParticleDecayItemId;
                case DamageType.Types.Ethereal: return ParticleEtherealItemId;
                default: return 0;
            }
        }

        /// <summary>
        /// Incense type relative to enemy element (configurable by code mapping; 1 roll, 1-2 qty).
        /// </summary>
        public static int GetIncenseItemIdForElement(DamageType.Types element)
        {
            switch (element)
            {
                case DamageType.Types.Fire: return IncenseChrysalis;
                case DamageType.Types.Frost: return IncenseAdmiral;
                case DamageType.Types.Electric: return IncenseApollo;
                case DamageType.Types.Decay: return IncensePaleBeauty;
                case DamageType.Types.Ethereal: return IncenseLuna;
                case DamageType.Types.Physical: return IncenseMonarch;
                default: return IncenseCecropia;
            }
        }

        public static List<int> GetAllIncenseIds()
        {
            return new List<int>
            {
                IncenseMonarch, IncenseCecropia, IncenseAdmiral, IncenseChrysalis, IncensePaleBeauty,
                IncenseApollo, IncenseComet, IncenseLuna, IncenseMorpho, IncenseSylphina
            };
        }
    }
}
