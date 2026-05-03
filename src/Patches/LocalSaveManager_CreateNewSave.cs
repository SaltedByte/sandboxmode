using System;
using System.IO;
using HarmonyLib;
using UnityEngine;

namespace SandboxMode.Patches;

/// <summary>
/// Postfix on LocalSaveManager.CreateNewSave: if the empty-slot dialog set
/// SandboxState.NextSaveIsSandbox before this call, write a sidecar marker file and
/// rewrite the freshly-created save JSON with sandbox values (1T money, BetQuota, top
/// floor, no further floor progression). Refreshes "SelectedSaveData" PlayerPref so the
/// host's SaveManager picks up the rewritten values on the upcoming load.
/// </summary>
[HarmonyPatch(typeof(LocalSaveManager), nameof(LocalSaveManager.CreateNewSave))]
internal static class LocalSaveManager_CreateNewSave
{
    [HarmonyPostfix]
    private static void Postfix(string saveName)
    {
        // Always consume the flag, even if the early-out branches fire below — otherwise
        // a stale flag could leak into the next CreateNewSave call.
        var isSandbox = SandboxState.NextSaveIsSandbox;
        SandboxState.NextSaveIsSandbox = false;

        if (!isSandbox) return;
        if (string.IsNullOrEmpty(saveName)) return;

        try
        {
            var savesDir = Path.Combine(Application.persistentDataPath, "Saves");
            var path = Path.Combine(savesDir, saveName + ".json");
            if (!File.Exists(path))
            {
                Plugin.Log.LogWarning($"[SandboxMode] expected save file missing after CreateNewSave: {path}");
                return;
            }

            var saveData = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (saveData == null)
            {
                Plugin.Log.LogWarning($"[SandboxMode] failed to deserialize save file: {path}");
                return;
            }

            var gs = Resources.Load<GameSettings>("GameSettings");
            int topFloor = (gs != null && gs.floorData != null && gs.floorData.Count > 0)
                ? gs.floorData.Count - 1
                : 4;

            saveData.money = Plugin.StartingMoney;
            saveData.currentQuota = Plugin.BetQuota.Value;
            saveData.currentFloor = topFloor;
            saveData.requiredQuotaToNextFloor = long.MaxValue;
            saveData.successfulQuota = 0;

            File.WriteAllText(path, JsonUtility.ToJson(saveData, prettyPrint: true));
            PlayerPrefs.SetString("SelectedSaveData", JsonUtility.ToJson(saveData));
            PlayerPrefs.Save();

            SandboxState.WriteMarker(saveName);
            Plugin.Log.LogInfo($"[SandboxMode] save '{saveName}' marked sandbox — money={saveData.money}, quota={saveData.currentQuota}, floor={saveData.currentFloor}");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogError($"[SandboxMode] failed to apply sandbox values to '{saveName}': {ex}");
        }
    }
}
