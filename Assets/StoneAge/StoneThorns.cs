using UnityEngine;

public sealed class StoneThorns : MonoBehaviour
{
    void OnTriggerStay2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PlayerController player)) return;
        float direction = player.transform.position.x < transform.position.x ? -1 : 1;
        player.TakeDamage(1, new Vector2(direction * 4, 6));
    }
}
