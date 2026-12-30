using UnityEngine;

public sealed class StoneShot : MonoBehaviour
{
    Vector2 velocity;
    bool hostile;
    float lifetime = 2.5f;
    Transform owner;
    StoneSling source;
    BaseEnemy target;
    bool dropped;
    Vector3 offset;

    void Drop()
    {
        target = null;
        dropped = true;
        foreach (var floor in Physics2D.RaycastAll(transform.position, Vector2.down, 20))
        {
            if (floor.collider.isTrigger || floor.transform.IsChildOf(owner) || floor.collider.GetComponentInParent<BaseEnemy>()) continue;
            transform.position = new Vector3(floor.point.x, floor.point.y + .52f, -1.5f);
            break;
        }
        transform.rotation = Quaternion.Euler(0, 0, 55);
    }

    public static void Launch(Transform owner, Vector2 position, Vector2 velocity, Material material, bool hostile, StoneSling source = null)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = hostile ? "Enemy projectile" : "Spear";
        Destroy(cube.GetComponent<Collider>());
        cube.layer = LayerMask.NameToLayer("Ignore Raycast");
        cube.transform.position = new Vector3(position.x, position.y, -1.5f);
        cube.transform.localScale = Vector3.one * (hostile ? .38f : .22f);
        cube.GetComponent<MeshRenderer>().sharedMaterial = material;
        var shot = cube.AddComponent<StoneShot>();
        shot.owner = owner;
        shot.source = source;
        if (!hostile)
        {
            cube.transform.localScale = new Vector3(1.12f, .08f, .09f);
            cube.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(velocity.y, velocity.x) * Mathf.Rad2Deg);
            var tip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(tip.GetComponent<Collider>());
            tip.transform.localScale = new Vector3(.23f, .17f, .1f);
            tip.transform.rotation = cube.transform.rotation;
            tip.transform.position = cube.transform.position + cube.transform.right * .52f;
            tip.transform.SetParent(cube.transform, true);
            tip.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
        shot.velocity = velocity;
        shot.hostile = hostile;
    }

    void FixedUpdate()
    {
        if (target)
        {
            if (target.Health == 0) Drop();
            else if (!target.isActiveAndEnabled) Destroy(gameObject);
            else transform.position = target.transform.position + offset;
            return;
        }
        if (dropped)
        {
            if (source && Vector2.Distance(owner.position, transform.position) < 1.65f && source.Collect())
                Destroy(gameObject);
            return;
        }
        float step = Time.fixedDeltaTime;
        var direction = velocity.normalized;
        float distance = velocity.magnitude * step;
        foreach (var hit in Physics2D.RaycastAll(transform.position, direction, distance, ~0))
        {
            if (hit.transform.IsChildOf(owner)) continue;
            if (hit.collider.TryGetComponent(out PlayerController player))
            {
                if (!hostile) continue;
                player.TakeDamage(1, direction * 4 + Vector2.up * 4);
            }
            else if (hit.collider.GetComponentInParent<BaseEnemy>() is BaseEnemy enemy)
            {
                if (hostile || !enemy.isActiveAndEnabled) continue;
                int hp = enemy.Health;
                enemy.TakeDamage(1, direction);
                if (source && enemy.Health < hp)
                {
                    transform.position = new Vector3(hit.point.x, hit.point.y, -1.5f);
                    target = enemy;
                    offset = transform.position - enemy.transform.position;
                    if (enemy.Health == 0) Drop();
                    return;
                }
            }
            else if (hit.collider.isTrigger) continue;
            Destroy(gameObject);
            return;
        }
        transform.position += (Vector3)(velocity * step);
        lifetime -= step;
        if (lifetime <= 0) Destroy(gameObject);
    }

    public static void ClearHostile()
    {
        foreach (var shot in FindObjectsByType<StoneShot>()) if (shot.hostile) Destroy(shot.gameObject);
    }

    public static void Clear()
    {
        foreach (var shot in FindObjectsByType<StoneShot>()) Destroy(shot.gameObject);
    }
}
