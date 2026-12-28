using UnityEngine;

public class HitstopService : MonoBehaviour
{
    public float duration = .055f;
    float previous, until;
    bool frozen;

    void OnEnable() => BaseWeapon.Impact += Freeze;

    public void Freeze()
    {
        if (!frozen && Time.timeScale <= 0) return;
        if (!frozen) previous = Time.timeScale;
        until = Time.unscaledTime + duration;
        frozen = true;
        Time.timeScale = 0;
    }

    void Update()
    {
        if (frozen && Time.unscaledTime >= until) Restore();
    }

    public void Restore()
    {
        if (frozen && Time.timeScale == 0) Time.timeScale = previous;
        frozen = false;
    }

    void OnDisable()
    {
        BaseWeapon.Impact -= Freeze;
        Restore();
    }
}
