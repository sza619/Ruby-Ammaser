using UnityEngine;

// Base for the level-exit scripts on the player (tonextlevel, tovictory).
// Works whether the door's collider is solid or a trigger, and loads the next scene only once.
public abstract class DoorExit : MonoBehaviour
{
    protected abstract string DoorTag { get; }
    protected abstract string NextScene { get; }

    void OnCollisionEnter2D(Collision2D collision) => TryExit(collision.gameObject);
    void OnTriggerEnter2D(Collider2D other) => TryExit(other.gameObject);

    void TryExit(GameObject other)
    {
        if (SceneFlow.IsLoading || !other.CompareTag(DoorTag)) return;
        if (LevelManager.Instance != null) LevelManager.Instance.Finish(); // stars, best score
        OnExit();
        SceneFlow.Load(NextScene);
    }

    protected virtual void OnExit() { }
}
