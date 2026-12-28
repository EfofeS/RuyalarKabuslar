using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(CanvasGroup))]
public class HeavyBlinkHook : MonoBehaviour
{
    [Min(.01f)] public float fadeSeconds = .35f;
    public UnityEvent sleepAudio = new(), closed = new(), finished = new();
    CanvasGroup overlay;
    bool busy;

    void Awake()
    {
        overlay = GetComponent<CanvasGroup>();
        overlay.alpha = 0;
        overlay.blocksRaycasts = false;
    }

    public void Play()
    {
        if (!busy) StartCoroutine(Blink());
    }

    IEnumerator Blink()
    {
        busy = true;
        sleepAudio.Invoke();
        yield return Fade(1);
        closed.Invoke();
        yield return Fade(0);
        busy = false;
        finished.Invoke();
    }

    IEnumerator Fade(float target)
    {
        while (overlay.alpha != target)
        {
            overlay.alpha = Mathf.MoveTowards(overlay.alpha, target, Time.unscaledDeltaTime / fadeSeconds);
            yield return null;
        }
    }

    void OnDisable()
    {
        StopAllCoroutines();
        busy = false;
        overlay.alpha = 0;
    }
}
