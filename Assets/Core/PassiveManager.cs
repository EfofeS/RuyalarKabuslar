using System.Collections.Generic;
using UnityEngine;

public class PassiveManager : MonoBehaviour
{
    public static PassiveManager Instance { get; private set; }
    readonly List<DreamEchoPassiveSO> picks = new();
    public int Count => picks.Count;
    public DreamEchoPassiveSO Latest => Count > 0 ? picks[Count - 1] : null;
    public bool Has(DreamEchoPassiveSO pick) => picks.Contains(pick);
    public void CancelOffer() => first = second = null;
    PlayerController player;
    DreamEchoPassiveSO first, second;
    public event System.Action<DreamEchoPassiveSO, DreamEchoPassiveSO> Offered;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void Bind(PlayerController next)
    {
        if (player == next) return;
        if (player) foreach (var pick in picks) pick.Detach(player);
        player = next;
        if (player) foreach (var pick in picks) pick.Attach(player);
    }

    public void Offer(DreamEchoPassiveSO a, DreamEchoPassiveSO b)
    {
        if (first || !a || !b || a == b) return;
        first = a;
        second = b;
        Offered?.Invoke(a, b);
    }

    public void Choose(int index)
    {
        if (!first || index < 0 || index > 1) return;
        var pick = index == 0 ? first : second;
        first = second = null;
        picks.Add(pick);
        if (player) pick.Attach(player);
    }

    public void RestoreCount(int count)
    {
        while (picks.Count > Mathf.Max(0, count))
        {
            if (player) Latest.Detach(player);
            picks.RemoveAt(picks.Count - 1);
        }
    }

    public float ModifySpeed(float speed)
    {
        foreach (var pick in picks) speed = pick.ModifySpeed(speed);
        return speed;
    }
}
