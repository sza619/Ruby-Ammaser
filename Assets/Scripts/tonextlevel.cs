// On the player in level 1 (GameScene). Touching the "door" goes to the level 2 intro.
public class tonextlevel : DoorExit
{
    protected override string DoorTag => "door";
    protected override string NextScene => "level 2 text scene";

    // Level 2 starts with the rubies collected in level 1.
    protected override void OnExit() => Scoredisplay.CarryScoreToNextLevel();
}
