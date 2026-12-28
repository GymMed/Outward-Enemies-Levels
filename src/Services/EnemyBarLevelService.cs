using System;
using System.Collections.Generic;
using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Utility.UI;
using UnityEngine;
using UnityEngine.UI;

namespace OutwardEnemiesLevels.Services
{
    public static class EnemyBarLevelService
    {
        private static readonly Dictionary<int, Transform> PreparedPrefabs = new Dictionary<int, Transform>();
        private static Transform _fallbackEnemyBarPrefab;
        private static bool _searchedFallback;
        private static Sprite _cachedStarSprite;
        private static bool _starSpriteSearched;

        public static void ApplyLevelIndicator(Character character, EnemyLevelData data)
        {
            if (character == null || data == null || data.Level == 0)
                return;

            try
            {
                CharacterBarManager manager = character.GetComponent<CharacterBarManager>();
                if (manager == null)
                    manager = character.gameObject.AddComponent<CharacterBarManager>();

                Transform source = manager.BarDisplayPrefab != null ? manager.BarDisplayPrefab : FindFallbackEnemyBarPrefab();
                if (source == null)
                    return;

                Transform prepared = GetOrCreatePreparedPrefab(source);
                if (prepared == null)
                    return;

                bool changed = manager.BarDisplayPrefab != prepared;
                if (changed)
                {
                    bool wasEnabled = manager.enabled;
                    manager.BarDisplayPrefab = prepared;
                    // Cycle manager so CharacterBarListener is re-acquired with our prefab (same pattern as CharacterBarService).
                    manager.enabled = false;
                    manager.enabled = wasEnabled;
                }
                else if (!manager.enabled)
                {
                    manager.enabled = true;
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyBarLevelService@ApplyLevelIndicator error uid='{EnemyLevelService.GetCharacterUid(character)}': {ex.Message}");
            }
        }

        private static Transform FindFallbackEnemyBarPrefab()
        {
            if (_fallbackEnemyBarPrefab != null)
                return _fallbackEnemyBarPrefab;
            if (_searchedFallback)
                return _fallbackEnemyBarPrefab;
            _searchedFallback = true;

            try
            {
                _fallbackEnemyBarPrefab = FindPrefabByName("CharacterBar");
                if (_fallbackEnemyBarPrefab == null)
                    _fallbackEnemyBarPrefab = FindPrefabByName("PlayerBar");

                if (_fallbackEnemyBarPrefab == null)
                {
                    CharacterBarManager[] managers = Resources.FindObjectsOfTypeAll<CharacterBarManager>();
                    for (int i = 0; i < managers.Length; i++)
                    {
                        CharacterBarManager m = managers[i];
                        if (m == null || m.BarDisplayPrefab == null)
                            continue;
                        _fallbackEnemyBarPrefab = m.BarDisplayPrefab;
                        break;
                    }
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"EnemyBarLevelService@FindFallbackEnemyBarPrefab error: {ex.Message}");
            }

            return _fallbackEnemyBarPrefab;
        }

        private static Transform FindPrefabByName(string name)
        {
            Transform[] transforms = Resources.FindObjectsOfTypeAll<Transform>();
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform t = transforms[i];
                if (t != null && string.Equals(t.name, name, StringComparison.Ordinal))
                    return t;
            }
            return null;
        }

        private static Transform GetOrCreatePreparedPrefab(Transform source)
        {
            if (source == null)
                return null;

            int id = source.GetInstanceID();
            if (PreparedPrefabs.TryGetValue(id, out Transform cached) && cached != null)
                return cached;

            Transform prepared = CreatePreparedPrefab(source);
            PreparedPrefabs[id] = prepared;
            return prepared;
        }

        private static Transform CreatePreparedPrefab(Transform source)
        {
            GameObject clone = UnityEngine.Object.Instantiate(source.gameObject);
            clone.name = source.name + "_Enemies_Levels";
            clone.hideFlags = HideFlags.HideAndDontSave;
            UnityEngine.Object.DontDestroyOnLoad(clone);

            if (clone.GetComponentInChildren<EnemyLevelBarLabel>(true) == null)
                CreateLabelObject(clone.transform);

            return clone.transform;
        }

        private static void CreateLabelObject(Transform root)
        {
            GameObject go = new GameObject("EnemyLevelStars", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter), typeof(LayoutElement), typeof(EnemyLevelBarLabel));
            go.transform.SetParent(root, false);

            // Put near top of hierarchy (3rd if possible), never last.
            int siblingIndex = Mathf.Min(2, Mathf.Max(0, root.childCount - 1));
            go.transform.SetSiblingIndex(siblingIndex);

            // Overlay only: never let stars affect the bar's layout/damage-indicator positioning.
            LayoutElement layoutElement = go.GetComponent<LayoutElement>();
            layoutElement.ignoreLayout = true;
            layoutElement.minWidth = 0f;
            layoutElement.minHeight = 0f;
            layoutElement.flexibleWidth = 0f;
            layoutElement.flexibleHeight = 0f;

            RectTransform rt = go.GetComponent<RectTransform>();
            // Centered above the bar by default (runtime config can change alignment).
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 6f);
            rt.sizeDelta = new Vector2(200f, 28f);

            HorizontalLayoutGroup layout = go.GetComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 3f; // small 2-3px padding between stars
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(0, 0, 0, 0);

            ContentSizeFitter fitter = go.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            EnemyLevelBarLabel label = go.GetComponent<EnemyLevelBarLabel>();
            label.LayoutGroup = layout;

            Sprite starSprite = TryLoadStarSprite();
            if (starSprite != null)
            {
                label.StarTemplate = CreateStarTemplate(go.transform, starSprite);
            }
            else
            {
                // Fallback: spaced unicode stars (alignment controlled by config at runtime).
                Text text = go.AddComponent<Text>();
                text.alignment = TextAnchor.MiddleCenter;
                text.fontSize = 20;
                text.fontStyle = FontStyle.Bold;
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.supportRichText = false;
                text.text = string.Empty;
                text.color = ColorTintService.GrowthStarBaseColor;
                text.enabled = false;

                Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                if (font == null)
                    font = Font.CreateDynamicFontFromOSFont("Arial", 20);
                if (font != null)
                    text.font = font;

                Outline outline = go.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.90f);
                outline.effectDistance = new Vector2(1f, -1f);

                label.FallbackLabel = text;
                label.FallbackOutline = outline;
            }

            go.layer = root.gameObject.layer;
        }

        private static Image CreateStarTemplate(Transform parent, Sprite sprite)
        {
            GameObject iconGo = new GameObject("StarTemplate", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
            iconGo.transform.SetParent(parent, false);

            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.sizeDelta = new Vector2(20f, 20f);

            Image img = iconGo.GetComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.color = ColorTintService.GrowthStarBaseColor;
            img.enabled = true;

            Outline outline = iconGo.GetComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.90f);
            outline.effectDistance = new Vector2(1f, -1f);

            // "Broken" crack overlay (shown only for under-leveled stars).
            GameObject crackGo = new GameObject("Crack", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            crackGo.transform.SetParent(iconGo.transform, false);
            RectTransform crackRt = crackGo.GetComponent<RectTransform>();
            crackRt.anchorMin = new Vector2(0.5f, 0.5f);
            crackRt.anchorMax = new Vector2(0.5f, 0.5f);
            crackRt.pivot = new Vector2(0.5f, 0.5f);
            crackRt.anchoredPosition = new Vector2(0f, 0f);
            crackRt.sizeDelta = new Vector2(4f, 24f);
            crackRt.localRotation = Quaternion.Euler(0f, 0f, 32f);
            Image crackImg = crackGo.GetComponent<Image>();
            crackImg.color = new Color(0.20f, 0.10f, 0.05f, 0.98f);
            crackImg.raycastTarget = false;
            crackGo.SetActive(false);

            GameObject crackGo2 = new GameObject("Crack2", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            crackGo2.transform.SetParent(iconGo.transform, false);
            RectTransform crackRt2 = crackGo2.GetComponent<RectTransform>();
            crackRt2.anchorMin = new Vector2(0.5f, 0.5f);
            crackRt2.anchorMax = new Vector2(0.5f, 0.5f);
            crackRt2.pivot = new Vector2(0.5f, 0.5f);
            crackRt2.anchoredPosition = new Vector2(1f, -1f);
            crackRt2.sizeDelta = new Vector2(2.5f, 14f);
            crackRt2.localRotation = Quaternion.Euler(0f, 0f, -18f);
            Image crackImg2 = crackGo2.GetComponent<Image>();
            crackImg2.color = new Color(0.20f, 0.10f, 0.05f, 0.98f);
            crackImg2.raycastTarget = false;
            crackGo2.SetActive(false);

            iconGo.SetActive(false); // template only; cloned per star
            return img;
        }

        private static Sprite TryLoadStarSprite()
        {
            if (_starSpriteSearched)
                return _cachedStarSprite;
            _starSpriteSearched = true;

            try
            {
                string pluginDir = OutwardEnemiesLevelsPlugin.GetProjectLocation();
                string[] candidates = new[]
                {
                    System.IO.Path.Combine(pluginDir, "SideLoader", "Enemies_Levels", "Textures", "star.png"),
                    System.IO.Path.Combine(pluginDir, "SideLoader", "Textures", "star.png"),
                    System.IO.Path.Combine(pluginDir, "Enemies_Levels", "star.png"),
                    System.IO.Path.Combine(pluginDir, "star.png"),
                    System.IO.Path.Combine(pluginDir, "..", "Public", "Sideloader", "Enemies_Levels", "Textures", "star.png"),
                };

                for (int i = 0; i < candidates.Length; i++)
                {
                    string path = candidates[i];
                    if (!System.IO.File.Exists(path))
                        continue;

                    byte[] bytes = System.IO.File.ReadAllBytes(path);
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!tex.LoadImage(bytes))
                        continue;
                    tex.name = "EnemyLevelStar";
                    _cachedStarSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                    OutwardEnemiesLevelsPlugin.LogMessage($"Loaded star icon: {path}");
                    return _cachedStarSprite;
                }
            }
            catch (Exception ex)
            {
                OutwardEnemiesLevelsPlugin.LogMessage($"TryLoadStarSprite error: {ex.Message}");
            }

            return null;
        }

        public static void ResetCache()
        {
            PreparedPrefabs.Clear();
            _fallbackEnemyBarPrefab = null;
            _searchedFallback = false;
        }
    }
}
