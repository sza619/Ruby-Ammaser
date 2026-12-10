using UnityEngine;

// A background layer that lives under the camera and scrolls slower than the level, repeating
// sideways forever. factor 1 = stuck to the camera (infinitely far away), 0 = stuck to the world.
[DefaultExecutionOrder(100)] // after the camera has moved this frame
public class ParallaxLayer : MonoBehaviour
{
    float factor;
    float period;
    float startCamX;
    Vector3 baseLocal;
    Transform cam;

    // mirror: every other copy is flipped so a picture that doesn't tile still joins without a seam.
    public static ParallaxLayer Create(Transform camera, string name, Sprite sprite, Color color, Vector3 localPosition,
        Vector3 scale, float factor, int sortingOrder, bool mirror)
    {
        var root = new GameObject(name);
        root.transform.SetParent(camera, false);
        root.transform.localPosition = localPosition;

        float width = sprite.bounds.size.x * scale.x;
        for (int k = -2; k <= 2; k++)
        {
            var tile = new GameObject("Tile " + k);
            tile.transform.SetParent(root.transform, false);
            tile.transform.localPosition = new Vector3(k * width, 0f, 0f);
            tile.transform.localScale = scale;
            var sr = tile.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            sr.flipX = mirror && (k & 1) != 0;
        }

        var layer = root.AddComponent<ParallaxLayer>();
        layer.factor = factor;
        layer.period = mirror ? width * 2f : width;
        layer.baseLocal = localPosition;
        layer.cam = camera;
        layer.startCamX = camera.position.x;
        return layer;
    }

    void LateUpdate()
    {
        float shift = (cam.position.x - startCamX) * (1f - factor);
        transform.localPosition = baseLocal + Vector3.left * Mathf.Repeat(shift, period);
    }
}
