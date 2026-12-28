using UnityEngine;

public class PixelFade : MonoBehaviour
{
    public float lifetime = .16f;
    public Vector3 velocity;
    SpriteRenderer visual;
    Color start;
    float age;

    void Start()
    {
        visual = GetComponent<SpriteRenderer>();
        if (visual) start = visual.color;
    }

    void Update()
    {
        age += Time.deltaTime;
        transform.position += velocity * Time.deltaTime;
        if (visual) visual.color = start * new Color(1, 1, 1, Mathf.Clamp01(1 - age / lifetime));
        if (age >= lifetime) Destroy(gameObject);
    }
}
