/// author: AtlasOfSouls
/// © 2026 AtlasOfSouls
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace SilksongAutomasher;

[BepInAutoPlugin(id: "io.github.atlasofsouls.silksongautomasher")]
public partial class SilksongAutomasherPlugin : BaseUnityPlugin
{
    internal static SilksongAutomasherPlugin instance;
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

        LogInfo($"Plugin {Name} ({Id}) has loaded!");

        Harmony harmony = new Harmony(Id);
        harmony.PatchAll();
    }

    internal static void LogInfo(string infoToLog)
    {
        instance.logger.LogInfo(infoToLog);
    }
}
