using System.Collections.Generic;
using OutwardEnemiesLevels.BepInEx.Configs;
using OutwardEnemiesLevels.Models;
using OutwardEnemiesLevels.Services;
using OutwardEnemiesLevels.Utility.Extensions;
using UnityEngine;
using UnityEngine.UI;

namespace OutwardEnemiesLevels.Utility.UI
{
    public class EnemyLevelBarLabel : MonoBehaviour
    {
        public Text FallbackLabel;
        public Outline FallbackOutline;
        public Image StarTemplate;
        public HorizontalLayoutGroup LayoutGroup;
        public CharacterBarListener Listener;

        private readonly List<Image> _spawnedStars = new List<Image>();
        private string _lastKey;

        internal void Awake()
        {
            if (Listener == null)
                Listener = GetComponentInParent<CharacterBarListener>();
            if (FallbackLabel == null)
                FallbackLabel = GetComponent<Text>();
            if (FallbackOutline == null)
                FallbackOutline = GetComponent<Outline>();
            if (LayoutGroup == null)
                LayoutGroup = GetComponent<HorizontalLayoutGroup>();
            ApplyAlignment(GetConfiguredAlignment());
        }

        internal void LateUpdate()
        {
            try
            {
                Refresh();
            }
            catch
            {
                // Do not break bar UI.
            }
        }

        public void Refresh()
        {
            if (Listener == null)
                Listener = GetComponentInParent<CharacterBarListener>();
            if (Listener == null)
                return;

            Character character = Listener.TargetCharacter;
            EnemyLevelMarker marker = character != null ? character.GetComponent<EnemyLevelMarker>() : null;
            EnemyLevelData data = marker != null ? marker.Data : null;
            StarAlignmentOption alignment = GetConfiguredAlignment();
            ApplyAlignment(alignment);

            if (data == null || data.Level == 0)
            {
                SetVisible(false, 0, Color.white, alignment, true);
                _lastKey = null;
                return;
            }

            if (!gameObject.activeSelf)
                gameObject.SetActive(true);

            string key = data.EnemyUid + ":" + data.Level + ":" + data.ElementType + ":" + alignment;
            bool isGrowth = data.IsGrowth;
            Color fill = ColorTintService.GetStarColor(isGrowth, (DamageType.Types)data.ElementType, data.AbsoluteLevel, OutwardEnemiesLevels.BepInEx.Configs.VisualConfig.TintIntensityPerLevel.Value);
            Color border = ColorTintService.GetStarBorderColor(isGrowth);
            if (_lastKey == key)
            {
                // Keep color fresh in case config changed.
                ApplyColor(fill, border, isGrowth);
                return;
            }

            _lastKey = key;
            SetVisible(true, data.AbsoluteLevel, fill, alignment, isGrowth, border);
        }

        private void SetVisible(bool visible, int starCount, Color color, StarAlignmentOption alignment, bool isGrowth)
        {
            SetVisible(visible, starCount, color, alignment, isGrowth, ColorTintService.GetStarBorderColor(isGrowth));
        }

        private void SetVisible(bool visible, int starCount, Color fill, StarAlignmentOption alignment, bool isGrowth, Color border)
        {
            if (StarTemplate != null)
            {
                EnsureStarCount(visible ? starCount : 0);
                ApplyAlignment(alignment);
                ApplyColor(fill, border, isGrowth);
                if (FallbackLabel != null) FallbackLabel.enabled = false;
                return;
            }

            if (FallbackLabel == null)
                return;

            FallbackLabel.enabled = visible;
            if (!visible)
                return;

            FallbackLabel.text = BuildStars(starCount, isGrowth);
            FallbackLabel.alignment = ToTextAnchor(alignment);
            FallbackLabel.color = fill;
            if (FallbackOutline != null)
            {
                FallbackOutline.enabled = true;
                FallbackOutline.effectColor = border;
            }
        }

        private static StarAlignmentOption GetConfiguredAlignment()
        {
            try
            {
                return VisualConfig.StarAlignment != null
                    ? VisualConfig.StarAlignment.Value
                    : StarAlignmentOption.Center;
            }
            catch { return StarAlignmentOption.Center; }
        }

        private static TextAnchor ToTextAnchor(StarAlignmentOption alignment)
        {
            switch (alignment)
            {
                case StarAlignmentOption.Left: return TextAnchor.MiddleLeft;
                case StarAlignmentOption.Right: return TextAnchor.MiddleRight;
                default: return TextAnchor.MiddleCenter;
            }
        }

        private static float GetConfiguredVerticalOffset()
        {
            try
            {
                return VisualConfig.StarVerticalOffset != null ? VisualConfig.StarVerticalOffset.Value : 6f;
            }
            catch { return 6f; }
        }

        private void ApplyAlignment(StarAlignmentOption alignment)
        {
            RectTransform rt = transform as RectTransform;
            if (rt != null)
            {
                float y = GetConfiguredVerticalOffset();
                switch (alignment)
                {
                    case StarAlignmentOption.Left:
                        rt.anchorMin = new Vector2(0f, 1f);
                        rt.anchorMax = new Vector2(0f, 1f);
                        rt.pivot = new Vector2(0f, 0f);
                        rt.anchoredPosition = new Vector2(4f, y);
                        break;
                    case StarAlignmentOption.Right:
                        rt.anchorMin = new Vector2(1f, 1f);
                        rt.anchorMax = new Vector2(1f, 1f);
                        rt.pivot = new Vector2(1f, 0f);
                        rt.anchoredPosition = new Vector2(-4f, y);
                        break;
                    default:
                        rt.anchorMin = new Vector2(0.5f, 1f);
                        rt.anchorMax = new Vector2(0.5f, 1f);
                        rt.pivot = new Vector2(0.5f, 0f);
                        rt.anchoredPosition = new Vector2(0f, y);
                        break;
                }
            }

            if (LayoutGroup != null)
            {
                LayoutGroup.childAlignment = ToTextAnchor(alignment);
            }

            if (FallbackLabel != null)
            {
                FallbackLabel.alignment = ToTextAnchor(alignment);
            }
        }

        private void EnsureStarCount(int count)
        {
            if (StarTemplate == null)
                return;

            while (_spawnedStars.Count < count)
            {
                Image img = Instantiate(StarTemplate, StarTemplate.transform.parent);
                img.gameObject.name = "Star_" + _spawnedStars.Count;
                img.gameObject.SetActive(true);
                img.enabled = true;
                _spawnedStars.Add(img);
            }

            for (int i = 0; i < _spawnedStars.Count; i++)
            {
                bool active = i < count;
                if (_spawnedStars[i] != null && _spawnedStars[i].gameObject.activeSelf != active)
                    _spawnedStars[i].gameObject.SetActive(active);
            }
        }

        private void ApplyColor(Color fill, Color border, bool isGrowth)
        {
            for (int i = 0; i < _spawnedStars.Count; i++)
            {
                Image img = _spawnedStars[i];
                if (img == null || !img.gameObject.activeSelf)
                    continue;
                img.color = fill;
                Outline outline = img.GetComponent<Outline>();
                if (outline != null)
                {
                    outline.enabled = true;
                    outline.effectColor = border;
                    outline.effectDistance = new Vector2(1f, -1f);
                }

                Transform crack = img.transform.Find("Crack");
                if (crack != null)
                {
                    crack.gameObject.SetActive(!isGrowth);
                    Image crackImg = crack.GetComponent<Image>();
                    if (crackImg != null)
                        crackImg.color = border;
                }
                Transform crack2 = img.transform.Find("Crack2");
                if (crack2 != null)
                {
                    crack2.gameObject.SetActive(!isGrowth);
                    Image crackImg2 = crack2.GetComponent<Image>();
                    if (crackImg2 != null)
                        crackImg2.color = border;
                }
            }

            if (FallbackLabel != null && FallbackLabel.enabled)
            {
                FallbackLabel.color = fill;
                if (FallbackOutline != null)
                    FallbackOutline.effectColor = border;
            }
        }

        public static string BuildStars(int count)
        {
            return BuildStars(count, true);
        }

        public static string BuildStars(int count, bool isGrowth)
        {
            if (count <= 0)
                return string.Empty;
            // Spaced stars for readability. Under-leveled uses broken/hollow star glyph.
            char star = isGrowth ? '★' : '☆';
            System.Text.StringBuilder sb = new System.Text.StringBuilder(count * 2);
            for (int i = 0; i < count; i++)
            {
                if (i > 0)
                    sb.Append(' ');
                sb.Append(star);
            }
            return sb.ToString();
        }
    }
}
