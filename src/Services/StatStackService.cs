namespace OutwardEnemiesLevels.Services
{
    /// <summary>
    /// Safe, idempotent stat stack helpers. Outward's raw AddStack(string) throws on duplicate,
    /// so reapply must remove+add (or use an upsert pattern) and then Update() the stat.
    /// </summary>
    public static class StatStackService
    {
        public static void UpsertRawStack(Stat stat, string source, float value)
        {
            if (stat == null || string.IsNullOrEmpty(source))
                return;

            // Raw AddStack(string) throws if the key exists; remove first for idempotent reapply.
            stat.RemoveStack(source, false);
            StatStack stack = stat.AddStack(source);
            if (stack != null)
                stack.Refresh(value);
            stat.Update();
        }

        public static void UpsertMultiplierStack(Stat stat, string source, float value)
        {
            if (stat == null || string.IsNullOrEmpty(source))
                return;

            // AddMultiplierStack upserts, but we still Update() to ensure CurrentValue is recalculated.
            stat.AddMultiplierStack(source, value);
            stat.Update();
        }

        public static void RemoveRawStack(Stat stat, string source)
        {
            if (stat == null || string.IsNullOrEmpty(source))
                return;
            stat.RemoveStack(source, false);
            stat.Update();
        }
    }
}
