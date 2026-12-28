using UnityEngine;

public class HeroVisuals : MonoBehaviour
{
    public SpriteRenderer visual;
    PlayerController player;
    Vector3 normal;
    float stretch, next;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        normal = visual.transform.localScale;
    }

    void OnEnable()
    {
        player.Jumped += Jump;
        player.Landed += Land;
    }

    void OnDisable()
    {
        player.Jumped -= Jump;
        player.Landed -= Land;
    }

    void Jump() => stretch = .24f;
    void Land() => stretch = -.23f;

    void LateUpdate()
    {
        visual.flipX = player.Facing < 0;
        visual.color = player.Flashing && Mathf.Repeat(Time.time, .14f) < .08f
            ? new Color(1, .18f, .25f, .55f) : Color.white;
        visual.transform.localScale = Vector3.Scale(normal, new Vector3(1 - stretch, 1 + stretch, 1));
        visual.transform.localPosition = Vector3.up * (.75f * stretch);
        stretch = Mathf.MoveTowards(stretch, 0, Time.deltaTime * 1.9f);
        if (!player.Dashing || Time.time < next) return;
        next = Time.time + .028f;
        var ghost = Instantiate(visual, visual.transform.position, Quaternion.identity);
        ghost.sortingOrder--;
        ghost.color = new Color(.2f, 1, 1, .62f);
        ghost.gameObject.AddComponent<PixelFade>().lifetime = .22f;
    }
}
