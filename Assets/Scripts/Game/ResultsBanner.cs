using UnityEngine;

// "LEVEL 1 COMPLETE ★★☆ 5/7 rubies" across the top of the screen after a level
// (shown on the level 2 intro and the won scene). Created by GameBootstrap.
public static class ResultsBanner
{
    public static void ShowIfAny()
    {
        if (!RunState.LastResult.HasValue) return;
        var r = RunState.LastResult.Value;
        RunState.LastResult = null; // show once

        var safe = UiKit.Canvas("ResultsBanner", 30);
        var panel = UiKit.Image(safe, "Banner", ProcArt.Rounded, Vector2.zero, new Vector2(520f, 86f), UiKit.Panel).rectTransform;
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(0f, -58f);

        string title = r.level >= 0 ? Progress.Levels[r.level].title.ToUpper() + " COMPLETE" : "LEVEL COMPLETE";
        UiKit.Text(panel, title, 24f, new Vector2(-110f, 16f), new Vector2(280f, 34f), Color.white);
        UiKit.Text(panel, $"{r.collected} / {r.total} rubies" + (r.newBest ? "   NEW BEST!" : ""), 18f,
            new Vector2(-110f, -18f), new Vector2(280f, 30f), r.newBest ? UiKit.Gold : Color.white);
        UiKit.Stars(panel, new Vector2(150f, 0f), 46f, r.stars);
    }
}
