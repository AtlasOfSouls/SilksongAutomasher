/// author: AtlasOfSouls
/// © 2026 AtlasOfSouls

using System;
using HarmonyLib;

namespace SilksongAutomasher
{
    /// <summary>
    /// For timing how long a dialogue box is open, between individual boxes as well as start -> finish.
    /// </summary>
    [HarmonyPatch]
    internal class DialogueBoxTiming
    {
        static DateTime dialogueStartTime;
        static Action? onEndVanillaAction;

        [HarmonyPrefix]
        [HarmonyPatch(typeof(DialogueBox), nameof(DialogueBox.RunDialogue))]
        static void DialogueStartPatch(ref Action onEnd, DialogueBox __instance)
        {
            SilksongAutomasherPlugin.LogInfo("Dialogue starting to run.");
            dialogueStartTime = DateTime.Now;
            // Inserting an ending point for the timer by putting a middleman into the vanilla onEnd action.
            // Otherwise coroutines make it difficult to track the ending.
            if (onEnd != null)
            {
                onEndVanillaAction = onEnd;
            }
            onEnd = DialogueEnd;
            __instance.AdvanceConversation();
        }

        #pragma warning disable HARMONIZE004 // Undefined patch type
        static void DialogueEnd()
        #pragma warning restore HARMONIZE004 // Undefined patch type
        {
            DateTime dialogueEndTime = DateTime.Now;
            SilksongAutomasherPlugin.LogInfo($"Dialogue has ended. Start time: {dialogueStartTime}, End time: {dialogueEndTime}.");
            TimeSpan timeSpan = new TimeSpan(dialogueEndTime.Ticks - dialogueStartTime.Ticks);
            double milliseconds = timeSpan.TotalMilliseconds;
            double seconds = timeSpan.TotalSeconds;
            SilksongAutomasherPlugin.LogInfo($"Tick difference: {milliseconds} milliseconds ({seconds} seconds).");
            if (onEndVanillaAction != null)
            {
                onEndVanillaAction();
            }
            onEndVanillaAction = null;
        }

        /// <summary>
        /// Changes to always use the fast reveal speed, so it no longer resets when switching textboxes.
        /// </summary>
        [HarmonyPostfix]
        [HarmonyPatch(typeof(DialogueBox),nameof(DialogueBox.AdvanceConversation))]
        static void AlwaysFastRevealSpeed(DialogueBox __instance)
        {
            __instance.currentRevealSpeed = __instance.fastRevealSpeed;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(DialogueBox),nameof(DialogueBox.Update))]
        static void AlwaysAdvanceText(DialogueBox __instance)
        {
            if (!ManagerSingleton<InputHandler>.Instance.WasSkipButtonPressed && __instance.waitingToAdvance)
            {
                __instance.AdvanceConversation();
            }
        }
    }
}
