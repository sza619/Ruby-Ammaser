using UnityEngine;

// Level 3's bat: patrols like a ghost (and can be stomped), flaps its wings and bobs more.
public class BatPatrol : GhostPatrol
{
    public Sprite wingsUp, wingsDown;
    public float flapSeconds = 0.16f;

    SpriteRenderer view;

    protected override void Defaults(out float minX, out float maxX, out float speed)
    {
        minX = transform.position.x - 4f; maxX = transform.position.x + 4f; speed = 2.5f;
    }

    void Start() => view = GetComponent<SpriteRenderer>();

    void Update()
    {
        if (view == null || wingsUp == null || wingsDown == null) return;
        view.sprite = (int)(Time.time / flapSeconds) % 2 == 0 ? wingsUp : wingsDown;
    }
}
