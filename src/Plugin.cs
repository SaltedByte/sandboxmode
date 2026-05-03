using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using SandboxMode.Patches;

namespace SandboxMode;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class Plugin : BaseUnityPlugin
{
    public const string PluginGuid    = "com.saltedbyte.sandboxmode";
    public const string PluginName    = "SandboxMode";
    public const string PluginVersion = "0.3.0";

    public const long  StartingMoney      = 1_000_000_000_000L;
    public const float SandboxDayDuration = 3600f;

    internal static ManualLogSource Log = null!;

    internal static ConfigEntry<long> BetQuota = null!;

    private static readonly Type[] PatchClasses =
    {
        typeof(GameManager_CaptureOriginalDayDuration),
        typeof(GameSettings_SandboxQuota),
        typeof(LocalSaveManager_CreateNewSave),
        typeof(LocalSaveManager_DeleteSave),
        typeof(SaveManager_RefreshSandboxState),
        typeof(SaveSlotUI_SandboxDialog),
    };

    private void Awake()
    {
        Log = Logger;
        BindConfig();

        Log.LogInfo($"{PluginName} v{PluginVersion} loaded.");

        SandboxLabel.Bootstrap();

        var harmony = new Harmony(PluginGuid);
        int applied = 0;
        foreach (var type in PatchClasses)
        {
            try
            {
                harmony.CreateClassProcessor(type).Patch();
                Log.LogInfo($"  ✔ patched {type.Name}");
                applied++;
            }
            catch (Exception ex)
            {
                Log.LogError($"  ✘ FAILED to patch {type.Name}: {ex}");
            }
        }
        Log.LogInfo($"Harmony patches applied: {applied}/{PatchClasses.Length}");
    }

    private void BindConfig()
    {
        BetQuota = Config.Bind(
            "Sandbox", "BetQuota", 5000L,
            "Effective `currentQuota` value used by MinBet/MaxBet formulas when a sandbox save is loaded. " +
            "Pinned across days (GameSettings.GetQuota always returns this in sandbox). " +
            "Higher = larger casino-game bet ranges. Tune to taste; 5000 is a starting guess for late-game stakes.");
    }
}
