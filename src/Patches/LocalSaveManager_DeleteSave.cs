using HarmonyLib;

namespace SandboxMode.Patches;

/// <summary>
/// Postfix on LocalSaveManager.DeleteSave: removes the sandbox marker sidecar file when
/// the save is deleted. Keeps the Saves folder clean and prevents a recreated save with
/// the same name from being misclassified as sandbox.
/// </summary>
[HarmonyPatch(typeof(LocalSaveManager), nameof(LocalSaveManager.DeleteSave))]
internal static class LocalSaveManager_DeleteSave
{
    [HarmonyPostfix]
    private static void Postfix(string saveName)
    {
        SandboxState.DeleteMarker(saveName);
    }
}
