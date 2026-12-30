using UnityEngine;

public abstract class BaseWeapon : MonoBehaviour
{
    public static event System.Action Impact;
    protected void ReportImpact() => Impact?.Invoke();

    public virtual bool ReadAttack() => UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame == true;
    public abstract void Attack(int facing);
    public virtual void Cancel() { }
}
