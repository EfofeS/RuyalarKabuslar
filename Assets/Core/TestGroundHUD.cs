using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class TestGroundHUD : MonoBehaviour
{
    public PlayerController player;
    public Texture2D heart, echo;
    public CanvasGroup blink;
    float frameTime = .016f;
    GUIStyle debugStyle;

    void Update() => frameTime = Mathf.Lerp(frameTime, Time.unscaledDeltaTime, .08f);

    static void Draw(Rect rect, Color color, Texture texture = null)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, texture ? texture : Texture2D.whiteTexture);
    }

#if UNITY_EDITOR
    void OnEnable() => SceneView.duringSceneGui += Preview;
    void OnDisable() => SceneView.duringSceneGui -= Preview;

    void Preview(SceneView view)
    {
        if (gameObject.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene()) return;
        Handles.BeginGUI();
        try { DrawHud(view.position.width, view.position.height, 32); }
        finally { Handles.EndGUI(); }
    }
#endif

    void OnGUI() => DrawHud(Screen.width, Screen.height, 0);

    void DrawHud(float width, float height, float top)
    {
        if (!player || height <= 0 || Event.current.type != EventType.Repaint || (blink && blink.alpha > .01f)) return;
        bool live = Application.IsPlaying(player.gameObject);
        var previous = GUI.matrix;
        var tint = GUI.color;
        float scale = Mathf.Clamp(height / 720f, .9f, 3f);
        GUI.matrix = previous * Matrix4x4.TRS(Vector3.up * top, Quaternion.identity, new Vector3(scale, scale, 1));
        var border = new Color(.54f, .71f, .81f);
        var dark = new Color(.04f, .08f, .14f);
        for (int i = 0; i < player.maxHealth; i++)
            Draw(new Rect(28 + i * 36, 26, 30, 27), !live || i < player.Health ? Color.white : Color.gray * .6f, heart);
        Draw(new Rect(29, 63, 140, 14), border);
        Draw(new Rect(31, 65, 136, 10), dark);
        Draw(new Rect(33, 67, 132 * (live ? player.DashCharge : 1), 6), Color.cyan);
        Draw(new Rect(29, 89, 36, 36), border);
        Draw(new Rect(31, 91, 32, 32), dark);
        var pick = live && PassiveManager.Instance ? PassiveManager.Instance.Latest : null;
        Draw(new Rect(33, 93, 28, 28), pick ? Color.cyan : border, pick && pick.icon ? pick.icon : echo);
        if (pick) GUI.Label(new Rect(74, 96, 240, 26), pick.name);
        GUI.color = Color.white;
        debugStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight, fontSize = 14 };
        debugStyle.normal.textColor = Color.white;
        GUI.Label(new Rect(width / scale - 328, 17, 300, 24),
            live ? $"FPS  {1f / frameTime:0}    |    STATE  {player.State}" : "FPS  --    |    STATE  PREVIEW", debugStyle);
        GUI.color = tint;
        GUI.matrix = previous;
    }
}
