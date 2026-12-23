/// author: AtlasOfSouls
/// © 2026 AtlasOfSouls

using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace SilksongAutomasher;

[BepInAutoPlugin(id: "io.github.atlasofsouls.simpleautomasher")]
public partial class SilksongAutomasherPlugin : BaseUnityPlugin
{
    internal static SilksongAutomasherPlugin instance;
    internal ConfigEntry<bool> isAutomashEnabled;
    internal ConfigEntry<KeyCode> automashToggle;
    ManualLogSource logger;
    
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

        this.isAutomashEnabled = Config.Bind<bool>("Mash Settings", "Enable Automasher", true, "Enables/Disables the automasher.");
        this.automashToggle = Config.Bind<KeyCode>("Mash Settings", "Toggle Automasher", KeyCode.None, "A keybind to toggle the automasher on/off.");

        Harmony harmony = new Harmony(Id);
        harmony.PatchAll();
    }

    private void Update()
    {
        if (Input.GetKeyDown(automashToggle.Value))
        {
            isAutomashEnabled.Value = !isAutomashEnabled.Value;
        }
    }

    // Inspiration from/based on InputHandler.WasSkipButtonPressed
    internal bool IsAutoMashing()
    {
        if (!isAutomashEnabled.Value)
        {
            return false;
        }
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
}
