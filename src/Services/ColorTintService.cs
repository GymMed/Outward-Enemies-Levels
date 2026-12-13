using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace OutwardEnemiesLevels.Services
{
    public static class ColorTintService
    {
        public static readonly DamageType.Types[] EligibleElementTypes = new[]
        {
            DamageType.Types.Physical,
            DamageType.Types.Ethereal,
            DamageType.Types.Decay,
            DamageType.Types.Electric,
            DamageType.Types.Frost,
            DamageType.Types.Fire
        };

        private static readonly Dictionary<DamageType.Types, Color> ElementColors = new Dictionary<DamageType.Types, Color>
        {
            { DamageType.Types.Physical, new Color(0.75f, 0.75f, 0.75f, 1f) },
            { DamageType.Types.Ethereal,  new Color(0.65f, 0.35f, 1.00f, 1f) },
            { DamageType.Types.Decay,     new Color(0.45f, 0.85f, 0.25f, 1f) },
            { DamageType.Types.Electric,  new Color(1.00f, 0.92f, 0.25f, 1f) }, // yellow-ish (lightning)
            { DamageType.Types.Frost,     new Color(0.60f, 0.90f, 1.00f, 1f) }, // blue-ish
            { DamageType.Types.Fire,      new Color(1.00f, 0.45f, 0.20f, 1f) }
        };

        private static readonly string[] ColorPropertyNames = new[]
        {
            "_Color",
            "_TintColor",
            "_MainColor",
            "_BaseColor",
            "_EmissionColor",
            "_EmissiveColor",
            "_ReflectColor",
            "_SpecColor"
        };

        public static readonly Color GrowthStarBaseColor = new Color(1.00f, 0.86f, 0.20f, 1f);   // yellow
        public static readonly Color GrowthStarBorderColor = new Color(0f, 0f, 0f, 0.90f);
        public static readonly Color ShrinkStarFillColor = new Color(0.78f, 0.62f, 0.42f, 1f);    // clear brown (reversed from dark)
        public static readonly Color ShrinkStarBorderColor = new Color(0.28f, 0.16f, 0.07f, 1f);  // darker brown border
        public static readonly Color ShrinkStarBaseColor = ShrinkStarFillColor; // legacy name alias for compatibility in code

        public static bool IsEligibleElement(DamageType.Types type)
        {
            for (int i = 0; i < EligibleElementTypes.Length; i++)
                if (EligibleElementTypes[i] == type)
                    return true;
            return false;
        }

        public static DamageType.Types GetRandomEligibleElement(System.Random random)
        {
            if (random == null) random = new System.Random();
            int index = random.Next(0, EligibleElementTypes.Length);
            return EligibleElementTypes[index];
        }

        public static Color GetElementColor(DamageType.Types type)
        {
            if (ElementColors.TryGetValue(type, out Color color))
                return color;
            return Color.white;
        }

        public static float GetTintStrength(int absoluteLevel, float tintIntensityPerLevel)
        {
            // Stronger growth curve so tint is clearly visible at level 1+.
            float perLevel = Mathf.Max(0f, tintIntensityPerLevel);
            float t = 0.20f + (absoluteLevel * perLevel);
            return Mathf.Clamp01(t);
        }

        public static Color GetStarColor(bool isGrowth, DamageType.Types elementType, int absoluteLevel, float tintIntensityPerLevel)
        {
            if (IsEligibleElement(elementType))
            {
                Color element = GetElementColor(elementType);
                if (isGrowth)
                {
                    float t = Mathf.Clamp01(absoluteLevel * Mathf.Max(0f, tintIntensityPerLevel));
                    Color tinted = Color.Lerp(GrowthStarBaseColor, element, Mathf.Clamp01(0.45f + (t * 0.55f)));
                    tinted.a = 1f;
                    return tinted;
                }

                // Under-leveled: fill uses element color (identity/weakness), border stays brown.
                Color under = Color.Lerp(element, new Color(0.85f, 0.75f, 0.65f, 1f), 0.20f);
                under.a = 1f;
                return under;
            }

            Color baseColor = isGrowth ? GrowthStarBaseColor : ShrinkStarFillColor;
            baseColor.a = 1f;
            return baseColor;
        }

        public static Color GetStarBorderColor(bool isGrowth)
        {
            return isGrowth ? GrowthStarBorderColor : ShrinkStarBorderColor;
        }

        public static void ApplyTintToHierarchy(GameObject root, DamageType.Types elementType, int absoluteLevel, float tintIntensityPerLevel)
        {
            ApplyTintToHierarchy(root, elementType, absoluteLevel, tintIntensityPerLevel, null);
        }

        public static void ApplyTintToHierarchy(GameObject root, DamageType.Types elementType, int absoluteLevel, float tintIntensityPerLevel, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker)
        {
            ApplyTintToHierarchy(root, elementType, absoluteLevel, tintIntensityPerLevel, marker, false);
        }

        public static void ApplyTintToHierarchy(GameObject root, DamageType.Types elementType, int absoluteLevel, float tintIntensityPerLevel, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker, bool deepScan)
        {
            if (root == null || absoluteLevel <= 0)
                return;

            Color tint = GetElementColor(elementType);
            float t = GetTintStrength(absoluteLevel, tintIntensityPerLevel);
            if (t <= 0f)
                return;

            HashSet<int> visitedMaterials = new HashSet<int>();
            HashSet<int> visitedRenderers = new HashSet<int>();

            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
                TintRenderer(renderers[i], tint, t, visitedMaterials, visitedRenderers, marker);

            ParticleSystem[] particles = root.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < particles.Length; i++)
                TintParticleSystem(particles[i], tint, t, marker);

            // Optional deep scan: expensive reflection over all components/fields.
            if (deepScan)
            {
                HashSet<int> visitedComponents = new HashSet<int>();
                Component[] components = root.GetComponentsInChildren<Component>(true);
                for (int i = 0; i < components.Length; i++)
                    TintComponentFields(components[i], tint, t, visitedMaterials, visitedComponents, visitedRenderers, marker);
            }

            if (marker != null)
                marker.TintSnapshotTaken = true;
        }

        public static void TintRenderer(Renderer renderer, Color tint, float t, HashSet<int> visitedMaterials)
        {
            TintRenderer(renderer, tint, t, visitedMaterials, null, null);
        }

        public static void TintRenderer(Renderer renderer, Color tint, float t, HashSet<int> visitedMaterials, HashSet<int> visitedRenderers)
        {
            TintRenderer(renderer, tint, t, visitedMaterials, visitedRenderers, null);
        }

        public static void TintParticleSystem(ParticleSystem ps, Color tint, float t, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker)
        {
            if (ps == null) return;
            try
            {
                int id = ps.GetInstanceID();
                var main = ps.main;
                if (marker != null && !marker.OriginalParticleStartColors.ContainsKey(id))
                    marker.OriginalParticleStartColors[id] = main.startColor;

                ParticleSystem.MinMaxGradient original = marker != null && marker.OriginalParticleStartColors.TryGetValue(id, out var saved)
                    ? saved
                    : main.startColor;

                main.startColor = BlendMinMaxGradient(original, tint, t);
            }
            catch { }
        }

        private static ParticleSystem.MinMaxGradient BlendMinMaxGradient(ParticleSystem.MinMaxGradient original, Color tint, float t)
        {
            switch (original.mode)
            {
                case ParticleSystemGradientMode.Color:
                    return new ParticleSystem.MinMaxGradient(BlendColor(original.color, tint, t));
                case ParticleSystemGradientMode.TwoColors:
                    return new ParticleSystem.MinMaxGradient(
                        BlendColor(original.colorMin, tint, t),
                        BlendColor(original.colorMax, tint, t));
                case ParticleSystemGradientMode.Gradient:
                    return new ParticleSystem.MinMaxGradient(BlendGradient(original.gradient, tint, t));
                case ParticleSystemGradientMode.TwoGradients:
                    return new ParticleSystem.MinMaxGradient(
                        BlendGradient(original.gradientMin, tint, t),
                        BlendGradient(original.gradientMax, tint, t));
                default:
                    return original;
            }
        }

        private static Gradient BlendGradient(Gradient g, Color tint, float t)
        {
            if (g == null) return g;
            Gradient copy = new Gradient();
            var colorKeys = g.colorKeys;
            if (colorKeys != null)
            {
                for (int i = 0; i < colorKeys.Length; i++)
                    colorKeys[i].color = BlendColor(colorKeys[i].color, tint, t);
            }
            var alphaKeys = g.alphaKeys;
            copy.SetKeys(colorKeys ?? g.colorKeys, alphaKeys ?? g.alphaKeys);
            copy.mode = g.mode;
            return copy;
        }

        private static Color BlendColor(Color original, Color tint, float t)
        {
            Color blended = Color.Lerp(original, tint, t);
            blended.a = original.a;
            return blended;
        }

        public static void TintRenderer(Renderer renderer, Color tint, float t, HashSet<int> visitedMaterials, HashSet<int> visitedRenderers, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker)
        {
            if (renderer == null)
                return;
            if (visitedRenderers != null && !visitedRenderers.Add(renderer.GetInstanceID()))
                return;

            // Skip SpriteRenderers by default: they are often used for UI/highlight/flash effects and
            // direct color overrides break runtime highlight animations. Mesh/particle renderers cover
            // character bodies and skill VFX, which is the intended tint target.
            if (renderer is SpriteRenderer)
            {
                return;
            }

            if (renderer is ParticleSystemRenderer)
            {
                TintMaterialArray(renderer.materials, tint, t, visitedMaterials, marker);
                return;
            }

            Material[] materials = renderer.materials; // instanced materials
            TintMaterialArray(materials, tint, t, visitedMaterials, marker);
        }

        private static void TintMaterialArray(Material[] materials, Color tint, float t, HashSet<int> visitedMaterials)
        {
            TintMaterialArray(materials, tint, t, visitedMaterials, null);
        }

        private static void TintMaterialArray(Material[] materials, Color tint, float t, HashSet<int> visitedMaterials, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker)
        {
            if (materials == null)
                return;
            for (int i = 0; i < materials.Length; i++)
                TintMaterial(materials[i], tint, t, visitedMaterials, marker);
        }

        public static void TintMaterial(Material mat, Color tint, float t, HashSet<int> visitedMaterials)
        {
            TintMaterial(mat, tint, t, visitedMaterials, null);
        }

        public static void TintMaterial(Material mat, Color tint, float t, HashSet<int> visitedMaterials, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker)
        {
            if (mat == null)
                return;
            int id = mat.GetInstanceID();
            if (visitedMaterials != null && !visitedMaterials.Add(id))
                return;

            Dictionary<string, Color> originalProps = null;
            if (marker != null)
            {
                if (!marker.OriginalMaterialColors.TryGetValue(id, out originalProps))
                {
                    originalProps = new Dictionary<string, Color>();
                    marker.OriginalMaterialColors[id] = originalProps;
                }
            }

            bool changed = false;
            for (int i = 0; i < ColorPropertyNames.Length; i++)
            {
                string prop = ColorPropertyNames[i];
                if (!mat.HasProperty(prop))
                    continue;

                Color original;
                if (originalProps != null && originalProps.TryGetValue(prop, out Color saved))
                    original = saved;
                else
                {
                    original = mat.GetColor(prop);
                    if (originalProps != null)
                        originalProps[prop] = original;
                }

                Color blended = Color.Lerp(original, tint, t);
                blended.a = original.a;
                mat.SetColor(prop, blended);
                changed = true;
            }

            // Fallback: some shaders expose .color only
            if (!changed && mat.HasProperty("_Color"))
            {
                Color original;
                if (originalProps != null && originalProps.TryGetValue("_Color", out Color saved))
                    original = saved;
                else
                {
                    original = mat.color;
                    if (originalProps != null) originalProps["_Color"] = original;
                }
                Color blended = Color.Lerp(original, tint, t);
                blended.a = original.a;
                mat.color = blended;
            }
        }

        private static void TintComponentFields(Component component, Color tint, float t, HashSet<int> visitedMaterials, HashSet<int> visitedComponents, HashSet<int> visitedRenderers, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker)
        {
            if (component == null)
                return;
            int compId = component.GetInstanceID();
            if (visitedComponents != null && !visitedComponents.Add(compId))
                return;

            // Skip our own UI label to avoid feedback loops.
            if (component is OutwardEnemiesLevels.Utility.UI.EnemyLevelBarLabel)
                return;

            Type type = component.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            FieldInfo[] fields = type.GetFields(flags);
            for (int i = 0; i < fields.Length; i++)
            {
                FieldInfo field = fields[i];
                if (typeof(Renderer).IsAssignableFrom(field.FieldType))
                    continue;
                string fname = field.Name;
                if (fname.IndexOf("sharedMaterial", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                object value = GetFieldValueSafe(field, component);
                TintMemberValue(field.FieldType, value, tint, t, visitedMaterials, visitedRenderers, marker);
                TryTintReferencedFxObject(fname, value, tint, t, visitedMaterials, visitedComponents, visitedRenderers, marker);
            }

            PropertyInfo[] props = type.GetProperties(flags);
            for (int i = 0; i < props.Length; i++)
            {
                PropertyInfo prop = props[i];
                if (!prop.CanRead || prop.GetIndexParameters().Length > 0)
                    continue;

                string name = prop.Name;
                if (string.Equals(name, "material", StringComparison.OrdinalIgnoreCase) || string.Equals(name, "materials", StringComparison.OrdinalIgnoreCase))
                    continue; // avoid Unity material instantiation via getter

                bool isMaterialRef = prop.PropertyType == typeof(Material) || prop.PropertyType == typeof(Material[]);
                bool isSpriteRenderer = prop.PropertyType == typeof(SpriteRenderer);
                bool isMaterialList = typeof(IList).IsAssignableFrom(prop.PropertyType) && name.IndexOf("material", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isFxRef = LooksLikeFxMemberName(name);

                if (!isMaterialRef && !isSpriteRenderer && !isMaterialList && !isFxRef)
                    continue;

                object value = GetPropertyValueSafe(prop, component);
                TintMemberValue(prop.PropertyType, value, tint, t, visitedMaterials, visitedRenderers, marker);
                if (isFxRef)
                    TryTintReferencedFxObject(name, value, tint, t, visitedMaterials, visitedComponents, visitedRenderers, marker);
            }
        }

        private static object GetFieldValueSafe(FieldInfo field, object obj)
        {
            try { return field.GetValue(obj); } catch { return null; }
        }

        private static object GetPropertyValueSafe(PropertyInfo prop, object obj)
        {
            try { return prop.GetValue(obj, null); } catch { return null; }
        }

        private static void TintMemberValue(Type memberType, object value, Color tint, float t, HashSet<int> visitedMaterials, HashSet<int> visitedRenderers, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker)
        {
            if (value == null)
                return;

            if (value is Material mat)
            {
                TintMaterial(mat, tint, t, visitedMaterials, marker);
                return;
            }

            if (value is Material[] mats)
            {
                TintMaterialArray(mats, tint, t, visitedMaterials, marker);
                return;
            }

            if (value is Renderer renderer)
            {
                TintRenderer(renderer, tint, t, visitedMaterials, visitedRenderers, marker);
                return;
            }

            // Skip SpriteRenderers (UI/highlight/flash safety).
            if (value is SpriteRenderer)
            {
                return;
            }

            if (value is IList list)
            {
                for (int i = 0; i < list.Count; i++)
                {
                    object item = null;
                    try { item = list[i]; } catch { }
                    if (item is Material lm)
                        TintMaterial(lm, tint, t, visitedMaterials, marker);
                    else if (item is Renderer lr)
                        TintRenderer(lr, tint, t, visitedMaterials, visitedRenderers, marker);
                    else if (item is Component lc)
                        TryTintReferencedFxObject(null, lc, tint, t, visitedMaterials, null, visitedRenderers, marker);
                    else if (item is GameObject lgo)
                        TryTintReferencedFxObject(null, lgo, tint, t, visitedMaterials, null, visitedRenderers, marker);
                }
            }
        }

        private static bool LooksLikeFxMemberName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return false;

            return name.IndexOf("fx", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("effect", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("particle", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("blast", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("explosion", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("projectile", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("vfx", StringComparison.OrdinalIgnoreCase) >= 0
                || name.IndexOf("skill", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static void TryTintReferencedFxObject(string memberName, object value, Color tint, float t, HashSet<int> visitedMaterials, HashSet<int> visitedComponents, HashSet<int> visitedRenderers, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker)
        {
            if (value == null)
                return;

            bool nameHint = LooksLikeFxMemberName(memberName);

            try
            {
                if (value is ParticleSystem ps)
                {
                    if (ps == null || ps.gameObject == null || !ps.gameObject.scene.IsValid()) return;
                    TintSceneGameObjectRenderers(ps.gameObject, tint, t, visitedMaterials, visitedRenderers, marker);
                    return;
                }

                if (value is Renderer r)
                {
                    if (r == null || r.gameObject == null || !r.gameObject.scene.IsValid()) return;
                    TintRenderer(r, tint, t, visitedMaterials, visitedRenderers, marker);
                    return;
                }

                if (value is GameObject go)
                {
                    if (!nameHint || go == null || !go.scene.IsValid()) return;
                    TintSceneGameObjectRenderers(go, tint, t, visitedMaterials, visitedRenderers, marker);
                    return;
                }

                if (value is Transform tr)
                {
                    if (!nameHint || tr == null || tr.gameObject == null || !tr.gameObject.scene.IsValid()) return;
                    TintSceneGameObjectRenderers(tr.gameObject, tint, t, visitedMaterials, visitedRenderers, marker);
                    return;
                }

                if (value is Component comp)
                {
                    if (comp == null || comp.gameObject == null || !comp.gameObject.scene.IsValid())
                        return;

                    // Always follow particle systems; follow other components only when name/type indicates FX.
                    bool typeHint = comp is ParticleSystem
                        || comp.GetType().Name.IndexOf("FX", StringComparison.OrdinalIgnoreCase) >= 0
                        || comp.GetType().Name.IndexOf("Blast", StringComparison.OrdinalIgnoreCase) >= 0
                        || comp.GetType().Name.IndexOf("Effect", StringComparison.OrdinalIgnoreCase) >= 0
                        || comp.GetType().Name.IndexOf("Particle", StringComparison.OrdinalIgnoreCase) >= 0
                        || comp.GetType().Name.IndexOf("Projectile", StringComparison.OrdinalIgnoreCase) >= 0;

                    if (!nameHint && !typeHint)
                        return;

                    TintSceneGameObjectRenderers(comp.gameObject, tint, t, visitedMaterials, visitedRenderers, marker);

                    // One bounded component scan to catch nested references (e.g. ShootBlast -> m_blasts -> m_explosionFX).
                    if (visitedComponents != null)
                        TintComponentFields(comp, tint, t, visitedMaterials, visitedComponents, visitedRenderers, marker);
                    return;
                }

                if (value is IList list)
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        object item = null;
                        try { item = list[i]; } catch { }
                        if (item != null)
                            TryTintReferencedFxObject(nameHint ? memberName : null, item, tint, t, visitedMaterials, visitedComponents, visitedRenderers, marker);
                    }
                }
            }
            catch { }
        }

        private static void TintSceneGameObjectRenderers(GameObject go, Color tint, float t, HashSet<int> visitedMaterials, HashSet<int> visitedRenderers, OutwardEnemiesLevels.Utility.Extensions.EnemyLevelMarker marker)
        {
            if (go == null || !go.scene.IsValid())
                return;

            Renderer[] renderers = go.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
                TintRenderer(renderers[i], tint, t, visitedMaterials, visitedRenderers, marker);
        }
    }
}
