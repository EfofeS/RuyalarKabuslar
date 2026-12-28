using UnityEngine.Events;

public abstract class BaseBoss : BaseEnemy
{
    public UnityEvent<int> phaseChanged = new();
    public virtual void EnterPhase(int phase) => phaseChanged.Invoke(phase);
    public override void ResetEncounter()
    {
        base.ResetEncounter();
        EnterPhase(0);
    }
}
