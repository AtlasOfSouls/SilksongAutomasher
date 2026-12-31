/// author: AtlasOfSouls
/// © 2026 AtlasOfSouls
using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine.Events;

namespace SilksongAutomasher;

[BepInAutoPlugin(id: "io.github.atlasofsouls.silksongautomasher")]
public partial class SilksongAutomasherPlugin : BaseUnityPlugin
{
    internal const int TICKS_PER_MILLISECOND = 10000;
    internal const int MILLISECONDS_PER_SECOND = 1000;
    const int DEFAULT_TIME_BETWEEN_MASHES = 10;  // In milliseconds
    internal UnityEvent onUpdate = new();
    internal static SilksongAutomasherPlugin instance;
    internal ConfigEntry<int> millisecondsBetweenMashes;
    internal ConfigEntry<bool> extraLogInformation;
    internal ConfigEntry<MashMode> automasherMode;
    ManualLogSource logger;
    bool mashActive = false;
    DateTime mashingStartTime;
    DateTime previousFrameTime;
    
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            this.logger = Logger;
        } else
        {
            return;
        }

        this.millisecondsBetweenMashes = Config.Bind<int>("Mash Settings", "Mashing Delay", DEFAULT_TIME_BETWEEN_MASHES, "The amount of time to simulate between button mashes. Values of 0 or lower are assumed to be infinitely fast.");
        this.extraLogInformation = Config.Bind<bool>("Logging Settings", "Extra Log Information", true, "When true, some extra information regarding mash timing will be printed to the BepInEx log.");
        this.automasherMode = Config.Bind<MashMode>("Mash Settings", "Mash Mode", MashMode.Enabled, "The mash mode to use. See the READme for details.");

        Harmony harmony = new Harmony(Id);
        harmony.PatchAll();
    }

    private void Update()
    {
        onUpdate.Invoke();
        MashHandling.Update();
        
        DateTime currentFrameTime = DateTime.Now;
        // Handles things related to whether a mash occurred this frame
        if (mashActive)
        {
            if (!IsMashButtonHeld())
            {
                StopAutoMashing();
            } else
            {
                AutoMashingUpdate(currentFrameTime);
            }
        } else if (IsMashButtonHeld())
        {
            StartAutoMashing();
        }

        previousFrameTime = currentFrameTime;
    }

    private void StartAutoMashing()
    {
        mashingStartTime = DateTime.Now;
        mashActive = true;
    }

    private void StopAutoMashing()
    {
        mashingStartTime = default;
        mashActive = false;
    }

    private void AutoMashingUpdate(DateTime currentTime)
    {
        if (mashActive && automasherMode.Value == MashMode.Enabled)
        {
            // Figure out if a mash happened this frame
            double millisecondsFromStartToPreviousFrame = (previousFrameTime.Ticks - mashingStartTime.Ticks) / (double)TICKS_PER_MILLISECOND;
            double millisecondsFromStartToCurrent = (currentTime.Ticks - mashingStartTime.Ticks) / (double)TICKS_PER_MILLISECOND;

            double timeBetweenPreviousFrameToNextMash;
            if (millisecondsBetweenMashes.Value <= 0)
            {
                timeBetweenPreviousFrameToNextMash = 0;
            } else
            {
                timeBetweenPreviousFrameToNextMash = millisecondsBetweenMashes.Value - millisecondsFromStartToPreviousFrame % millisecondsBetweenMashes.Value;
            }
            if (millisecondsFromStartToCurrent >= millisecondsFromStartToPreviousFrame + timeBetweenPreviousFrameToNextMash)
            {
                MashHandling.HandleMash(previousFrameTime, currentTime, mashingStartTime, millisecondsBetweenMashes.Value);
            }
        }
    }

    // Inspiration from InputHandler.WasSkipButtonPressed
    internal bool IsMashButtonHeld()
    {
        try
        {
            InputHandler inputHandler = ManagerSingleton<InputHandler>.Instance;
            HeroActions heroActions = inputHandler.inputActions;
            return Platform.Current.GetMenuAction(heroActions, false, true) != Platform.MenuActions.None
                || heroActions.Pause.IsPressed
                || InventoryPaneInput.IsInventoryButtonPressed(heroActions) 
                || heroActions.OpenInventory.IsPressed
                || heroActions.OpenInventoryMap.IsPressed
                || heroActions.OpenInventoryJournal.IsPressed
                || heroActions.OpenInventoryTools.IsPressed
                || heroActions.OpenInventoryQuests.IsPressed
                || heroActions.QuickCast.IsPressed
                || heroActions.SuperDash.IsPressed 
                || heroActions.Dash.IsPressed 
                || heroActions.QuickMap.IsPressed;
        } catch (Exception)
        {
            return false;
        }
    }

    internal static void LogInfo(string infoToLog)
    {
        instance.logger.LogInfo(infoToLog);
    }

    internal static void LogError(string errorToLog)
    {
        instance.logger.LogError(errorToLog);
    }

    internal static void LogExtraInfo(string infoToLog)
    {
        if (SilksongAutomasherPlugin.instance.extraLogInformation.Value)
        {
            LogInfo(infoToLog);
        }
    }

    internal enum MashMode
    {
        Disabled,
        PerfectHumanMash,
        Enabled
    }
}
