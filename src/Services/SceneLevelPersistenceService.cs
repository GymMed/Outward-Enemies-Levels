using System;
using System.Collections.Generic;
using System.IO;
using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Utility.Serialization;
using UnityEngine.SceneManagement;

namespace OutwardEnemiesLevels.Services
{
    /// <summary>
    /// Per-character, per-scene enemy level storage (similar to OutwardGameSettings EnemySpawns scene files).
    /// Saves to .../BepInEx/config/gymmed.Mods_Communicator/Enemies_Levels/Saves/<CharacterUID>/<SceneName>.xml
    /// </summary>
    public static class SceneLevelPersistenceService
    {
        public const string ModFolderName = "Enemies_Levels";
        public const string DiagnosticsFolderName = "Diagnostics";

        private static readonly Dictionary<string, EnemyLevelData> Cache = new Dictionary<string, EnemyLevelData>(StringComparer.Ordinal);
        private static string _loadedCharacterUid;
        private static string _loadedSceneName;

        public static string GetSavesRoot()
        {
            string omcRoot = Path.Combine(global::BepInEx.Paths.ConfigPath, "gymmed.Mods_Communicator");
            string root = Path.Combine(omcRoot, ModFolderName, "Saves");
            if (!Directory.Exists(root))
                Directory.CreateDirectory(root);
            return root;
        }

        public static string GetDiagnosticsRoot()
        {
            string omcRoot = Path.Combine(global::BepInEx.Paths.ConfigPath, "gymmed.Mods_Communicator");
            string root = Path.Combine(omcRoot, ModFolderName, DiagnosticsFolderName);
            if (!Directory.Exists(root))
                Directory.CreateDirectory(root);
            return root;
        }

        public static bool TryGetLocalCharacterUID(out string characterUid)
        {
            characterUid = CharacterManager.Instance?.GetFirstLocalCharacter()?.UID;
            return !string.IsNullOrEmpty(characterUid);
        }

        public static string GetCurrentSceneName()
        {
            try { return SceneManager.GetActiveScene().name ?? string.Empty; }
            catch { return string.Empty; }
        }

        public static string GetCharacterSaveDir(string characterUid)
        {
            string dir = Path.Combine(GetSavesRoot(), characterUid ?? string.Empty);
            if (!Directory.Exists(dir))
                Directory.CreateDirectory(dir);
            return dir;
        }

        public static string GetCharacterSceneFilePath(string characterUid, string sceneName)
        {
            string safeScene = SanitizeFileName(string.IsNullOrEmpty(sceneName) ? "UnknownScene" : sceneName);
            return Path.Combine(GetCharacterSaveDir(characterUid), safeScene + ".xml");
        }

        public static void LoadForCurrentCharacterSceneIfNeeded()
        {
            if (!TryGetLocalCharacterUID(out string uid))
                return;
            LoadForCharacterScene(uid, GetCurrentSceneName());
        }

        public static void LoadForCharacterScene(string characterUid, string sceneName)
        {
            if (string.IsNullOrEmpty(characterUid))
                return;
            sceneName = sceneName ?? string.Empty;
            if (string.Equals(_loadedCharacterUid, characterUid, StringComparison.OrdinalIgnoreCase)
                && string.Equals(_loadedSceneName, sceneName, StringComparison.OrdinalIgnoreCase))
                return;

            Cache.Clear();
            _loadedCharacterUid = characterUid;
            _loadedSceneName = sceneName;

            string path = GetCharacterSceneFilePath(characterUid, sceneName);
            EnemyLevelSaveData data = XmlFileStore.Load<EnemyLevelSaveData>(path);
            if (data?.Entries == null)
                return;

            for (int i = 0; i < data.Entries.Count; i++)
            {
                EnemyLevelData entry = Normalize(data.Entries[i]);
                if (entry == null || string.IsNullOrEmpty(entry.EnemyUid))
                    continue;
                Cache[entry.EnemyUid] = entry;
            }

            OutwardEnemiesLevelsPlugin.LogDebug($"Loaded scene levels uid={characterUid} scene={sceneName} count={Cache.Count} path={path}");
        }

        public static bool TryGet(string enemyUid, out EnemyLevelData data)
        {
            data = null;
            if (string.IsNullOrEmpty(enemyUid))
                return false;
            LoadForCurrentCharacterSceneIfNeeded();
            return Cache.TryGetValue(enemyUid, out data) && data != null;
        }

        public static IReadOnlyList<EnemyLevelData> GetEntries(string characterUid, string sceneName)
        {
            LoadForCharacterScene(characterUid, sceneName);
            if (!string.Equals(_loadedCharacterUid, characterUid, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(_loadedSceneName, sceneName ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                return Array.Empty<EnemyLevelData>();

            List<EnemyLevelData> list = new List<EnemyLevelData>(Cache.Count);
            foreach (var kv in Cache)
            {
                if (kv.Value != null)
                    list.Add(kv.Value);
            }
            return list;
        }

        public static void SetAndSave(EnemyLevelData data)
        {
            if (data == null || string.IsNullOrEmpty(data.EnemyUid))
                return;
            LoadForCurrentCharacterSceneIfNeeded();
            Cache[data.EnemyUid] = Normalize(data);
            SaveCurrent();
        }

        public static void SetAndSaveForScene(EnemyLevelData data, string sceneName)
        {
            if (data == null || string.IsNullOrEmpty(data.EnemyUid))
                return;
            if (!TryGetLocalCharacterUID(out string uid))
                return;
            sceneName = sceneName ?? GetCurrentSceneName();

            // If target is current loaded scene, use cache path.
            if (string.Equals(_loadedCharacterUid, uid, StringComparison.OrdinalIgnoreCase)
                && string.Equals(_loadedSceneName, sceneName, StringComparison.OrdinalIgnoreCase))
            {
                Cache[data.EnemyUid] = Normalize(data);
                SaveCurrent();
                return;
            }

            // Write directly to target scene file without disturbing current scene cache.
            string path = GetCharacterSceneFilePath(uid, sceneName);
            EnemyLevelSaveData file = XmlFileStore.Load<EnemyLevelSaveData>(path) ?? new EnemyLevelSaveData();
            if (file.Entries == null) file.Entries = new List<EnemyLevelData>();
            EnemyLevelData normalized = Normalize(Clone(data));
            bool replaced = false;
            for (int i = 0; i < file.Entries.Count; i++)
            {
                if (file.Entries[i] != null && string.Equals(file.Entries[i].EnemyUid, normalized.EnemyUid, StringComparison.OrdinalIgnoreCase))
                {
                    file.Entries[i] = normalized;
                    replaced = true;
                    break;
                }
            }
            if (!replaced) file.Entries.Add(normalized);
            XmlFileStore.Save(path, file);
        }

        private static EnemyLevelData Clone(EnemyLevelData data)
        {
            if (data == null) return null;
            return new EnemyLevelData
            {
                EnemyUid = data.EnemyUid,
                Level = data.Level,
                ElementType = data.ElementType
            };
        }

        public static void SaveCurrent()
        {
            if (!TryGetLocalCharacterUID(out string uid))
                return;
            SaveForCharacterScene(uid, string.IsNullOrEmpty(_loadedSceneName) ? GetCurrentSceneName() : _loadedSceneName);
        }

        public static void SaveForCharacterScene(string characterUid, string sceneName)
        {
            if (string.IsNullOrEmpty(characterUid))
                return;
            EnemyLevelSaveData data = new EnemyLevelSaveData();
            foreach (KeyValuePair<string, EnemyLevelData> pair in Cache)
            {
                EnemyLevelData entry = Normalize(pair.Value);
                if (entry != null && !string.IsNullOrEmpty(entry.EnemyUid))
                    data.Entries.Add(entry);
            }
            string path = GetCharacterSceneFilePath(characterUid, sceneName);
            if (data.Entries.Count == 0)
            {
                if (File.Exists(path))
                    File.Delete(path);
                return;
            }
            XmlFileStore.Save(path, data);
        }

        public static void ClearCache()
        {
            Cache.Clear();
            _loadedCharacterUid = null;
            _loadedSceneName = null;
        }

        public static void ClearCurrentCharacterSceneSave()
        {
            try
            {
                if (!TryGetLocalCharacterUID(out string uid))
                    return;
                string scene = GetCurrentSceneName();
                Cache.Clear();
                _loadedCharacterUid = uid;
                _loadedSceneName = scene;
                string path = GetCharacterSceneFilePath(uid, scene);
                if (File.Exists(path))
                    File.Delete(path);
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"SceneLevelPersistenceService@ClearCurrentCharacterSceneSave error: {ex.Message}");
            }
        }

        public static EnemyLevelData Normalize(EnemyLevelData data)
        {
            if (data == null)
                return null;
            // Keep element assignment for both positive and negative levels.
            // Negative levels use element as weakness/type identity (no positive bonuses).
            return data;
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }
    }
}
