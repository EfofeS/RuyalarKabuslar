using UnityEngine;
using UnityEngine.Events;

public class BossTrigger : MonoBehaviour
{
    public UnityEvent entered = new();

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<PlayerController>(out _)) entered.Invoke();
    }
}
