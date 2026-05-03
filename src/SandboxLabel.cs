using UnityEngine;
using UnityEngine.SceneManagement;

namespace SandboxMode;

/// <summary>
/// IMGUI overlay that draws a "SANDBOX MODE" badge in the top-left whenever the active
/// save is sandbox and the player is in a roam-around scene (HomeScene = the house,
/// CasinoScene = the casino floors). Hidden during loading screens, the lobby cutscene,
/// the lose/win/summary scenes, and any non-sandbox session. Bootstrapped once from
/// Plugin.Awake; survives scene loads via DontDestroyOnLoad.
/// </summary>
internal sealed class SandboxLabel : MonoBehaviour
{
    private static readonly string[] VisibleScenes = { "HomeScene", "CasinoScene" };

    private static SandboxLabel _instance;
    private GUIStyle _style;
    private Texture2D _bgTex;

    public static void Bootstrap()
    {
        if (_instance != null) return;
        var go = new GameObject("SandboxMode.SandboxLabel");
        DontDestroyOnLoad(go);
        _instance = go.AddComponent<SandboxLabel>();
    }

    private void OnGUI()
    {
        if (!SandboxState.IsCurrentSaveSandbox) return;

        var scene = SceneManager.GetActiveScene().name;
        bool show = false;
        for (int i = 0; i < VisibleScenes.Length; i++)
        {
            if (scene == VisibleScenes[i]) { show = true; break; }
        }
        if (!show) return;

        EnsureStyle();

        const float width  = 180f;
        const float height = 30f;
        const float margin = 14f;
        var rect = new Rect(margin, margin, width, height);
        GUI.Box(rect, "SANDBOX MODE", _style);
    }

    private void EnsureStyle()
    {
        if (_style != null) return;

        _bgTex = new Texture2D(1, 1);
        _bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.72f));
        _bgTex.Apply();

        _style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(10, 10, 4, 4),
            normal = { textColor = new Color(1f, 0.78f, 0.2f, 1f), background = _bgTex },
        };
    }
}
