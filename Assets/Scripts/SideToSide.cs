using UnityEngine;

public class SideToSide : MonoBehaviour
{
    public enum Axis { X, Y, Z }
    public Axis direction = Axis.X;
    public float speed = 5f;
    public float distance = 3f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        Vector3 dir = direction == Axis.X ? Vector3.right :
                      direction == Axis.Y ? Vector3.up :
                                            Vector3.forward;

        float offset = Mathf.PingPong(Time.time * speed, distance * 2f) - distance;
        transform.position = startPos + dir * offset;
    }
}