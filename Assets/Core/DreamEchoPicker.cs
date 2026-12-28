using UnityEngine;
using UnityEngine.InputSystem;

public class DreamEchoPicker : MonoBehaviour
{
    public DreamEchoPassiveSO first, second;
    public HeavyBlinkHook blink;
    public HitstopService hitstop;
    bool open;
    float previous;
    int openedFrame;
    PassiveManager manager;

    public void Show()
    {
        manager = PassiveManager.Instance;
        if (open || !manager || manager.Has(first) || manager.Has(second)) return;
        manager.Offered += Display;
        manager.Offer(first, second);
        manager.Offered -= Display;
    }

    void Display(DreamEchoPassiveSO a, DreamEchoPassiveSO b)
    {
        hitstop.Restore();
        previous = Time.timeScale;
        Time.timeScale = 0;
        openedFrame = Time.frameCount;
        open = true;
    }

    void LateUpdate()
    {
        if (!open || Time.frameCount == openedFrame) return;
        var keys = Keyboard.current;
        if (keys != null && keys.digit1Key.wasPressedThisFrame) Choose(0);
        else if (keys != null && keys.digit2Key.wasPressedThisFrame) Choose(1);
    }

    void Choose(int index)
    {
        manager.Choose(index);
        Close();
        blink.Play();
    }

    public void Close()
    {
        if (!open) return;
        if (manager) manager.CancelOffer();
        open = false;
        Time.timeScale = previous;
    }

    void OnDisable() => Close();

    void OnGUI()
    {
        if (!open) return;
        GUI.depth = -10;
        GUI.color = new Color(.03f, .05f, .12f, .9f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
        float x = Screen.width * .5f, y = Screen.height * .5f;
        float w = Mathf.Min(235, x - 15);
        var title = new GUIStyle(GUI.skin.label) { fontSize = 23, alignment = TextAnchor.MiddleCenter };
        title.normal.textColor = Color.cyan;
        GUI.Label(new Rect(x - 160, y - 112, 320, 45), "Choose a Dream Echo", title);
        var card = new GUIStyle(GUI.skin.button) { fontSize = 16, wordWrap = true };
        if (GUI.Button(new Rect(x - w - 5, y - 40, w, 110), $"[1]  {first.name}\n\n{first.description}", card)) Choose(0);
        else if (GUI.Button(new Rect(x + 5, y - 40, w, 110), $"[2]  {second.name}\n\n{second.description}", card)) Choose(1);
    }
}
