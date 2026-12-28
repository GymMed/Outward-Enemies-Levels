using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using SideLoader;
using OutwardEnemiesLevels.BepInEx.Configs;
using OutwardEnemiesLevels.Events;
using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Services;
using OutwardEnemiesLevels.Utility.Extensions;
using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace OutwardEnemiesLevels
{
    [BepInPlugin(GUID, NAME, VERSION)]
    [BepInDependency(SideLoader.SL.GUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(OutwardModsCommunicator.OMC.GUID, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("gymmed.loot_manager", BepInDependency.DependencyFlags.SoftDependency)]
    public class OutwardEnemiesLevelsPlugin : BaseUnityPlugin
    {
        public const string GUID = "gymmed.outward_enemies_levels";
        public const string NAME = "Outward Enemies Levels";
        public const string VERSION = "0.0.1";

        public static string prefix = "[Enemies-Levels]";
        public const string EVENTS_LISTENER_GUID = GUID + "_*";

        internal static ManualLogSource Log;
        public static OutwardEnemiesLevelsPlugin Instance;

        internal void Awake()
        {
            Instance = this;
            Log = this.Logger;
            LogMessage($"Hello world from {NAME} {VERSION}!");

            EnemyLevelConfigBootstrap.Init(this);
            HookConfigLiveUpdates();

            // Optional: OMC config override xml next to DLL.
            try
            {
                OutwardModsCommunicator.OMC.xmlFilePath = Path.Combine(GetProjectLocation(), "MyModsOverrides.xml");
            }
            catch (Exception ex)
            {
                LogMessage($"OMC xmlFilePath setup skipped: {ex.Message}");
            }

            new Harmony(GUID).PatchAll();

            EventBusRegister.RegisterEvents();
            EventBusSubscriber.AddSubscribers();

            SL.OnSceneLoaded += OnSceneLoaded;
        }

        private void OnSceneLoaded()
        {
            try
            {
                string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                LogMessage($"Scene loaded: {scene}. Loading scene enemy levels and scanning.");
                SceneLevelPersistenceService.LoadForCurrentCharacterSceneIfNeeded();
                StartCoroutine(SceneLoadApplyRoutine());
            }
            catch (Exception ex)
            {
                LogMessage($"OnSceneLoaded error: {ex.Message}");
            }
        }

        private IEnumerator SceneLoadApplyRoutine()
        {
            // Wait for local character to be available so scene-save UID is known.
            for (int i = 0; i < 20; i++)
            {
                if (SceneLevelPersistenceService.TryGetLocalCharacterUID(out _))
                    break;
                yield return new WaitForSeconds(0.25f);
            }

            SceneLevelPersistenceService.LoadForCurrentCharacterSceneIfNeeded();
            try { Services.LootIntegration.EnemyLootIntegrationService.SyncCurrentSceneRulesFromSave(); }
            catch (Exception ex) { LogDebug($"SceneLoadApplyRoutine loot sync error: {ex.Message}"); }

            yield return EnemyLevelService.ScanSceneRoutine(12);
            yield return new WaitForSeconds(2f);
            // Rescan for late-spawned enemies.
            yield return EnemyLevelService.ScanSceneRoutine(12);

            // Final safety-net sync (rules for saved entries / upserts from applied enemies).
            try { Services.LootIntegration.EnemyLootIntegrationService.SyncCurrentSceneRulesFromSave(); }
            catch (Exception ex) { LogDebug($"SceneLoadApplyRoutine final loot sync error: {ex.Message}"); }
        }


        public void QueueSceneRefreshApply(string reason)
        {
            StartCoroutine(CoSceneRefreshApply(reason));
        }

        private IEnumerator CoSceneRefreshApply(string reason)
        {
            yield return null;
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            SceneLevelPersistenceService.LoadForCharacterScene(SceneLevelPersistenceService.TryGetLocalCharacterUID(out string uid) ? uid : null, scene);
            LogMessage($"Scene refresh apply ({reason}) scene='{scene}'.");
            yield return EnemyLevelService.ScanSceneRoutine(12);
        }

        internal void Update()
        {
            HandleConfigApplyHotkey();
            HandleResetHotkey();
            HandleDiagnosticsHotkey();

#if DEBUG
            DebugHotkeys();
#endif
        }

        private void HandleDiagnosticsHotkey()
        {
            // Diagnostics disabled for now (F7 status report). Re-enable when remap/status tuning is needed.
            // try
            // {
            //     if (Input.GetKeyDown(KeyCode.F7))
            //     {
            //         StatusEffectDiagnosticsService.GenerateReport();
            //     }
            // }
            // catch { }
        }

        private void HookConfigLiveUpdates()
        {
            void Hook<T>(global::BepInEx.Configuration.ConfigEntry<T> entry)
            {
                if (entry != null)
                    entry.SettingChanged += (s, e) => RequestConfigReapply();
            }

            Hook(LevelGenerationConfig.MinLevel);
            Hook(LevelGenerationConfig.MaxLevel);
            Hook(LevelGenerationConfig.ShrinkChancePercent);
            Hook(StatScalingConfig.HealthPercentPerLevel);
            Hook(StatScalingConfig.MaxHealthReductionPercent);
            Hook(StatScalingConfig.MinHealthFlat);
            Hook(LevelGenerationConfig.ExcludeSideLoaderCharacters);
            Hook(StatScalingConfig.ImpactResistancePerLevel);
            Hook(StatScalingConfig.MaxStabilityReduction);
            Hook(StatScalingConfig.DamagePerLevel);
            Hook(StatScalingConfig.DamagePerLevelShrink);
            Hook(StatScalingConfig.DamageProtectionPerLevel);
            Hook(StatScalingConfig.DamageResistancePerLevel);
            Hook(StatScalingConfig.MaxDefenseReduction);
            Hook(VisualConfig.ScalePerLevel);
            Hook(VisualConfig.ScaleCharacterController);
            Hook(VisualConfig.EnableTint);
            Hook(VisualConfig.TintIntensityPerLevel);
            Hook(VisualConfig.StarAlignment);
            Hook(VisualConfig.DeepTintScan);
            Hook(StatScalingConfig.OppositeDefensePenaltyRatio);
            Hook(LiveUpdateConfig.AutoApplyConfigChanges);
            Hook(LiveUpdateConfig.ConfigApplyDelaySeconds);
            Hook(StatusEffectConfig.ScaleStatusBuildupByLevel);
            Hook(StatusEffectConfig.StatusBuildupPercentPerLevel);
            Hook(StatusEffectConfig.RemapElementalStatuses);
        }

        private Coroutine _configReapplyCoroutine;
        private Coroutine _activeApplyCoroutine;
        private bool _applyQueued;

        private void RequestConfigReapply()
        {
            if (LiveUpdateConfig.AutoApplyConfigChanges == null || !LiveUpdateConfig.AutoApplyConfigChanges.Value)
                return;

            float delay = LiveUpdateConfig.ConfigApplyDelaySeconds != null
                ? Mathf.Max(0f, LiveUpdateConfig.ConfigApplyDelaySeconds.Value)
                : 0.75f;

            if (_configReapplyCoroutine != null)
                StopCoroutine(_configReapplyCoroutine);
            _configReapplyCoroutine = StartCoroutine(CoDebouncedConfigReapply(delay));
        }

        private IEnumerator CoDebouncedConfigReapply(float delay)
        {
            if (delay > 0f)
                yield return new WaitForSecondsRealtime(delay);
            yield return null; // let config UI settle one frame
            _configReapplyCoroutine = null;
            QueueApplyAllActive("config change");
        }

        private void HandleConfigApplyHotkey()
        {
            try
            {
                if (LiveUpdateConfig.ApplyConfigNowKey != null && LiveUpdateConfig.ApplyConfigNowKey.Value.IsDown())
                {
                    if (_configReapplyCoroutine != null)
                    {
                        StopCoroutine(_configReapplyCoroutine);
                        _configReapplyCoroutine = null;
                    }
                    QueueApplyAllActive("manual hotkey");
                }
            }
            catch { }
        }

        private void HandleResetHotkey()
        {
            try
            {
                if (LiveUpdateConfig.ResetAndRerollNowKey != null && LiveUpdateConfig.ResetAndRerollNowKey.Value.IsDown())
                {
                    QueueResetLevels(reroll: true, applyToActive: true, sceneName: null, callerGuid: GUID, reason: "manual hotkey");
                }
            }
            catch { }
        }

        private void QueueApplyAllActive(string reason)
        {
            if (_activeApplyCoroutine != null)
            {
                _applyQueued = true;
                return;
            }
            _activeApplyCoroutine = StartCoroutine(CoApplyAllActive(reason));
        }

        private IEnumerator CoApplyAllActive(string reason)
        {
            do
            {
                _applyQueued = false;
                int applied = 0;
                yield return EnemyLevelService.ReapplyAllActiveRoutine(count => applied = count);
                LogMessage($"Applied config changes to active leveled enemies ({reason}, updated {applied}).");
                yield return null;
            }
            while (_applyQueued);

            _activeApplyCoroutine = null;
        }

        public void QueueResetLevels(bool reroll, bool applyToActive, string sceneName, string callerGuid, string reason)
        {
            StartCoroutine(CoResetLevels(reroll, applyToActive, sceneName, callerGuid, reason));
        }

        private IEnumerator CoResetLevels(bool reroll, bool applyToActive, string sceneName, string callerGuid, string reason)
        {
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(sceneName) && !string.Equals(sceneName, currentScene, StringComparison.OrdinalIgnoreCase))
            {
                LogMessage($"ResetLevels ignored: scene '{sceneName}' does not match current scene '{currentScene}'.");
                yield break;
            }

            LogMessage($"Resetting enemy levels (reroll={reroll}, applyToActive={applyToActive}, reason={reason}).");
            EnemyLevelService.ResetActiveAndSavedLevels();
            yield return null;

            if (applyToActive)
            {
                if (reroll)
                {
                    yield return EnemyLevelService.ScanSceneRoutine(12);
                    // Safety net: ensure rules for saved scene entries are registered after reroll.
                    try { Services.LootIntegration.EnemyLootIntegrationService.SyncCurrentSceneRulesFromSave(); } catch { }
                }
                else
                {
                    // Leave them un-leveled after reset.
                }
            }

            EventBusPublisher.PublishLevelsReset(callerGuid, currentScene, reason);
        }

        public void QueueSetEnemyLevel(EnemyLevelData data, bool persist, bool applyNow, string sceneName, string callerGuid, string reason)
        {
            StartCoroutine(CoSetEnemyLevel(data, persist, applyNow, sceneName, callerGuid, reason));
        }

        private IEnumerator CoSetEnemyLevel(EnemyLevelData data, bool persist, bool applyNow, string sceneName, string callerGuid, string reason)
        {
            if (data == null || string.IsNullOrEmpty(data.EnemyUid))
                yield break;

            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (!string.IsNullOrEmpty(sceneName) && !string.Equals(sceneName, currentScene, StringComparison.OrdinalIgnoreCase))
            {
                // Store to the target scene save file (per-scene persistence like Berg.xml).
                if (persist)
                    SceneLevelPersistenceService.SetAndSaveForScene(data, sceneName);
                LogMessage($"SetEnemyLevel stored for uid={data.EnemyUid} in scene '{sceneName}' (current '{currentScene}').");
                yield break;
            }

            if (persist)
                SceneLevelPersistenceService.SetAndSave(data);

            if (applyNow)
            {
                Character target = EnemyLevelService.FindActiveCharacterByUid(data.EnemyUid);
                if (target != null)
                {
                    EnemyLevelService.ApplyDataToCharacter(target, data, force: true);
                    LogMessage($"SetEnemyLevel applied uid={data.EnemyUid} level={data.Level} element={(DamageType.Types)data.ElementType} scene={currentScene} reason={reason}.");
                }
                else
                {
                    LogMessage($"SetEnemyLevel saved uid={data.EnemyUid} level={data.Level} but no active character found in scene '{currentScene}'. It will apply on next scan/load.");
                }
            }

            EventBusPublisher.PublishLevelApplied(callerGuid, data, currentScene, reason);
            yield return null;
        }

#if DEBUG
        private void DebugHotkeys()
        {
            // F8: force rescan
            if (Input.GetKeyDown(KeyCode.F8))
            {
                LogMessage("DEBUG F8: rescanning scene.");
                StartCoroutine(EnemyLevelService.ScanSceneRoutine(12));
            }

            // F9: apply a random test level to nearest non-player AI for quick visual check.
            if (Input.GetKeyDown(KeyCode.F9))
            {
                LogMessage("DEBUG F9: applying test level to nearest enemy.");
                DebugApplyToNearestEnemy();
            }

            // F7: dump status-effect diagnostics (element/polarity/alternatives) for mapping.
            if (Input.GetKeyDown(KeyCode.F7))
            {
                LogMessage("DEBUG F7: generating status effect diagnostics report.");
                StatusEffectDiagnosticsService.GenerateReport();
            }
        }

        private void DebugApplyToNearestEnemy()
        {
            try
            {
                Character local = CharacterManager.Instance?.GetFirstLocalCharacter();
                Character[] chars = UnityEngine.Object.FindObjectsOfType<Character>();
                Character best = null;
                float bestDist = float.MaxValue;
                for (int i = 0; i < chars.Length; i++)
                {
                    Character c = chars[i];
                    if (c == null || !EnemyLevelService.IsEligibleEnemy(c))
                        continue;
                    float d = local != null ? Vector3.Distance(local.transform.position, c.transform.position) : 0f;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = c;
                    }
                }

                if (best == null)
                {
                    LogMessage("DEBUG F9: no eligible enemy found.");
                    return;
                }

                var marker = best.GetComponent<EnemyLevelMarker>();
                if (marker == null) marker = best.gameObject.AddComponent<EnemyLevelMarker>();

                int level = marker.Data != null && marker.Data.Level != 0 ? marker.Data.Level : 2;
                EnemyLevelData data = new EnemyLevelData
                {
                    EnemyUid = EnemyLevelService.GetCharacterUid(best),
                    Level = level,
                    ElementType = (int)DamageType.Types.Fire
                };
                marker.Data = data;
                marker.Applied = false;
                EnemyLevelService.ApplyDataToCharacter(best, data, true);
            }
            catch (Exception ex)
            {
                LogMessage($"DebugApplyToNearestEnemy error: {ex.Message}");
            }
        }
#endif

        public static void LogDebug(string message)
        {
#if DEBUG
            try
            {
                if (DiagnosticsConfig.VerboseLogging != null && DiagnosticsConfig.VerboseLogging.Value)
                    LogMessageInternal(message);
            }
            catch { }
#endif
        }

        public static void LogMessage(string message)
        {
#if DEBUG
            LogMessageInternal(message);
#endif
        }

        private static void LogMessageInternal(string message)
        {
            if (Log != null)
                Log.LogMessage($"{prefix} {message}");
            else
                Debug.Log($"{prefix} {message}");
        }

        public static string GetProjectLocation()
        {
            return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        }
    }
}
