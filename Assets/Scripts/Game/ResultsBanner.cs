using UnityEngine;

// "LEVEL 1 COMPLETE ★★☆ 5/7 rubies" across the screen after a level
// (shown on the level 2 and 3 intros and the won scene). Created by GameBootstrap.
public static class ResultsBanner
{
    public static void ShowIfAny()
    {
        if (!RunState.LastResult.HasValue) return;
        var r = RunState.LastResult.Value;
        RunState.LastResult = null; // show once

        var safe = UiKit.Canvas("ResultsBanner", 30);
        var panel = UiKit.Image(safe, "Banner", ProcArt.Rounded, Vector2.zero, new Vector2(560f, 110f), UiKit.Panel).rectTransform;
        // At the top, except on the won scene, where "YOU WON!" is there.
        bool won = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "won scene";
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, won ? 0f : 1f);
        panel.anchoredPosition = new Vector2(0f, won ? 80f : -70f);

        string title = r.level >= 0 ? Progress.Levels[r.level].title.ToUpper() + " COMPLETE" : "LEVEL COMPLETE";
        UiKit.Text(panel, title, 24f, new Vector2(-110f, 30f), new Vector2(300f, 34f), Color.white);
        UiKit.Text(panel, $"{r.collected} / {r.total} rubies" + (r.newBest ? "  NEW BEST!" : ""), 17f,
            new Vector2(-110f, 2f), new Vector2(300f, 26f), r.newBest ? UiKit.Gold : Color.white);
        string extra = $"Time {Progress.FormatTime(r.time)}" + (r.newBestTime ? "  NEW RECORD!" : "");
        if (r.secretTotal > 0) extra += $"   Secrets {r.secrets} / {r.secretTotal}";
        if (r.bot) extra += "   (BOT)"; // the bot played: not saved
        UiKit.Text(panel, extra, 15f, new Vector2(-110f, -28f), new Vector2(300f, 26f),
            r.newBestTime ? UiKit.Gold : Color.white);
        UiKit.Stars(panel, new Vector2(160f, 0f), 46f, r.stars);
    }
}
