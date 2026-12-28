using UnityEngine;
using UnityEngine.Events;

public class CameraShakeHook : MonoBehaviour
{
    public UnityEvent shake = new();
    public PlayerController player;
    public float strength = .14f, duration = .13f;
    float remaining;
    Vector3 offset;

    void OnEnable()
    {
        BaseWeapon.Impact += Request;
        if (player) player.Dashed += Request;
    }

    void OnDisable()
    {
        BaseWeapon.Impact -= Request;
        if (player) player.Dashed -= Request;
        transform.localPosition -= offset;
        offset = Vector3.zero;
        remaining = 0;
    }

    public void Request()
    {
        remaining = duration;
        shake.Invoke();
    }

    void LateUpdate()
    {
        transform.localPosition -= offset;
        offset = remaining > 0 ? (Vector3)Random.insideUnitCircle * (strength * remaining / duration) : Vector3.zero;
        transform.localPosition += offset;
        remaining = Mathf.Max(0, remaining - Time.unscaledDeltaTime);
    }
}
