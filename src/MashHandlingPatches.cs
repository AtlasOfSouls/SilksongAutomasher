/// author: AtlasOfSouls
/// © 2026 AtlasOfSouls

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;

namespace SilksongAutomasher
{
    [HarmonyPatch]
    internal class MashHandlingPatches
    {
        /// Swaps out the vanilla RunDialogue with a custom version to give easier access
        [HarmonyTranspiler]
        [HarmonyPatch(typeof(DialogueBox), nameof(DialogueBox.StartConversation), [typeof(string), typeof(NPCControlBase), typeof(bool), typeof(DialogueBox.DisplayOptions), typeof(Action), typeof(Action)])]
        static IEnumerable<CodeInstruction> PrintTextTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new(instructions);
            string nameOfMethodToOverrideWith;
            if (typeof(ToolItemManager).GetMethod("HideAttackToolReminder") != null)
            {
                nameOfMethodToOverrideWith = "RunDialogueOverride";
            } else
            {
                nameOfMethodToOverrideWith = "RunDialogueOverrideOld";
            }
            CodeInstruction callToOverwriteMethod = new CodeInstruction(OpCodes.Call, typeof(MashHandling).GetMethod(nameOfMethodToOverrideWith));
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].opcode == OpCodes.Callvirt && codes[i].operand.ToString().StartsWith("System.Collections.IEnumerator RunDialogue"))
                {
                    codes[i] = callToOverwriteMethod;
                    for (int j = i; j > 0; j--)
                    {
                        if (codes[j].opcode == OpCodes.Ldsfld && codes[j].operand.ToString().Equals("DialogueBox _instance"))
                        {
                            codes[j].opcode = OpCodes.Nop;
                            break;
                        }
                    }
                }
            }
            return codes.AsEnumerable();
        }

        // Matches perfect human mashing, no fps independency
        [HarmonyPrefix]
        [HarmonyPatch(typeof(DialogueBox), nameof(DialogueBox.Update))]
        static void PerfectHumanMashPatch(DialogueBox __instance)
        {
            if (SilksongAutomasherPlugin.instance.automasherMode.Value == SilksongAutomasherPlugin.MashMode.PerfectHumanMash && __instance.isDialogueRunning && (__instance.isPrintingText || __instance.waitingToAdvance) && !ManagerSingleton<InputHandler>.Instance.WasSkipButtonPressed)
            {
                __instance.AdvanceConversation();
            }
        }
    }
}
