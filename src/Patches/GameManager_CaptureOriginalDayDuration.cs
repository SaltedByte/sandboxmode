using HarmonyLib;
using UnityEngine;

namespace SandboxMode.Patches;

/// <summary>
/// Postfix on GameManager.OnAwake: captures the vanilla GameSettings.dayDuration so the
/// SaveManager.LoadGame postfix can swap between sandbox (3600s) and the original value
/// when the player switches between sandbox and non-sandbox saves. We only capture once
/// — subsequent OnAwake calls (e.g., scene reloads) leave the captured value alone.
/// </summary>
[HarmonyPatch(typeof(GameManager), "OnAwake")]
internal static class GameManager_CaptureOriginalDayDuration
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        if (SandboxState.DayDurationCaptured) return;

        var gs = Resources.Load<GameSettings>("GameSettings");
        if (gs == null)
        {
            Plugin.Log.LogWarning("[SandboxMode] GameSettings not found in OnAwake postfix");
            return;
        }

        SandboxState.OriginalDayDuration = gs.dayDuration;
        SandboxState.DayDurationCaptured = true;
        Plugin.Log.LogInfo($"[SandboxMode] captured original dayDuration = {gs.dayDuration}s");
    }
}
