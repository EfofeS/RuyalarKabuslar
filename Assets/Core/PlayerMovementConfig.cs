using UnityEngine;

[CreateAssetMenu(menuName = "Core/Player Movement")]
public class PlayerMovementConfig : ScriptableObject
{
    public float speed = 8, acceleration = 90, deceleration = 110;
    public float gravityScale = 4, jumpSpeed = 16;
    public float coyoteTime = .1f, jumpBuffer = .12f;
    [Range(0, 1)] public float jumpCut = .45f;
    public float wallSlideSpeed = 3, wallJumpLock = .14f;
    public Vector2 wallJump = new(10, 15);
    public float dashSpeed = 19, dashDuration = .14f, dashCooldown = .35f;
    public bool jumpCancelsDash = true, attackCancelsDash = true;
}
