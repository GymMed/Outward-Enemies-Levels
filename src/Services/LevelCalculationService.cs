using System;

namespace OutwardEnemiesLevels.Services
{
    public static class LevelCalculationService
    {
        public static int ClampLevel(int minLevel, int maxLevel, int level)
        {
            if (minLevel > maxLevel)
            {
                int tmp = minLevel;
                minLevel = maxLevel;
                maxLevel = tmp;
            }
            if (level < minLevel) return minLevel;
            if (level > maxLevel) return maxLevel;
            return level;
        }

        public static float GetGameDays(double gameTimeSeconds)
        {
            if (gameTimeSeconds <= 0)
                return 0f;
            // EnvironmentConditions.GameTime is in game-time units (seconds in game time). Outward day length is driven by TOD; 
            // but GameTime advances with game time. A day is 24 in-game hours. In codebase GameTime is compared as hours-scale value.
            // Fallback: treat 24 units as one day.
            return (float)(gameTimeSeconds / 24.0);
        }

        public static float GetWeeksElapsed(float gameDays, int growthWindowDays)
        {
            if (growthWindowDays <= 0)
                return 0f;
            float clampedDays = gameDays;
            if (clampedDays < 0f) clampedDays = 0f;
            if (clampedDays > growthWindowDays) clampedDays = growthWindowDays;
            return clampedDays / 7f;
        }

        public static float GetStarChancePercent(int starCount, float baseStarChancePercent, float gameDays, int growthWindowDays, float growthPerWeekPercent)
        {
            if (starCount <= 0)
                return 0f;

            float weeks = GetWeeksElapsed(gameDays, growthWindowDays);
            float effectiveBase = baseStarChancePercent + (weeks * growthPerWeekPercent);
            if (effectiveBase < 0f) effectiveBase = 0f;
            if (effectiveBase > 100f) effectiveBase = 100f;

            // 1 star = effectiveBase, 2 stars = /2, 3 stars = /4 ...
            float chance = effectiveBase;
            for (int i = 1; i < starCount; i++)
            {
                chance = chance / 2f;
            }
            return chance;
        }

        /// <summary>
        /// Rolls a signed level. Positive = growth (yellow), negative = shrink (dark brown), 0 = no level.
        /// Evaluates higher star counts first so rare high levels win when rolled.
        /// </summary>
        public static int RollLevel(int minLevel, int maxLevel, float baseStarChancePercent, float gameDays, int growthWindowDays, float growthPerWeekPercent, float shrinkChancePercent, Random random)
        {
            if (minLevel > maxLevel)
            {
                int tmp = minLevel;
                minLevel = maxLevel;
                maxLevel = tmp;
            }
            if (minLevel == 0 && maxLevel == 0)
                return 0;
            if (random == null)
                random = new Random();

            int maxAbs = 0;
            int minAbs = int.MaxValue;
            for (int level = minLevel; level <= maxLevel; level++)
            {
                int abs = Math.Abs(level);
                if (abs > maxAbs) maxAbs = abs;
                if (abs < minAbs) minAbs = abs;
            }
            if (maxAbs <= 0)
                return 0;

            int rolledAbs = 0;
            for (int star = maxAbs; star >= 1; star--)
            {
                float chance = GetStarChancePercent(star, baseStarChancePercent, gameDays, growthWindowDays, growthPerWeekPercent);
                if (chance <= 0f)
                    continue;
                if (chance > 100f) chance = 100f;

                double roll = random.NextDouble() * 100.0;
                if (roll < chance)
                {
                    rolledAbs = star;
                    break;
                }
            }

            if (rolledAbs == 0)
                return 0;

            bool canGrow = maxLevel >= rolledAbs;
            bool canShrink = minLevel <= -rolledAbs;
            bool shrink = false;

            if (canGrow && canShrink)
            {
                double shrinkRoll = random.NextDouble() * 100.0;
                shrink = shrinkRoll < ClampPercent(shrinkChancePercent);
            }
            else if (canShrink)
            {
                shrink = true;
            }
            else if (canGrow)
            {
                shrink = false;
            }
            else
            {
                // No exact match; find nearest available direction.
                return FindNearestAvailableLevel(minLevel, maxLevel, shrinkChancePercent, random, rolledAbs);
            }

            int result = shrink ? -rolledAbs : rolledAbs;
            return ClampLevel(minLevel, maxLevel, result);
        }

        private static int FindNearestAvailableLevel(int minLevel, int maxLevel, float shrinkChancePercent, Random random, int rolledAbs)
        {
            // search downward
            for (int abs = rolledAbs; abs >= 1; abs--)
            {
                bool canGrow = maxLevel >= abs;
                bool canShrink = minLevel <= -abs;
                if (!canGrow && !canShrink) continue;
                bool shrink = canShrink && (!canGrow || random.NextDouble() * 100.0 < ClampPercent(shrinkChancePercent));
                return shrink ? -abs : abs;
            }
            return 0;
        }

        public static float ClampPercent(float value)
        {
            if (value < 0f) return 0f;
            if (value > 100f) return 100f;
            return value;
        }

        public static float GetHealthMultiplier(int level, float healthPercentPerLevel)
        {
            return GetHealthMultiplier(level, healthPercentPerLevel, 75f);
        }

        public static float GetHealthMultiplier(int level, float healthPercentPerLevel, float maxHealthReductionPercent)
        {
            // growth: +50% per level => 1 + 0.5*level
            // shrink: -50% per level => 1 + 0.5*level (level negative) clamped to configured floor
            float mult = 1f + ((level * healthPercentPerLevel) / 100f);
            if (level < 0)
            {
                float maxReduction = ClampPercent(maxHealthReductionPercent);
                float minMult = 1f - (maxReduction / 100f);
                if (minMult < 0.01f) minMult = 0.01f;
                if (mult < minMult) mult = minMult;
            }
            if (mult < 0.1f) mult = 0.1f;
            return mult;
        }

        public static float ClampNegativeDelta(float delta, float maxReduction)
        {
            // delta is expected negative for under-level penalties. Cap its magnitude.
            if (delta >= 0f)
                return delta;
            float cap = Math.Abs(maxReduction);
            if (cap <= 0f) return 0f;
            return delta < -cap ? -cap : delta;
        }

        public static float GetScaleMultiplier(int level, float scalePerLevel)
        {
            int abs = Math.Abs(level);
            float step = Math.Max(0f, scalePerLevel);
            float mult = level >= 0
                ? 1f + (abs * step)
                : 1f - (abs * step);
            if (mult < 0.35f) mult = 0.35f; // safety floor for under-leveled shrink
            if (mult > 5f) mult = 5f;
            return mult;
        }

        /// <summary>
        /// Opposite element defense penalty. Example: protectionBonus=+7, ratio=0.5 => -3.5.
        /// </summary>
        public static float GetOppositeDefensePenalty(float protectionBonus, float ratio)
        {
            if (ratio < 0f)
                ratio = 0f;
            return -(protectionBonus * ratio);
        }
    }
}
