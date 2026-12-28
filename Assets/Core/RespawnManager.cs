using UnityEngine;
using UnityEngine.Events;

public class RespawnManager : MonoBehaviour
{
    public PlayerController player;
    public float deathY = -4;
    public UnityEvent respawned = new();
    Vector2 spawn;
    Checkpoint current;
    BaseEnemy[] encounters;

    void Awake()
    {
        spawn = player.transform.position;
        encounters = FindObjectsByType<BaseEnemy>();
    }

    void FixedUpdate()
    {
        if (player.transform.position.y < deathY) Respawn();
    }

    public bool SetCheckpoint(Checkpoint point)
    {
        if (current == point) return false;
        current = point;
        spawn = point.transform.position;
        return true;
    }

    public void Respawn()
    {
        player.ResetMotion();
        player.RestoreHealth();
        player.GetComponent<Rigidbody2D>().position = spawn;
        foreach (var enemy in encounters)
            if (enemy && enemy.gameObject.scene == gameObject.scene) enemy.ResetEncounter();
        respawned.Invoke();
    }
}
