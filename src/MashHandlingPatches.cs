/// author: AtlasOfSouls
/// © 2026 AtlasOfSouls

using HarmonyLib;

namespace SilksongAutomasher
{
    [HarmonyPatch]
    internal class MashHandlingPatches
    {
        // Matches perfect human mashing, no fps independency
        [HarmonyPrefix]
        [HarmonyPatch(typeof(DialogueBox), nameof(DialogueBox.Update))]
        static void MashPatch(DialogueBox __instance)
        {
            if (SilksongAutomasherPlugin.instance.IsAutoMashing() && __instance.isDialogueRunning && (__instance.isPrintingText || __instance.waitingToAdvance) && !ManagerSingleton<InputHandler>.Instance.WasSkipButtonPressed)
            {
                __instance.AdvanceConversation();
            }
        }
    }
}
