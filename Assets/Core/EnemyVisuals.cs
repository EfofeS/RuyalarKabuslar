using UnityEngine;

public class EnemyVisuals : MonoBehaviour
{
    public SpriteRenderer visual;
    public Sprite white, flash;
    public Transform fill;
    Sprite idle;
    BaseEnemy enemy;
    float until;

    void Awake()
    {
        enemy = GetComponent<BaseEnemy>();
        idle = visual.sprite;
    }

    void OnEnable() => enemy.Damaged += Hit;
    void OnDisable() => enemy.Damaged -= Hit;

    void LateUpdate()
    {
        visual.sprite = Time.unscaledTime < until ? flash : idle;
        float ratio = (float)enemy.Health / enemy.maxHealth;
        fill.localScale = new Vector3(ratio, .08f, 1);
        fill.localPosition = new Vector3((ratio - 1) * .5f, .99f, 0);
    }

    void Hit(int amount)
    {
        until = Time.unscaledTime + .13f;
        for (int i = 0; i < 10; i++)
        {
            var spark = new GameObject("Spark").AddComponent<SpriteRenderer>();
            spark.sprite = white;
            spark.color = i % 2 == 0 ? Color.white : new Color(1, .65f, .18f);
            spark.sortingOrder = 12;
            spark.transform.position = transform.position;
            spark.transform.rotation = Quaternion.Euler(0, 0, i * 36 + 12);
            spark.transform.localScale = new Vector3(.19f, .06f, 1);
            spark.gameObject.AddComponent<PixelFade>().velocity = spark.transform.right * Random.Range(4f, 10f);
        }
        var label = new GameObject("Damage").AddComponent<TextMesh>();
        label.transform.position = transform.position + Vector3.up * 1.35f;
        label.anchor = TextAnchor.MiddleCenter;
        label.fontSize = 48;
        label.characterSize = .09f;
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var mesh = label.GetComponent<MeshRenderer>();
        mesh.sharedMaterial = label.font.material;
        mesh.sortingOrder = 15;
        label.text = "-" + amount;
        var fade = label.gameObject.AddComponent<PixelFade>();
        fade.velocity = Vector3.up * 1.5f;
        fade.lifetime = .57f;
    }
}
