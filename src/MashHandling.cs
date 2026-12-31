/// author: AtlasOfSouls
/// © 2026 AtlasOfSouls

using System;
using System.Collections;
using System.Collections.Generic;
using GlobalSettings;
using TMProOld;
using UnityEngine;

namespace SilksongAutomasher
{
    internal static class MashHandling
    {
        internal static float firstOpenDelayTimer = 0;
        static bool didFirstOpenDelayEndThisFrame = false;

        internal static float lineEndTimer = 0;
        static bool didLineEndTimerEndThisFrame = false;

        // Mailbox-like fields for use when sending/applying timesave; since timesave to apply is calculated outside of where everything else is, the timesave amount has to be held somewhere until it can be used.
        static float timeMailBox = 0;
        static bool hasTextSpeedMail = false;
        static bool instantAdvanceLineWait = false;
        
        static Dictionary<int, DateTime> dialogueStartTimes = new();
        static int numDialogueIDs = 0;
        internal static float currentDeltaTime;
        static int frameDifferenceCausedByMasherThisText = 0;
        static float unscaledTimeDifferenceCausedByMasherThisText = 0;
        static float nonMashTimeDifference = 0;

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

            if (didLineEndTimerEndThisFrame)
            {
                didLineEndTimerEndThisFrame = false;
            }

            if (lineEndTimer > 0)
            {
                lineEndTimer -= Time.deltaTime;
                if (lineEndTimer <= 0)
                {
                    didLineEndTimerEndThisFrame = true;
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
            // Handles text speed related inputs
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
                double millisecondsSinceValidMash = GetTimeSinceEarliestValidMash(currentTime, mashingStartTime, millisecondsBetweenMashes, millisecondsSinceMashCanBeValid);
                SilksongAutomasherPlugin.LogExtraInfo($"Time since advancing text speed became \"valid\": {millisecondsSinceMashCanBeValid} milliseconds");
                SilksongAutomasherPlugin.LogExtraInfo($"Time since mash started: {(currentTime.Ticks - mashingStartTime.Ticks) / (double)SilksongAutomasherPlugin.TICKS_PER_MILLISECOND} milliseconds");
                SilksongAutomasherPlugin.LogExtraInfo($"Time since the first valid mash: {millisecondsSinceValidMash} milliseconds");
                if (millisecondsSinceValidMash >= 0)
                {
                    double scaledSecondsSinceValidMash = millisecondsSinceValidMash / SilksongAutomasherPlugin.MILLISECONDS_PER_SECOND * Time.timeScale;
                    // The game updates inputs before printing characters
                    double vanillaCharacterCountThisFrame = dialogueBox.fastRevealSpeed * Time.deltaTime;
                    double actualCharacterCountThisFrame = dialogueBox.fastRevealSpeed * scaledSecondsSinceValidMash + dialogueBox.regularRevealSpeed * (Time.deltaTime - scaledSecondsSinceValidMash);
                    double characterCountToChangeBy = actualCharacterCountThisFrame - vanillaCharacterCountThisFrame;
                    SilksongAutomasherPlugin.LogExtraInfo($"Character change that needs applying: {characterCountToChangeBy} characters, resulting in {characterCountToChangeBy / dialogueBox.fastRevealSpeed} (scaled) seconds (Negative = timeloss).");
                    PutValueInMailBox((float)characterCountToChangeBy);
                    dialogueBox.AdvanceConversation();
                }
            }

            /// Handles line end-related inputs
            if (didLineEndTimerEndThisFrame)
            {
                SilksongAutomasherPlugin.LogExtraInfo($"Mash input went through between lineEndPause and the next frame, speeding up the line end by one frame as a result.");
                instantAdvanceLineWait = true;
                frameDifferenceCausedByMasherThisText--;
                unscaledTimeDifferenceCausedByMasherThisText -= Time.deltaTime;
            } else if (dialogueBox.waitingToAdvance)
            {
                if (GetTimeSinceEarliestValidMash(currentTime, mashingStartTime, millisecondsBetweenMashes, (currentTime.Ticks - previousFrameTime.Ticks) / (double)SilksongAutomasherPlugin.TICKS_PER_MILLISECOND) > 0)
                {
                    SilksongAutomasherPlugin.LogExtraInfo($"Mash input went through between frames, speeding up the line end by one frame as a result.");
                    instantAdvanceLineWait = true;
                    frameDifferenceCausedByMasherThisText--;
                    unscaledTimeDifferenceCausedByMasherThisText -= Time.deltaTime;
                } else if (millisecondsBetweenMashes <= 0)
                {
                    SilksongAutomasherPlugin.LogExtraInfo($"Mash input went through on a normal frame ({millisecondsBetweenMashes - (currentTime.Ticks - mashingStartTime.Ticks) / (double)SilksongAutomasherPlugin.TICKS_PER_MILLISECOND % millisecondsBetweenMashes} milliseconds ago), but dialogue waits until the next frame to switch textboxes anyway, so that time is lost.");
                } else
                {
                    SilksongAutomasherPlugin.LogExtraInfo($"Mash input went through on a normal frame ({(currentTime.Ticks - previousFrameTime.Ticks) / (double)SilksongAutomasherPlugin.TICKS_PER_MILLISECOND} milliseconds ago), but dialogue waits until the next frame to switch textboxes anyway, so that time is lost.");
                }
                dialogueBox.AdvanceConversation();
            }
        }

        /// Returns in milliseconds, assumes inputs are all milliseconds.
        /// Mashes that are directly on the validity time do not count.
        /// Negative values imply that no valid mash occurred, a valid mash will happen that amount of time into the future.
        static double GetTimeSinceEarliestValidMash(DateTime currentTime, DateTime mashingStartTime, int millisecondsBetweenMashes, double millisecondsSinceValid)
        {
            if (millisecondsBetweenMashes <= 0)
            {
                return millisecondsSinceValid;
            }
            double millisecondsFromStartToCurrent = (currentTime.Ticks - mashingStartTime.Ticks) / (double)SilksongAutomasherPlugin.TICKS_PER_MILLISECOND;
            double validMashNumber = 1 + Math.Floor((millisecondsFromStartToCurrent - millisecondsSinceValid) / millisecondsBetweenMashes);
            // Case for when the mash was started after the validity point
            if (validMashNumber < 0)
            {
                return millisecondsFromStartToCurrent;
            }
            double timeFromStartToValidMash = millisecondsBetweenMashes * validMashNumber;
            double millisecondsSinceValidMash = millisecondsFromStartToCurrent - timeFromStartToValidMash;
            return millisecondsSinceValidMash;
        }

        internal static void NotifyOfOpening(float timeUntilOpen)
        {
            firstOpenDelayTimer = timeUntilOpen;
        }

        static float EmptyTimeMailBox()
        {
            float result = timeMailBox;
            timeMailBox = 0;
            hasTextSpeedMail = false;
            return result;
        }

        static bool HasTextSpeedMail()
        {
            return hasTextSpeedMail;
        }

        static void PutValueInMailBox(float value)
        {
            timeMailBox = value;
            hasTextSpeedMail = true;
        }

        static void NotifyOfLineEndPause(float time)
        {
            lineEndTimer = time;
        }

        public static IEnumerator RunDialogueOverride(List<DialogueBox.DialogueLine> lines, bool overrideContinue, Action onEnd, int iD)
        {
            DialogueBox box = DialogueBox._instance;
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
            int dialogueTimingID = numDialogueIDs++;
            frameDifferenceCausedByMasherThisText = 0;
            unscaledTimeDifferenceCausedByMasherThisText = 0;
            SilksongAutomasherPlugin.LogInfo($"----------Dialogue starting to run (#{dialogueTimingID})----------");
            dialogueStartTimes.Add(dialogueTimingID, DateTime.Now);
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
                MashHandling.NotifyOfOpening(box.firstOpenDelay);
                SilksongAutomasherPlugin.LogInfo("Prepping for the next textbox.");
                WaitTimer firstOpenDelayTimer = new WaitTimer(box.firstOpenDelay);
                yield return new WaitForSeconds(box.firstOpenDelay);
                firstOpenDelayTimer.Stop();
                nonMashTimeDifference += firstOpenDelayTimer.currentValue;
                if (!box.conversationEnded)
                {
                    box.animator.Play("Open");
                    box.isBoxOpen = true;
                }
            }
            int lineIndex = 0;
            while (lineIndex < lines.Count && !box.conversationEnded)
            {
                if (lineIndex != 0)
                {
                    SilksongAutomasherPlugin.LogInfo("Prepping for the next textbox.");
                }
                DialogueBox.DialogueLine line = lines[lineIndex];
                box.textMesh.text = string.Empty;
                if (DialogueBox.IsSpeakerDifferent(box.currentLine, line))
                {
                    EmptyTimeMailBox();
                    yield return box.StartCoroutine(MashHandling.CloseOverride());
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
                    float timeToWait = box.lineEndPause + nonMashTimeDifference;
                    if (timeToWait < 0)
                    {
                        nonMashTimeDifference += box.lineEndPause;
                        timeToWait = 0;
                        NotifyOfLineEndPause(timeToWait);
                    } else
                    {
                        nonMashTimeDifference = 0;
                        NotifyOfLineEndPause(timeToWait);
                        WaitTimer lineEndNonMashTimer = new WaitTimer(timeToWait);
                        yield return new WaitForSeconds(timeToWait);
                        lineEndNonMashTimer.Stop();
                        nonMashTimeDifference += lineEndNonMashTimer.currentValue;
                    }
                    if (pageIndex < pageCount - 1)
                    {
                        if (instantAdvanceLineWait)
                        {
                            instantAdvanceLineWait = false;
                            MashHandling.LineEndedNoWait(box, false);
                        } else
                        {
                            yield return box.LineEndedWait(false);
                        }
                    }
                    num = pageIndex;
                }
                if (dialogueInstigator)
                {
                    dialogueInstigator.NewLineEnded(line);
                }
                if (instantAdvanceLineWait)
                {
                    MashHandling.LineEndedNoWait(box, DialogueBox.WillShowFullStop(lines, lineIndex, overrideContinue));
                    instantAdvanceLineWait = false;
                } else
                {
                    yield return box.StartCoroutine(box.LineEndedWait(DialogueBox.WillShowFullStop(lines, lineIndex, overrideContinue)));
                }
                line = default(DialogueBox.DialogueLine);
                textInfo = null;
                num = lineIndex;
                lineIndex = num + 1;
            }
            DateTime dialogueEndTime = DateTime.Now;
            SilksongAutomasherPlugin.LogInfo($"----------Dialogue has ended (#{dialogueTimingID})----------");
            TimeSpan timeSpan = new TimeSpan(dialogueEndTime.Ticks - dialogueStartTimes[dialogueTimingID].Ticks);
            dialogueStartTimes.Remove(dialogueTimingID);
            double milliseconds = timeSpan.TotalMilliseconds;
            double seconds = timeSpan.TotalSeconds;
            SilksongAutomasherPlugin.LogInfo($"Dialogue timing (#{dialogueTimingID}): {milliseconds} milliseconds ({seconds} seconds).\n");
            if (frameDifferenceCausedByMasherThisText > 0)
            {
                SilksongAutomasherPlugin.LogInfo($"(#{dialogueTimingID}) Approximately {frameDifferenceCausedByMasherThisText} frame(s) were added in from the automasher fps-independency during this textbox, totalling {unscaledTimeDifferenceCausedByMasherThisText} real-time seconds of time loss (actual time value may vary slightly)");
            } else if (frameDifferenceCausedByMasherThisText < 0)
            {
                SilksongAutomasherPlugin.LogInfo($"(#{dialogueTimingID}) Approximately {-frameDifferenceCausedByMasherThisText} frame(s) were removed due to automasher fps-independency during this textbox, totalling {-unscaledTimeDifferenceCausedByMasherThisText} real-time seconds of time gain (actual time value may vary slightly)");
            } else
            {
                SilksongAutomasherPlugin.LogInfo($"(#{dialogueTimingID}) The automasher's fps-independency does not seem to have affected the number of frames spent in this dialogue (mash timing could still have played a role).");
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
            nonMashTimeDifference = 0;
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
                bool didAffectResultingFrame = false;
                bool hasAppliedCharacterDelta = false;
                if (HasTextSpeedMail())
                {
                    charactersSaved = EmptyTimeMailBox();
                    visibleCharacters += charactersSaved;
                    hasAppliedCharacterDelta = true;
                    if (charactersSaved >= 0)
                    {
                        SilksongAutomasherPlugin.LogExtraInfo($"Applied {charactersSaved} characters, meaning ({charactersSaved / box.fastRevealSpeed}) (scaled) seconds of time gain.");
                    } else
                    {
                        SilksongAutomasherPlugin.LogExtraInfo($"Applied {charactersSaved} characters, meaning ({-charactersSaved / box.fastRevealSpeed}) (scaled) seconds of time loss.");
                    }
                }
                float charactersToApplyFromNonMashing = -nonMashTimeDifference * box.fastRevealSpeed * Time.timeScale;
                visibleCharacters += charactersToApplyFromNonMashing;
                nonMashTimeDifference = 0;
                while (box.textMesh.maxVisibleCharacters < pageInfo.lastCharacterIndex)
                {
                    yield return null;
                    if (HasTextSpeedMail())
                    {
                        charactersSaved = EmptyTimeMailBox();
                        if (hasAppliedCharacterDelta)
                        {
                            SilksongAutomasherPlugin.LogError("Somehow, text speed timesave has been applied multiple times. This is not intended.");
                        }
                        visibleCharacters += charactersSaved;
                        hasAppliedCharacterDelta = true;
                        if (charactersSaved >= 0)
                        {
                            SilksongAutomasherPlugin.LogExtraInfo($"Applied {charactersSaved} characters, meaning ({charactersSaved / box.fastRevealSpeed}) (scaled) seconds of time gain.");
                        } else
                        {
                            SilksongAutomasherPlugin.LogExtraInfo($"Applied {charactersSaved} characters, meaning ({-charactersSaved / box.fastRevealSpeed}) (scaled) seconds of time loss.");
                        }
                    }
                    visibleCharacters += box.currentRevealSpeed * Time.deltaTime;
                    currentDeltaTime = Time.deltaTime;
                    box.textMesh.maxVisibleCharacters = Mathf.RoundToInt(visibleCharacters);
                    if (box.textMesh.maxVisibleCharacters < pageInfo.lastCharacterIndex && charactersSaved < 0 && Mathf.RoundToInt(visibleCharacters - charactersSaved) >= pageInfo.lastCharacterIndex)
                    {
                        SilksongAutomasherPlugin.LogExtraInfo($"The automasher fps-independency on text speed has caused an extra frame.");
                        didAffectResultingFrame = true;
                        frameDifferenceCausedByMasherThisText++;
                        unscaledTimeDifferenceCausedByMasherThisText += Time.deltaTime / Time.timeScale;
                    }
                }
                // Check if the mash timesave actually saved a frame or not
                // If the characters without the save at the end would not have broken the loop, then at least 1 frame was saved
                if (charactersSaved > 0 && Mathf.RoundToInt(visibleCharacters - charactersSaved) < pageInfo.lastCharacterIndex)
                {
                    SilksongAutomasherPlugin.LogExtraInfo($"Automasher saved at least 1 frame due to fps-independency on text speed.");
                    float timeSaved = charactersSaved / box.currentRevealSpeed / Time.timeScale;
                    frameDifferenceCausedByMasherThisText--;
                    unscaledTimeDifferenceCausedByMasherThisText -= timeSaved;
                    didAffectResultingFrame = true;
                } else if (!didAffectResultingFrame)
                {
                    SilksongAutomasherPlugin.LogExtraInfo($"The automashing frame-independency for text speed did not affect the resulting timing in this case.");
                }
                float requiredCharacters = pageInfo.lastCharacterIndex - 0.5f;
                float timeLostFromFpsOnPrintFinish = (visibleCharacters - requiredCharacters) / box.fastRevealSpeed;
                nonMashTimeDifference -= timeLostFromFpsOnPrintFinish;
            }
            box.textMesh.maxVisibleCharacters = int.MaxValue;
            box.isPrintingText = false;
            yield break;
        }

        public static void LineEndedNoWait(DialogueBox dialogueBox, bool isFullStop)
        {
            string animPrefix = isFullStop ? "Stop" : "Arrow";
            if (dialogueBox.stopAnimator)
            {
                dialogueBox.stopAnimator.gameObject.SetActive(true);
                dialogueBox.stopAnimator.Play(animPrefix + " " + (dialogueBox.currentLine.IsPlayer ? "Hornet" : "NPC") + " Up");
            }
            dialogueBox.waitingToAdvance = true;
            dialogueBox.AdvanceConversation();
            Audio.StopConfirmSound.SpawnAndPlayOneShot(Audio.DefaultUIAudioSourcePrefab, dialogueBox.transform.position, null);
            if (dialogueBox.stopAnimator)
            {
                dialogueBox.stopAnimator.Play(animPrefix + " " + (dialogueBox.currentLine.IsPlayer ? "Hornet" : "NPC") + " Down");
            }
        }

        public static IEnumerator CloseOverride()
        {
            DialogueBox box = DialogueBox._instance;
            box.isBoxOpen = false;
            box.animator.Play("Close");
            float timeToWait = box.animator.GetCurrentAnimatorStateInfo(0).length + nonMashTimeDifference * Time.timeScale;
            if (timeToWait < 0)
            {
                nonMashTimeDifference += box.animator.GetCurrentAnimatorStateInfo(0).length;
                timeToWait = 0;
                MashHandling.NotifyOfOpening(timeToWait);
                yield break;
            }
            nonMashTimeDifference = 0;
            MashHandling.NotifyOfOpening(timeToWait);
            WaitTimer closeTimer = new(timeToWait);
            yield return new WaitForSeconds(timeToWait);
            closeTimer.Stop();
            nonMashTimeDifference += closeTimer.currentValue;
            yield break;
        }

        // TODO: clean up this giant mess
        public static IEnumerator RunDialogueOverrideOld(List<DialogueBox.DialogueLine> lines, bool overrideContinue, Action onEnd, int iD)
        {
            DialogueBox box = DialogueBox._instance;
            if (!box.textMesh)
            {
                yield break;
            }
            NPCControlBase dialogueInstigator = box.instigator;
            if (!dialogueInstigator)
            {
                yield break;
            }
            int dialogueTimingID = numDialogueIDs++;
            frameDifferenceCausedByMasherThisText = 0;
            unscaledTimeDifferenceCausedByMasherThisText = 0;
            SilksongAutomasherPlugin.LogInfo($"----------Dialogue starting to run (#{dialogueTimingID})----------");
            dialogueStartTimes.Add(dialogueTimingID, DateTime.Now);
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
                MashHandling.NotifyOfOpening(box.firstOpenDelay);
                SilksongAutomasherPlugin.LogInfo("Prepping for the next textbox.");
                WaitTimer firstOpenDelayTimer = new WaitTimer(box.firstOpenDelay);
                yield return new WaitForSeconds(box.firstOpenDelay);
                firstOpenDelayTimer.Stop();
                nonMashTimeDifference += firstOpenDelayTimer.currentValue;
                if (!box.conversationEnded)
                {
                    box.animator.Play("Open");
                    box.isBoxOpen = true;
                }
            }
            int lineIndex = 0;
            while (lineIndex < lines.Count && !box.conversationEnded)
            {
                if (lineIndex != 0)
                {
                    SilksongAutomasherPlugin.LogInfo("Prepping for the next textbox.");
                }
                DialogueBox.DialogueLine line = lines[lineIndex];
                box.textMesh.text = string.Empty;
                if (DialogueBox.IsSpeakerDifferent(box.currentLine, line))
                {
                    EmptyTimeMailBox();
                    yield return box.StartCoroutine(MashHandling.CloseOverride());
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
                    float timeToWait = box.lineEndPause + nonMashTimeDifference;
                    if (timeToWait < 0)
                    {
                        nonMashTimeDifference += box.lineEndPause;
                        timeToWait = 0;
                        NotifyOfLineEndPause(timeToWait);
                    } else
                    {
                        nonMashTimeDifference = 0;
                        NotifyOfLineEndPause(timeToWait);
                        WaitTimer lineEndNonMashTimer = new WaitTimer(timeToWait);
                        yield return new WaitForSeconds(timeToWait);
                        lineEndNonMashTimer.Stop();
                        nonMashTimeDifference += lineEndNonMashTimer.currentValue;
                    }
                    if (pageIndex < pageCount - 1)
                    {
                        if (instantAdvanceLineWait)
                        {
                            instantAdvanceLineWait = false;
                            MashHandling.LineEndedNoWait(box, false);
                        } else
                        {
                            yield return box.LineEndedWait(false);
                        }
                    }
                    num = pageIndex;
                }
                if (dialogueInstigator)
                {
                    dialogueInstigator.NewLineEnded(line);
                }
                if (instantAdvanceLineWait)
                {
                    MashHandling.LineEndedNoWait(box, DialogueBox.WillShowFullStop(lines, lineIndex, overrideContinue));
                    instantAdvanceLineWait = false;
                } else
                {
                    yield return box.StartCoroutine(box.LineEndedWait(DialogueBox.WillShowFullStop(lines, lineIndex, overrideContinue)));
                }
                line = default(DialogueBox.DialogueLine);
                textInfo = null;
                num = lineIndex;
                lineIndex = num + 1;
            }
            DateTime dialogueEndTime = DateTime.Now;
            SilksongAutomasherPlugin.LogInfo($"----------Dialogue has ended (#{dialogueTimingID})----------");
            TimeSpan timeSpan = new TimeSpan(dialogueEndTime.Ticks - dialogueStartTimes[dialogueTimingID].Ticks);
            dialogueStartTimes.Remove(dialogueTimingID);
            double milliseconds = timeSpan.TotalMilliseconds;
            double seconds = timeSpan.TotalSeconds;
            SilksongAutomasherPlugin.LogInfo($"Dialogue timing (#{dialogueTimingID}): {milliseconds} milliseconds ({seconds} seconds).\n");
            if (frameDifferenceCausedByMasherThisText > 0)
            {
                SilksongAutomasherPlugin.LogInfo($"(#{dialogueTimingID}) Approximately {frameDifferenceCausedByMasherThisText} frame(s) were added in from the automasher fps-independency during this textbox, totalling {unscaledTimeDifferenceCausedByMasherThisText} real-time seconds of time loss (actual time value may vary slightly)");
            } else if (frameDifferenceCausedByMasherThisText < 0)
            {
                SilksongAutomasherPlugin.LogInfo($"(#{dialogueTimingID}) Approximately {-frameDifferenceCausedByMasherThisText} frame(s) were removed due to automasher fps-independency during this textbox, totalling {-unscaledTimeDifferenceCausedByMasherThisText} real-time seconds of time gain (actual time value may vary slightly)");
            } else
            {
                SilksongAutomasherPlugin.LogInfo($"(#{dialogueTimingID}) The automasher's fps-independency does not seem to have affected the number of frames spent in this dialogue (mash timing could still have played a role).");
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
            nonMashTimeDifference = 0;
            yield break;
        }
    }
}
