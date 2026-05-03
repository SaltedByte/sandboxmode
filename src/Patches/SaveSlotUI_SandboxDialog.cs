using System;
using Extensions;
using HarmonyLib;
using UnityEngine;

namespace SandboxMode.Patches;

/// <summary>
/// Prefix on SaveSlotUI.OnSlotClicked: when the user clicks an empty save slot, intercept
/// and show a Sandbox / Normal choice via the existing ConfirmationDialogManager (the
/// same dialog system the game uses for delete-confirmation). Both choices end up calling
/// LocalSaveManager.CreateNewSave; the sandbox path also sets SandboxState.NextSaveIsSandbox
/// so the CreateNewSave postfix knows to write the marker and rewrite the save JSON.
///
/// Non-empty (existing) slot clicks fall through to the original method untouched.
/// </summary>
[HarmonyPatch(typeof(SaveSlotUI), "OnSlotClicked")]
internal static class SaveSlotUI_SandboxDialog
{
    private const string DialogMessage = "What kind of save?";

    [HarmonyPrefix]
    private static bool Prefix(SaveSlotUI __instance, ref bool ___isEmpty)
    {
        if (!___isEmpty) return true; // existing slot — let the original handle "select"

        var manager = MonoSingleton<LocalSaveManager>.Instance;
        if (manager == null)
        {
            Plugin.Log.LogWarning("[SandboxMode] LocalSaveManager.Instance null — falling back to vanilla create flow");
            return true;
        }

        var saveName = $"Save_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
        var dialog = MonoSingleton<ConfirmationDialogManager>.Instance;

        if (dialog == null)
        {
            Plugin.Log.LogWarning("[SandboxMode] ConfirmationDialogManager.Instance null — creating normal save without prompt");
            CreateAndSelect(__instance, manager, saveName, sandbox: false);
            return false;
        }

        var slotRef = __instance;
        dialog.ShowConfirmation(
            DialogMessage,
            delegate { CreateAndSelect(slotRef, manager, saveName, sandbox: false); }, // confirm = Normal
            delegate { CreateAndSelect(slotRef, manager, saveName, sandbox: true);  }, // cancel  = Sandbox
            "Normal",
            "Sandbox");

        return false; // we've taken over the click
    }

    private static void CreateAndSelect(SaveSlotUI slot, LocalSaveManager manager, string saveName, bool sandbox)
    {
        try
        {
            SandboxState.NextSaveIsSandbox = sandbox;
            manager.CreateNewSave(saveName);
            slot.OnSlotSelected?.Invoke(saveName);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[SandboxMode] CreateAndSelect failed for '{saveName}' (sandbox={sandbox}): {ex}");
            SandboxState.NextSaveIsSandbox = false;
        }
    }
}
