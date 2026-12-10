// Level 2 ghost guarding the door, x 241-249 (kept from the original script as defaults).
public class Ghost2Move : GhostPatrol
{
    protected override void Defaults(out float minX, out float maxX, out float speed)
    {
        minX = 241f; maxX = 249f; speed = 1f;
    }
}
