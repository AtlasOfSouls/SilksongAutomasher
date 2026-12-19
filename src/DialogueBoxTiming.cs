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

        // These warning labels/suppressions should be removed in the final version
        #pragma warning disable HARMONIZE004 // Undefined patch type
        internal static void DialogueStartPatch(ref Action onEnd, DialogueBox __instance)
        #pragma warning restore HARMONIZE004 // Undefined patch type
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
        /// Advances the text (but not text speed) on the first frame that the game sees it advanceable.
        /// TODO: remove this. This is a temporary stopgap to allow consistent timing tests while I work on automashing for text speed.
        /// </summary>
        // [HarmonyPostfix]
        // [HarmonyPatch(typeof(DialogueBox),nameof(DialogueBox.Update))]
        // static void AlwaysAdvanceText(DialogueBox __instance)
        // {
        //     if (!ManagerSingleton<InputHandler>.Instance.WasSkipButtonPressed && __instance.waitingToAdvance)
        //     {
        //         __instance.AdvanceConversation();
        //     }
        //     if (SilksongAutomasherPlugin.instance.IsMashButtonHeld() && __instance.isPrintingText)
        //     {
        //         __instance.AdvanceConversation();
        //     }
        // }
    }
}
