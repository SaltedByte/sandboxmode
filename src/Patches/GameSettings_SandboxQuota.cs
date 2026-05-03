using HarmonyLib;

namespace SandboxMode.Patches;

/// <summary>
/// Prefix on GameSettings.GetQuota: when the current save is sandbox, short-circuits to
/// the configured BetQuota value so day-end ProgressNextQuota doesn't ramp the quota past
/// where bet-scaling feels good. Vanilla saves run the original GetQuota untouched.
/// </summary>
[HarmonyPatch(typeof(GameSettings), nameof(GameSettings.GetQuota))]
internal static class GameSettings_SandboxQuota
{
    [HarmonyPrefix]
    private static bool Prefix(ref long __result)
    {
        if (!SandboxState.IsCurrentSaveSandbox) return true;
        __result = Plugin.BetQuota.Value;
        return false;
    }
}
