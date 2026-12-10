using UnityEngine;

// Spider that goes up and down its thread between minY and maxY (world heights),
// resting a moment at the top before dropping again.
public class SpiderMovement : MonoBehaviour
{
    public float minY = -0.1f;
    public float maxY = 4f;
    public float speed = 2f;
    public float pauseAtTop = 0.6f;

    bool moveUp = true;
    float pausedUntil;

    void FixedUpdate()
    {
        if (Time.time < pausedUntil) return;
        var p = transform.position;
        if (p.y > maxY && moveUp)
        {
            moveUp = false;
            pausedUntil = Time.time + pauseAtTop;
            return;
        }
        if (p.y < minY) moveUp = true;
        p.y += (moveUp ? speed : -speed) * Time.deltaTime;
        transform.position = p;
    }
}
