using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(BoxCollider2D))]
public class Checkpoint : MonoBehaviour
{
    public UnityEvent activated = new();
    public void LightFlag(SpriteRenderer flag) => flag.color = Color.white;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PlayerController player) && player.respawn
            && player.respawn.SetCheckpoint(this)) activated.Invoke();
    }
}
