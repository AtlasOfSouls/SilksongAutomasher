/// author: AtlasOfSouls
/// © 2026 AtlasOfSouls

using System;
using System.Collections;
using System.Collections.Generic;
using TMProOld;
using UnityEngine;

namespace SilksongAutomasher
{
    internal static class MashHandling
    {
        internal static float firstOpenDelayTimer = 0;
        static bool didFirstOpenDelayEndThisFrame = false;

        // Mailbox-like fields for use when sending/applying timesave; since timesave to apply is calculated outside of where everything else is, the timesave amount has to be held somewhere until it can be used.
        static float timeMailBox = 0;
        static bool isTimeMailboxLocked = true;
        static bool hasMail = false;

        internal static void Update()
        {
            if (didFirstOpenDelayEndThisFrame)
            {
                didFirstOpenDelayEndThisFrame = false;
            }

            if (firstOpenDelayTimer > 0)
            {
                firstOpenDelayTimer -= Time.deltaTime;
                if (firstOpenDelayTimer <= 0)
                {
                    didFirstOpenDelayEndThisFrame = true;
                }
            }
        }

        /// Precondition: a mash has happened this frame
        internal static void HandleMash(DateTime previousFrameTime, DateTime currentTime, DateTime mashingStartTime, int millisecondsBetweenMashes)
        {
            DialogueBox dialogueBox = DialogueBox._instance;
            if (dialogueBox == null)
            {
                return;
            }
            // Handles timesave related to activating faster text speed
            if (didFirstOpenDelayEndThisFrame || (dialogueBox.isPrintingText && dialogueBox.currentRevealSpeed == dialogueBox.regularRevealSpeed))
            {
                double millisecondsSinceMashCanBeValid;
                if (didFirstOpenDelayEndThisFrame)
                {
                    millisecondsSinceMashCanBeValid = -firstOpenDelayTimer / Time.timeScale * SilksongAutomasherPlugin.MILLISECONDS_PER_SECOND;
                } else
                {
                    millisecondsSinceMashCanBeValid = (currentTime.Ticks - previousFrameTime.Ticks) / (double)SilksongAutomasherPlugin.TICKS_PER_MILLISECOND;
                }
                // double millisecondsFromStartToCurrent = (currentTime.Ticks - mashingStartTime.Ticks) / (double)SilksongAutomasherPlugin.TICKS_PER_MILLISECOND;
                // double millisecondsSincePreviousMash = millisecondsFromStartToCurrent % millisecondsBetweenMashes;
                double millisecondsSinceValidMash = GetTimeSinceEarliestValidMash(currentTime, mashingStartTime, millisecondsBetweenMashes, millisecondsSinceMashCanBeValid);
                SilksongAutomasherPlugin.LogInfo($"time since valid: {millisecondsSinceMashCanBeValid}");
                // SilksongAutomasherPlugin.LogInfo($"time since mashStart: {millisecondsFromStartToCurrent}");
                // SilksongAutomasherPlugin.LogInfo($"time since previous mash: {millisecondsSincePreviousMash}");
                SilksongAutomasherPlugin.LogInfo($"time between mashes: {millisecondsBetweenMashes}");
                SilksongAutomasherPlugin.LogInfo($"time since valid mash: {millisecondsSinceValidMash}");
                if (millisecondsSinceValidMash >= 0)
                {
                    // double timeFromStartToValidMash = millisecondsBetweenMashes * (1 + Math.Floor((millisecondsFromStartToCurrent - millisecondsSinceOpenRealTime) / millisecondsBetweenMashes));
                    // double millisecondsSinceValidMash = millisecondsFromStartToCurrent - timeFromStartToValidMash;
                    double scaledSecondsSinceValidMash = millisecondsSinceValidMash / SilksongAutomasherPlugin.MILLISECONDS_PER_SECOND * Time.timeScale;
                    float fpsTimeloss = (float)(scaledSecondsSinceValidMash * (dialogueBox.fastRevealSpeed - dialogueBox.regularRevealSpeed) / dialogueBox.fastRevealSpeed);
                    SilksongAutomasherPlugin.LogInfo($"time lost to mash fps dependency: {fpsTimeloss} (scaled) seconds");
                    SilksongAutomasherPlugin.LogInfo($"is mailbox open: {!isTimeMailboxLocked}");
                    TryPutValueInMailBox(fpsTimeloss);
                    dialogueBox.AdvanceConversation();
                }
            }
        }

        /// Returns in milliseconds, assumes inputs are all milliseconds.
        /// Mashes that are directly on the validity time do not count.
        /// Negative values imply that no valid mash occurred, a valid mash will happen that amount of time into the future.
        static double GetTimeSinceEarliestValidMash(DateTime currentTime, DateTime mashingStartTime, int millisecondsBetweenMashes, double millisecondsSinceValid)
        {
            double millisecondsFromStartToCurrent = (currentTime.Ticks - mashingStartTime.Ticks) / (double)SilksongAutomasherPlugin.TICKS_PER_MILLISECOND;
            double validMashNumber = 1 + Math.Floor((millisecondsFromStartToCurrent - millisecondsSinceValid) / millisecondsBetweenMashes);
            // Case for when the mash was started after the validity point
            if (validMashNumber < 0)
            {
                return millisecondsFromStartToCurrent;
            }
            double timeFromStartToValidMash = millisecondsBetweenMashes * (validMashNumber);
            double millisecondsSinceValidMash = millisecondsFromStartToCurrent - timeFromStartToValidMash;
            return millisecondsSinceValidMash;
        }

        internal static void NotifyOfOpening(DialogueBox dialogueInstance)
        {
            firstOpenDelayTimer = dialogueInstance.firstOpenDelay;
        }

        static void OpenTimeMailBox()
        {
            isTimeMailboxLocked = false;
        }

        static void CloseTimeMailBox()
        {
            isTimeMailboxLocked = true;
        }

        static float EmptyTimeMailBox()
        {
            float result = timeMailBox;
            timeMailBox = 0;
            hasMail = false;
            return result;
        }

        static bool HasMail()
        {
            return hasMail;
        }

        static bool TryPutValueInMailBox(float value)
        {
            if (!isTimeMailboxLocked)
            {
                timeMailBox = value;
                hasMail = true;
            }
            return !isTimeMailboxLocked;
        }

        public static IEnumerator RunDialogueOverride(List<DialogueBox.DialogueLine> lines, bool overrideContinue, Action onEnd, int iD)
        {
            DialogueBox box = DialogueBox._instance;
            DialogueBoxTiming.DialogueStartPatch(ref onEnd, box);
            MashHandling.NotifyOfOpening(box);
            if (!box.textMesh)
            {
                yield break;
            }
            NPCControlBase dialogueInstigator = box.instigator;
            if (!dialogueInstigator)
            {
                yield break;
            }
            ToolItemManager.HideAttackToolReminder(false);
            EventRegister.SendEvent(EventRegisterEvents.DialogueBoxAppearing, null);
            if (dialogueInstigator)
            {
                dialogueInstigator.OnOpeningDialogueBox(lines[0]);
            }
            if (!box.isBoxOpen)
            {
                box.UpdateAppearance(lines[0]);
                if (box.stopAnimator)
                {
                    box.stopAnimator.gameObject.SetActive(false);
                }
                box.textMesh.text = string.Empty;
                box.hudFSM.SendEventSafe("OUT");
                OpenTimeMailBox();
                yield return new WaitForSeconds(box.firstOpenDelay);
                CloseTimeMailBox();
                if (!box.conversationEnded)
                {
                    box.animator.Play("Open");
                    box.isBoxOpen = true;
                }
            }
            int lineIndex = 0;
            while (lineIndex < lines.Count && !box.conversationEnded)
            {
                DialogueBox.DialogueLine line = lines[lineIndex];
                box.textMesh.text = string.Empty;
                if (DialogueBox.IsSpeakerDifferent(box.currentLine, line))
                {
                    yield return box.StartCoroutine(box.Close());
                    if (box.conversationEnded)
                    {
                        break;
                    }
                    box.UpdateAppearance(line);
                    box.animator.Play("Open");
                    box.isBoxOpen = true;
                }
                if (dialogueInstigator)
                {
                    dialogueInstigator.NewLineStarted(line);
                }
                box.textMesh.text = line.Text;
                TMP_TextInfo? textInfo = box.textMesh.GetTextInfo(line.Text);
                int pageCount = textInfo.pageCount;
                int num;
                for (int pageIndex = 0; pageIndex < pageCount; pageIndex = num + 1)
                {
                    box.textMesh.pageToDisplay = pageIndex + 1;
                    yield return box.StartCoroutine(MashHandling.PrintTextOverride(textInfo, pageIndex));
                    yield return new WaitForSeconds(box.lineEndPause);
                    if (pageIndex < pageCount - 1)
                    {
                        yield return box.LineEndedWait(false);
                    }
                    num = pageIndex;
                }
                if (dialogueInstigator)
                {
                    dialogueInstigator.NewLineEnded(line);
                }
                yield return box.StartCoroutine(box.LineEndedWait(DialogueBox.WillShowFullStop(lines, lineIndex, overrideContinue)));
                line = default(DialogueBox.DialogueLine);
                textInfo = null;
                num = lineIndex;
                lineIndex = num + 1;
            }
            if (dialogueInstigator)
            {
                dialogueInstigator.OnDialogueBoxEnded();
            }
            if (onEnd != null)
            {
                onEnd();
            }
            if (DialogueBox._conversationID == iD)
            {
                DialogueBox._onCancelledCallback = null;
            }
            if (dialogueInstigator && dialogueInstigator.AutoEnd)
            {
                DialogueBox.EndConversation(true, null);
            }
            yield break;
        }

        public static IEnumerator PrintTextOverride(TMP_TextInfo textInfo, int pageIndex)
        {
            DialogueBox box = DialogueBox._instance;
            TMP_PageInfo pageInfo = textInfo.pageInfo[pageIndex];
            box.isPrintingText = true;
            box.textMesh.maxVisibleCharacters = pageInfo.firstCharacterIndex;
            if (!CheatManager.IsTextPrintSkipEnabled)
            {
                float visibleCharacters = (float)pageInfo.firstCharacterIndex;
                float charactersSaved = 0;
                bool hasAppliedTimeSave = false;
                if (HasMail())
                {
                    float timeSaveFromMailbox = EmptyTimeMailBox();
                    charactersSaved = timeSaveFromMailbox * box.fastRevealSpeed;
                    visibleCharacters += charactersSaved;
                    hasAppliedTimeSave = true;
                    SilksongAutomasherPlugin.LogInfo($"Applied {timeSaveFromMailbox} (scaled) seconds of timesave by skipping {charactersSaved} dialogue characters.");
                }
                OpenTimeMailBox();
                while (box.textMesh.maxVisibleCharacters < pageInfo.lastCharacterIndex)
                {
                    yield return null;
                    if (HasMail())
                    {
                        float timeToSave = EmptyTimeMailBox();
                        CloseTimeMailBox();
                        if (hasAppliedTimeSave)
                        {
                            SilksongAutomasherPlugin.LogError("Somehow, timesave has been applied multiple times. This is not intended.");
                        }
                        charactersSaved = timeToSave * box.fastRevealSpeed;
                        visibleCharacters += charactersSaved;
                        hasAppliedTimeSave = true;
                        SilksongAutomasherPlugin.LogInfo($"Applied {timeToSave} (scaled) seconds of timesave by skipping {charactersSaved} dialogue characters.");
                    }
                    visibleCharacters += box.currentRevealSpeed * Time.deltaTime;
                    box.textMesh.maxVisibleCharacters = Mathf.RoundToInt(visibleCharacters);
                }
                CloseTimeMailBox();
                // Check if the mash timesave actually saved a frame or not
                // If the characters without the save at the end would not have broken the loop, then at least 1 frame was saved
                if (Mathf.RoundToInt(visibleCharacters - charactersSaved) < pageInfo.lastCharacterIndex)
                {
                    SilksongAutomasherPlugin.LogInfo($"Automasher saved at least 1 frame here.");
                } else
                {
                    SilksongAutomasherPlugin.LogInfo($"Automasher did not save any frames on this text.");
                }
            }
            box.textMesh.maxVisibleCharacters = int.MaxValue;
            box.isPrintingText = false;
            yield break;
        }
    }
}
