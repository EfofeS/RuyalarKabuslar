using System.Collections.Generic;
using UnityEngine;

public class BasicMeleeWeapon : BaseWeapon
{
    public int damage = 1;
    public Vector2 size = new(1.6f, 1.3f), knockback = new(4, 3);
    public float reach = 1, cooldown = .25f;
    public PixelFade slashPrefab;
    public LayerMask targets = ~0;
    readonly List<Collider2D> hits = new();
    readonly HashSet<IDamageable> victims = new();
    float ready;

    public override void Attack(int facing)
    {
        if (Time.time < ready) return;
        ready = Time.time + cooldown;
        if (slashPrefab)
        {
            var arc = Instantiate(slashPrefab, transform);
            arc.transform.localPosition = Vector3.right * (reach * facing);
            arc.transform.localScale = new Vector3(facing, 1, 1);
        }
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(targets);
        var center = (Vector2)transform.position + Vector2.right * (reach * facing);
        Physics2D.OverlapBox(center, size, 0, filter, hits);
        victims.Clear();
        var owner = GetComponentInParent<Rigidbody2D>();
        foreach (var hit in hits)
        {
            if (owner && hit.attachedRigidbody == owner) continue;
            var target = hit.GetComponentInParent<IDamageable>();
            if (target == null || !victims.Add(target)) continue;
            target.TakeDamage(damage, new Vector2(facing * knockback.x, knockback.y));
        }
        if (victims.Count > 0) ReportImpact();
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(transform.position + Vector3.right * reach, size);
    }
}
