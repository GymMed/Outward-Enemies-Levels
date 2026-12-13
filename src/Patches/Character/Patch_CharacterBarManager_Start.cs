using HarmonyLib;
using OutwardEnemiesLevels.Services;

namespace OutwardEnemiesLevels.Patches.Character
{
    [HarmonyPatch(typeof(CharacterBarManager), "Start")]
    public class Patch_CharacterBarManager_Start
    {
        static void Postfix(CharacterBarManager __instance)
        {
            if (__instance == null)
                return;

            // When a bar manager starts, ensure the owning enemy has level data applied.
            // ScanScene/OnSceneLoaded handles bulk; this catches late-initialized enemies.
            global::Character character = __instance.TargetCharacter;
            if (character == null)
                return;

            EnemyLevelService.TryApplyToCharacter(character);
        }
    }
}
