// On the player in level 2 (GameScene 1). Touching the "Vdoor" wins the game.
public class tovictory : DoorExit
{
    protected override string DoorTag => "Vdoor";
    protected override string NextScene => "won scene";

    // The won scene's score shows the total for both levels.
    protected override void OnExit() => Scoredisplay.CarryScoreToNextLevel();
}
