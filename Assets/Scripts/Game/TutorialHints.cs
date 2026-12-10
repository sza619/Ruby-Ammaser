using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Level 1 only, until it has been finished once: short hints floating in the level that fade in
// when the player comes near. Made by LevelManager.
public class TutorialHints : MonoBehaviour
{
    const float ShowDistance = 7f;

    Transform player;
    readonly List<TextMeshPro> hints = new List<TextMeshPro>();

    public static void Create(PlayerController player, GameObject door, List<GameObject> deceivers)
    {
        var root = new GameObject("TutorialHints").AddComponent<TutorialHints>();
        root.player = player.transform;
        var start = player.transform.position;
        int required = Progress.Required(0);

        root.Add(start + new Vector3(3f, 2.5f), "Use the arrow buttons to walk");
        root.Add(start + new Vector3(12f, 3f), "Tap JUMP for a hop,\nhold it to jump higher");

        var fake = GameObject.FindGameObjectWithTag("WrongRuby");
        if (fake != null) root.Add(fake.transform.position + Vector3.up * 2.2f, "Dull, wobbly rubies are fakes!");

        foreach (var d in deceivers)
            if (d.name.ToLower().Contains("cactus"))
            {
                root.Add(d.transform.position + Vector3.up * 2.5f, "Most cacti hurt...\nbut some hide rubies!");
                break;
            }

        if (door != null)
            root.Add(door.transform.position + new Vector3(-3f, 3f), $"Collect {required} rubies\nto open the door");
    }

    void Add(Vector3 position, string text)
    {
        var go = new GameObject("Hint");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 3.5f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(1f, 1f, 1f, 0f);
        tmp.outlineWidth = 0.2f;
        tmp.outlineColor = new Color32(0, 0, 0, 220);
        tmp.sortingOrder = 40;
        tmp.rectTransform.sizeDelta = new Vector2(8f, 2f);
        hints.Add(tmp);
    }

    void Update()
    {
        if (player == null) return;
        foreach (var hint in hints)
        {
            float distance = Mathf.Abs(hint.transform.position.x - player.position.x);
            float target = distance < ShowDistance ? 1f : 0f;
            var c = hint.color;
            c.a = Mathf.MoveTowards(c.a, target, Time.deltaTime * 2.5f);
            hint.color = c;
        }
    }
}
