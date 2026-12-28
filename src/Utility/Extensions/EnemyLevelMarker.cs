using System.Collections;
using System.Collections.Generic;
using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Services;
using UnityEngine;

namespace OutwardEnemiesLevels.Utility.Extensions
{
    public class EnemyLevelMarker : MonoBehaviour
    {
        public EnemyLevelData Data;
        public bool Applied;
        public bool HasOriginalScale;
        public Vector3 OriginalLocalScale;
        public float AppliedScaleMultiplier = 1f;

        public bool HasOriginalController;
        public float OriginalControllerHeight;
        public float OriginalControllerRadius;
        public Vector3 OriginalControllerCenter;
        public float OriginalControllerStepOffset;

        public bool TintSnapshotTaken;
        public readonly Dictionary<int, Color> OriginalRendererColors = new Dictionary<int, Color>();
        public readonly Dictionary<int, Dictionary<string, Color>> OriginalMaterialColors = new Dictionary<int, Dictionary<string, Color>>();
        public readonly Dictionary<int, ParticleSystem.MinMaxGradient> OriginalParticleStartColors = new Dictionary<int, ParticleSystem.MinMaxGradient>();

        // Performance / idempotency state
        public string AppliedStatsSignature;
        public string AppliedTintSignature;
        public int AppliedFxRootId;
        public float LastApplyTime;

        // Status effect instance snapshots (instanceID -> snapshot)
        public readonly Dictionary<int, OutwardEnemiesLevels.Services.StatusEffectSnapshot> StatusEffectSnapshots = new Dictionary<int, OutwardEnemiesLevels.Services.StatusEffectSnapshot>();

        // Weapon/skill damage snapshots (damage list identity -> original values)
        public readonly Dictionary<int, DamageListRestoreRecord> OriginalDamageLists = new Dictionary<int, DamageListRestoreRecord>();

        // PunctualDamage component snapshots (component instanceID -> original arrays)
        public readonly Dictionary<int, PunctualDamageSnapshot> OriginalPunctualDamages = new Dictionary<int, PunctualDamageSnapshot>();

        // Original stat baselines (idempotent stat application)
        public bool StatBaselinesCaptured;
        public float OriginalMaxHealthBase;
        public float OriginalImpactResistanceBase;
        public readonly Dictionary<int, float> OriginalDamageBase = new Dictionary<int, float>();
        public readonly Dictionary<int, float> OriginalProtectionBase = new Dictionary<int, float>();
        public readonly Dictionary<int, float> OriginalResistanceBase = new Dictionary<int, float>();

        private Coroutine _refreshRoutine;

        private void OnEnable()
        {
            if (!Applied || Data == null || Data.Level == 0)
                return;

            // Reapply visuals when an inactive/far enemy becomes active (skills/FX may initialize on enable).
            EnemyLevelService.RefreshAppliedVisuals(this);

            if (_refreshRoutine != null)
            {
                try { StopCoroutine(_refreshRoutine); } catch { }
                _refreshRoutine = null;
            }

            if (isActiveAndEnabled)
                _refreshRoutine = StartCoroutine(CoDelayedVisualRefresh());
        }

        private IEnumerator CoDelayedVisualRefresh()
        {
            yield return null;
            yield return new WaitForSeconds(0.25f);
            _refreshRoutine = null;
            EnemyLevelService.RefreshAppliedVisuals(this);
        }
    }
}
