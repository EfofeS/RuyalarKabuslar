using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Rigidbody2D))]
public abstract class BaseEnemy : MonoBehaviour, IDamageable
{
    [Min(1)] public int maxHealth = 5;
    public UnityEvent died = new();
    public event System.Action<int> Damaged;
    public int Health { get; private set; }
    Vector3 spawn;

    protected virtual void Awake() => spawn = transform.position;

    public virtual void ResetEncounter()
    {
        gameObject.SetActive(true);
        var body = GetComponent<Rigidbody2D>();
        body.position = spawn;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0;
        Health = maxHealth;
    }

    protected virtual void OnEnable() => Health = maxHealth;

    public virtual void TakeDamage(int damage, Vector2 impulse)
    {
        if (Health <= 0 || damage <= 0) return;
        damage = Mathf.Min(Health, damage);
        Health -= damage;
        Damaged?.Invoke(damage);
        GetComponent<Rigidbody2D>().AddForce(impulse, ForceMode2D.Impulse);
        if (Health == 0) Die();
    }

    protected virtual void Die()
    {
        died.Invoke();
        gameObject.SetActive(false);
    }
}
