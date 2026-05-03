using System;
using System.IO;
using UnityEngine;

namespace SandboxMode;

/// <summary>
/// Tracks whether the host's current save is a sandbox save and manages the GameSettings
/// dayDuration override. Sandbox saves are marked via a sidecar `<saveName>.sandbox` file
/// next to the save JSON in `Application.persistentDataPath/Saves`. Vanilla doesn't read
/// or care about the sidecar; deleting the marker cleanly downgrades a save to normal.
///
/// All state is host-side. Non-host clients see the synced `_timer` SyncVar correctly,
/// but their local `_gs.dayDuration` stays at the vanilla value, so the timer-text
/// "remaining" calc on their UI will be wrong during sandbox rounds. The day still ends
/// at the correct moment because the host enforces it.
/// </summary>
internal static class SandboxState
{
    private const string MarkerExtension = ".sandbox";

    /// <summary>Set by the empty-slot dialog before CreateNewSave; consumed by the postfix.</summary>
    public static bool NextSaveIsSandbox;

    /// <summary>True when the currently-loaded save has a sandbox marker file.</summary>
    public static bool IsCurrentSaveSandbox;

    public static float OriginalDayDuration;
    public static bool  DayDurationCaptured;

    private static string SavesDirectory => Path.Combine(Application.persistentDataPath, "Saves");

    public static string MarkerPath(string saveName) =>
        Path.Combine(SavesDirectory, saveName + MarkerExtension);

    public static bool IsMarked(string saveName)
    {
        if (string.IsNullOrEmpty(saveName)) return false;
        try { return File.Exists(MarkerPath(saveName)); }
        catch { return false; }
    }

    public static void WriteMarker(string saveName)
    {
        if (string.IsNullOrEmpty(saveName)) return;
        try
        {
            Directory.CreateDirectory(SavesDirectory);
            File.WriteAllText(MarkerPath(saveName), "sandbox");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[SandboxMode] failed to write sandbox marker for '{saveName}': {ex.Message}");
        }
    }

    public static void DeleteMarker(string saveName)
    {
        if (string.IsNullOrEmpty(saveName)) return;
        try
        {
            var path = MarkerPath(saveName);
            if (File.Exists(path)) File.Delete(path);
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[SandboxMode] failed to delete sandbox marker for '{saveName}': {ex.Message}");
        }
    }

    /// <summary>
    /// Re-reads the sandbox marker for the currently-selected save (from PlayerPrefs) and
    /// applies the appropriate dayDuration to the shared GameSettings ScriptableObject.
    /// Called from SaveManager.LoadGame postfix on the host.
    /// </summary>
    public static void RefreshFromCurrentSave()
    {
        var selected = PlayerPrefs.GetString("SelectedSaveName", "");
        IsCurrentSaveSandbox = IsMarked(selected);

        var gs = Resources.Load<GameSettings>("GameSettings");
        if (gs == null)
        {
            Plugin.Log.LogWarning("[SandboxMode] GameSettings not found — cannot adjust dayDuration");
            return;
        }

        if (!DayDurationCaptured)
        {
            OriginalDayDuration = gs.dayDuration;
            DayDurationCaptured = true;
        }

        var target = IsCurrentSaveSandbox ? Plugin.SandboxDayDuration : OriginalDayDuration;
        if (!Mathf.Approximately(gs.dayDuration, target))
        {
            Plugin.Log.LogInfo($"[SandboxMode] save '{selected}' sandbox={IsCurrentSaveSandbox} → dayDuration {gs.dayDuration}s → {target}s");
            gs.dayDuration = target;
        }
    }
}
