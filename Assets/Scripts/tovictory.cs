using UnityEngine.SceneManagement;

// On the player in levels 2 and 3. Touching the "Vdoor" goes to the level 3 intro, or wins the game after the last level.
public class tovictory : DoorExit
{
    protected override string DoorTag => "Vdoor";
    protected override string NextScene =>
        Progress.IndexOf(SceneManager.GetActiveScene().name) == Progress.Levels.Length - 1 ? "won scene" : "level 3 text scene";

    // The next level and the won scene show the total so far.
    protected override void OnExit() => Scoredisplay.CarryScoreToNextLevel();
}
