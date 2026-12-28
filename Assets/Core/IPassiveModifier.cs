public interface IPassiveModifier
{
    float ModifySpeed(float speed);
    void Attach(PlayerController player);
    void Detach(PlayerController player);
}
