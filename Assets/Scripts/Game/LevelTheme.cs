using UnityEngine;

// Optional, one per level scene: the level's own scrolling hills instead of the ones drawn in code.
// LevelManager.BuildParallax reads it.
public class LevelTheme : MonoBehaviour
{
    public Sprite hills;
    public Color hillsColor = Color.white;
}
