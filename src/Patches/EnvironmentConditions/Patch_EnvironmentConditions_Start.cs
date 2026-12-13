using HarmonyLib;
using OutwardEnemiesLevels;

namespace OutwardEnemiesLevels.Patches.EnvironmentConditions
{
    [HarmonyPatch(typeof(global::EnvironmentConditions), "Start")]
    public static class Patch_EnvironmentConditions_Start
    {
        static void Postfix(global::EnvironmentConditions __instance)
        {
            if (__instance == null)
                return;
            OutwardEnemiesLevelsPlugin.Instance?.QueueSceneRefreshApply("EnvironmentConditions.Start");
        }
    }
}
