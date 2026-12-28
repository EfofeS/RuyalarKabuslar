using UnityEngine;

public class DeathPit : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent(out PlayerController player) && player.respawn)
            player.respawn.Respawn();
        else if (other.TryGetComponent(out BaseEnemy enemy))
            enemy.ResetEncounter();
    }
}
