// Level 2 ghost near x 166-175 (kept from the original script as defaults).
public class Ghost1Move : GhostPatrol
{
    protected override void Defaults(out float minX, out float maxX, out float speed)
    {
        minX = 166f; maxX = 175f; speed = 2f;
    }
}
