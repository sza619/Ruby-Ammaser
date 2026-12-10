using UnityEngine;

// Base for the level-exit scripts on the player (tonextlevel, tovictory).
// Works whether the door's collider is solid or a trigger, and loads the next scene only once.
public abstract class DoorExit : MonoBehaviour
{
    protected abstract string DoorTag { get; }
    protected abstract string NextScene { get; }

    void OnCollisionEnter2D(Collision2D collision) => TryExit(collision.gameObject);
    void OnCollisionStay2D(Collision2D collision) => TryExit(collision.gameObject); // pushing on a locked door
    void OnTriggerEnter2D(Collider2D other) => TryExit(other.gameObject);

    void TryExit(GameObject other)
    {
        if (SceneFlow.IsLoading || !other.CompareTag(DoorTag)) return;
        var level = LevelManager.Instance;
        if (level != null)
        {
            // The door stays shut until the player has the rubies the level asks for.
            if (!level.DoorOpen) { level.ShowDoorLocked(other.transform.position); return; }
            level.Finish(); // stars, best score, best time
        }
        OnExit();
        SceneFlow.Load(NextScene);
    }

    protected virtual void OnExit() { }
}
