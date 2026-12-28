using UnityEngine;

[CreateAssetMenu(menuName = "Core/Dream Echo")]
public class DreamEchoPassiveSO : ScriptableObject, IPassiveModifier
{
    [Min(0)] public float speedMultiplier = 1;
    public virtual float ModifySpeed(float speed) => speed * speedMultiplier;
    [Min(.1f)] public float jumpMultiplier = 1;
    public Texture2D icon;
    public string description;
    public virtual void Attach(PlayerController player) => player.JumpMultiplier *= jumpMultiplier;
    public virtual void Detach(PlayerController player) => player.JumpMultiplier /= jumpMultiplier;
}
