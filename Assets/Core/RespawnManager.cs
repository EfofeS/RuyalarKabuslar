using UnityEngine;
using UnityEngine.Events;

public class RespawnManager : MonoBehaviour
{
    public PlayerController player;
    public float deathY = -4;
    public UnityEvent respawned = new();
    public event System.Action CheckpointReached;
    public event System.Action Fell;
    Vector2 spawn, landing;
    Rigidbody2D body;
    int savedHealth;
    readonly ContactPoint2D[] contacts = new ContactPoint2D[12];
    bool trackLandings;
    Checkpoint current;
    Rigidbody2D landingLift;
    Vector2 liftOffset;
    BaseEnemy[] encounters;

    void Awake()
    {
        spawn = landing = player.transform.position;
        body = player.GetComponent<Rigidbody2D>();
        trackLandings = player.GetComponent<RiverSkills>() != null;
        savedHealth = player.maxHealth;
        encounters = FindObjectsByType<BaseEnemy>();
    }

    void FixedUpdate()
    {
        if (body.position.y < deathY)
        {
            Fall();
            return;
        }
        if (!trackLandings) return;
        int count = body.GetContacts(contacts);
        for (int i = 0; i < count; i++)
        {
            var contact = contacts[i];
            if (contact.normal.y < .8f || contact.collider.isTrigger) continue;
            var support = contact.collider.attachedRigidbody;
            if (body.linearVelocity.y > .1f && (!support || body.linearVelocity.y > support.linearVelocity.y + .2f)) continue;
            var bounds = contact.collider.bounds;
            if (bounds.size.x < 1.2f) continue;
            float x = Mathf.Clamp(body.position.x, bounds.min.x + .6f, bounds.max.x - .6f);
            landing = new Vector2(x, bounds.max.y + .8f);
            landingLift = support && support.bodyType == RigidbodyType2D.Kinematic ? support : null;
            if (landingLift) liftOffset = landing - landingLift.position;
            break;
        }
    }

    public void Fall()
    {
        if (!trackLandings || player.Health <= 1)
        {
            Respawn();
            return;
        }
        player.ResetMotion();
        player.RestoreCheckpointHealth(player.Health - 1);
        body.position = landingLift ? landingLift.position + liftOffset : landing;
        Fell?.Invoke();
    }

    public bool SetCheckpoint(Checkpoint point)
    {
        if (current == point) return false;
        landingLift = null;
        current = point;
        spawn = landing = point.transform.position;
        savedHealth = player.Health;
        CheckpointReached?.Invoke();
        return true;
    }

    public void Respawn()
    {
        player.ResetMotion();
        if (trackLandings) player.RestoreCheckpointHealth(savedHealth);
        else player.RestoreHealth();
        landingLift = null;
        landing = spawn;
        body.position = spawn;
        foreach (var enemy in encounters)
            if (enemy && enemy.gameObject.scene == gameObject.scene) enemy.ResetEncounter();
        respawned.Invoke();
    }
}
