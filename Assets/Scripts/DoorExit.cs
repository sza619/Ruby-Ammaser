using UnityEngine;

// Base for the level-exit scripts on the player (tonextlevel, tovictory).
// Works whether the door's collider is solid or a trigger, and loads the next scene only once.
public abstract class DoorExit : MonoBehaviour
{
    protected abstract string DoorTag { get; }
    protected abstract string NextScene { get; }

    void OnCollisionEnter2D(Collision2D collision) => TryExit(collision.gameObject);
    void OnCollisionStay2D(Collision2D collision) => TryExit(collision.gameObject);
    void OnTriggerEnter2D(Collider2D other) => TryExit(other.gameObject);

    void TryExit(GameObject other)
    {
        if (SceneFlow.IsLoading || !other.CompareTag(DoorTag)) return;
        // The door is always open. Fewer rubies just means fewer stars (Progress.StarsFor).
        var level = LevelManager.Instance;
        if (level != null) level.Finish(); // stars, best score, best time
        OnExit();
        SceneFlow.Load(NextScene);
    }

    protected virtual void OnExit() { }
}
