using UnityEngine;

// Draws the player through a child sprite so it can squash and stretch (jumping and landing) and
// blink (after being hurt) without changing the player's collider. The player's own SpriteRenderer
// stays: the Animator and PlayerController keep setting it, and this copies it every frame.
[DefaultExecutionOrder(200)]
public class PlayerVisual : MonoBehaviour
{
    SpriteRenderer source, view;
    PlayerController controller;
    Vector2 squash = Vector2.one;
    bool visible = true;

    public static PlayerVisual Attach(PlayerController player)
    {
        var existing = player.GetComponentInChildren<PlayerVisual>();
        if (existing != null) return existing;
        var go = new GameObject("Visual");
        go.transform.SetParent(player.transform, false);
        var visual = go.AddComponent<PlayerVisual>();
        visual.Init(player);
        return visual;
    }

    void Init(PlayerController player)
    {
        controller = player;
        source = player.GetComponent<SpriteRenderer>();
        view = gameObject.AddComponent<SpriteRenderer>();
        view.sharedMaterial = source.sharedMaterial;
        view.sortingLayerID = source.sortingLayerID;
        view.sortingOrder = source.sortingOrder;
        source.enabled = false;

        controller.Jumped += () => squash = new Vector2(0.8f, 1.25f);
        controller.Landed += speed =>
        {
            if (speed < 2f) return;
            float k = Mathf.Clamp01((speed - 2f) / 10f);
            squash = new Vector2(1f + 0.35f * k, 1f - 0.3f * k);
        };
    }

    public void SetVisible(bool value) => visible = value;

    void LateUpdate()
    {
        if (source == null) return;
        view.sprite = source.sprite;
        view.flipX = source.flipX;
        view.flipY = source.flipY;
        view.color = source.color;
        view.enabled = visible;

        squash = Vector2.Lerp(squash, Vector2.one, 1f - Mathf.Exp(-12f * Time.deltaTime));
        transform.localScale = new Vector3(squash.x, squash.y, 1f);
        // Keep the feet in place while squashing.
        float bottom = source.sprite != null ? source.sprite.bounds.min.y : 0f;
        transform.localPosition = new Vector3(0f, bottom * (1f - squash.y), 0f);
    }
}
