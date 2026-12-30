using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public sealed class BasaltLift : MonoBehaviour
{
    public VolcanoRun run;
    public float travel, phase;
    Rigidbody2D platform;
    Vector2 start;

    void Awake()
    {
        platform = GetComponent<Rigidbody2D>();
        start = platform.position;
    }

    void FixedUpdate()
    {
        float t = .5f - .5f * Mathf.Cos(run.Clock * (2 * Mathf.PI / 3.6f) + phase);
        platform.MovePosition(start + Vector2.up * (t * travel));
    }
}
