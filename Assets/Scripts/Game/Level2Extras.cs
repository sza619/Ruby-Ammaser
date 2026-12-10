using System.Linq;
using UnityEngine;

// Makes level 2 harder than level 1. LevelManager calls Apply before it counts the rubies:
// - more fake rubies,
// - some plain rubies are swapped for hidden-ruby cacti (the level still has 20 rubies, as the help screen says),
// - two more ghosts, and every ghost is faster.
// Everything is copied from objects already in the scene, so it uses the level's own art.
// All positions are world coordinates: change the tables below to move things.
public static class Level2Extras
{
    const string Scene = "GameScene 1";
    const float GhostSpeedUp = 1.3f;

    // Away from the checkpoint flags (x 55 and 170), and never where the player is forced to land.
    static readonly Vector2[] FakeRubies =
    {
        new Vector2(9f, -3.2f), new Vector2(58.5f, -3.2f), new Vector2(72f, -1.2f), new Vector2(125f, -3.2f),
        new Vector2(157f, -3.2f), new Vector2(174.2f, -2.7f), new Vector2(188f, -3.2f),
        new Vector2(229f, -3.8f), new Vector2(250f, -3.8f),
    };

    struct Swap
    {
        public Vector2 ruby;  // the plain ruby to take away
        public float cactusX; // where the hidden-ruby cactus goes instead
        public Swap(float x, float y, float cactusX) { ruby = new Vector2(x, y); this.cactusX = cactusX; }
    }

    static readonly Swap[] HiddenCacti =
    {
        new Swap(65.2f, -2.5f, 44.5f), new Swap(94.4f, -2.6f, 109f), new Swap(174.2f, -2.7f, 184.5f),
    };

    // Patrol ranges (min x, max x) of the extra ghosts.
    static readonly Vector2[] Ghosts = { new Vector2(67f, 75f), new Vector2(111.5f, 117f) };

    public static void Apply(string scene)
    {
        if (scene != Scene) return;

        // Swap first: one of the fakes stands where a real ruby was.
        var cacti = GameObject.FindGameObjectsWithTag("ground").Where(g => g.name.StartsWith("cactus")).ToList();
        var rubies = Object.FindObjectsByType<rubyscript>(FindObjectsSortMode.None);
        foreach (var swap in HiddenCacti)
        {
            // The nearest cactus: same size and standing at the same ground height.
            var cactus = cacti.OrderBy(c => Mathf.Abs(c.transform.position.x - swap.cactusX)).FirstOrDefault();
            var ruby = rubies.FirstOrDefault(r => !r.secret && Vector2.Distance(r.transform.position, swap.ruby) < 1f);
            if (cactus == null || ruby == null) continue; // moved in the editor: leave the level's count alone
            ruby.gameObject.SetActive(false);
            var copy = Copy(cactus, new Vector2(swap.cactusX, cactus.transform.position.y), "cactus (hidden ruby)");
            copy.tag = "CorrectRuby";
        }

        var fake = GameObject.FindGameObjectWithTag("WrongRuby");
        if (fake != null)
            foreach (var position in FakeRubies) Copy(fake, position, "defectruby (extra)");

        var ghost = Object.FindAnyObjectByType<Ghost1Move>();
        if (ghost != null)
            foreach (var range in Ghosts)
            {
                var copy = Copy(ghost.gameObject, new Vector2(range.x, ghost.transform.position.y), "Ghost (extra)")
                    .GetComponent<GhostPatrol>();
                copy.minX = range.x;
                copy.maxX = range.y;
            }
        foreach (var g in Object.FindObjectsByType<GhostPatrol>(FindObjectsSortMode.None)) g.speed *= GhostSpeedUp;
    }

    static GameObject Copy(GameObject original, Vector2 position, string name)
    {
        var copy = Object.Instantiate(original, new Vector3(position.x, position.y, original.transform.position.z),
            original.transform.rotation);
        copy.transform.localScale = original.transform.lossyScale; // the original may sit under a scaled parent
        copy.name = name;
        return copy;
    }
}
