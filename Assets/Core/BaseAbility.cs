using UnityEngine;

public abstract class BaseAbility : MonoBehaviour, IEraAbility
{
    public abstract void Activate();
    public abstract void Cancel();
    public virtual void Tick(float deltaTime) { }
    public virtual string MotionState => null;
    public virtual void StepMotion(float deltaTime) { }
}
