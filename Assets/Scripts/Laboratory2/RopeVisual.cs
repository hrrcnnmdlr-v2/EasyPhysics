using UnityEngine;

public class RopeVisual : MonoBehaviour
{
    public Transform topPoint; // top anchor point 
    public Transform ball;     // ball object
    private LineRenderer lr;

    void Start()
    {
        lr = GetComponent<LineRenderer>();
        lr.positionCount = 2;
    }

    void Update()
    {
        // set rope endpoints
        lr.SetPosition(0, topPoint.position);
        lr.SetPosition(1, ball.position);
    }
}
