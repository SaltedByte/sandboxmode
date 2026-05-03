using HarmonyLib;

namespace SandboxMode.Patches;

/// <summary>
/// Postfix on SaveManager.LoadGame: re-reads the sandbox marker for the currently-loaded
/// save and applies the matching dayDuration to the shared GameSettings ScriptableObject.
/// LoadGame is server-only, so this only fires on the host — exactly where the gameplay
/// timer logic runs. Clients keep their vanilla local dayDuration; their UI "remaining
/// time" text will read wrong during sandbox rounds, but the day still ends at the right
/// moment because the host enforces it via the synced _timer SyncVar.
/// </summary>
[HarmonyPatch(typeof(SaveManager), nameof(SaveManager.LoadGame))]
internal static class SaveManager_RefreshSandboxState
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        SandboxState.RefreshFromCurrentSave();
    }
}
