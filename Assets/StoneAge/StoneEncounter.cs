using UnityEngine;

public sealed class StoneEncounter : MonoBehaviour
{
    public PlayerController player;
    public Checkpoint entryCheckpoint;
    public GameObject entranceGate, exitGate;
    public StonePatrol[] defenders;
    public float entrance;
    public RiverCroc croc;
    public int Wave { get; private set; } = 1;
    public bool Complete { get; private set; }
    public bool Active { get; private set; }
    public int Remaining { get; private set; }

    bool savedComplete;
    Rigidbody2D playerBody;

    void Awake()
    {
        playerBody = player.GetComponent<Rigidbody2D>();
        player.respawn.CheckpointReached += () => savedComplete = Complete;
        Remaining = 2;
        croc.died.AddListener(DefenderDefeated);
        foreach (var enemy in defenders) enemy.died.AddListener(DefenderDefeated);
        player.respawn.respawned.AddListener(UnlockEntranceAfterRespawn);
    }

    void FixedUpdate()
    {
        if (Complete || Active) return;
        // The interpolated transform can still be inside the arena just after a respawn.
        float x = playerBody.position.x;
        if (x < entrance || x >= exitGate.transform.position.x) return;
        player.respawn.SetCheckpoint(entryCheckpoint);
        Active = true;
        entranceGate.SetActive(true);
    }

    void DefenderDefeated()
    {
        if (!Active || Complete || --Remaining > 0) return;
        if (Wave < 3)
        {
            Wave++;
            Remaining = Wave == 2 ? 2 : 3;
            return;
        }
        Complete = true;
        Active = false;
        entranceGate.SetActive(false);
        exitGate.SetActive(false);
    }

    void UnlockEntranceAfterRespawn()
    {
        Active = false;
        entranceGate.SetActive(false);
        Complete = savedComplete;
        exitGate.SetActive(!Complete);
        if (Complete)
        {
            croc.gameObject.SetActive(false);
            foreach (var enemy in defenders)
            {
                enemy.gameObject.SetActive(false);
            }
            return;
        }
        Wave = 1;
        Remaining = 2;
    }
}
