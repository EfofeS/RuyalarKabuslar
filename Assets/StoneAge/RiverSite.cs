using UnityEngine;

public class RiverSite : MonoBehaviour
{
    public enum Kind { Tree, Cave, Fishing, Vine }
    public Kind kind;
    public GameObject marker;
    public StonePatrol[] pack;
    public bool Sealed { get; private set; }
    float nextSpawn;

    public void Restore(bool used)
    {
        if (kind == Kind.Tree) gameObject.SetActive(!used);
        if (kind != Kind.Cave) return;
        nextSpawn = 0;
        Sealed = used;
        marker.SetActive(used);
    }

    public void Use()
    {
        if (kind == Kind.Tree) gameObject.SetActive(false);
        if (kind != Kind.Cave) return;
        Sealed = true;
        marker.SetActive(true);
    }

    void Update()
    {
        if (kind != Kind.Cave || Sealed || Time.time < nextSpawn) return;
        foreach (var enemy in pack)
        {
            if (enemy.gameObject.activeSelf) continue;
            if (Mathf.Abs(enemy.player.transform.position.x - transform.position.x) > 14) continue;
            enemy.ResetEncounter();
            nextSpawn = Time.time + 4;
            break;
        }
    }

    public void DelaySpawn() => nextSpawn = Time.time + 4;
}
