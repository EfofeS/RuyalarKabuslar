using UnityEngine;

public class TestGroundCamera : MonoBehaviour
{
    public Transform target;

    void LateUpdate()
    {
        var p = target.position;
        transform.position = new Vector3(Mathf.Clamp(p.x, -7, 32), Mathf.Max(3, p.y + 1.5f), 0);
    }
}
