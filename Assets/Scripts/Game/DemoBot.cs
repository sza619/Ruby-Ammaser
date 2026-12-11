using System.Collections.Generic;
using UnityEngine;

// Bot mode: the goblin plays by itself (turned on in Level Select, see LevelSelectMenu).
// It presses the same buttons a player would (TouchInput), so it moves exactly like a player.
//
// How it decides: every physics step it tries a handful of moves (walk, wait, step back, and jumps of
// different heights and directions), simulates each one a few seconds ahead with the game's own numbers
// (speed, jump speed, gravity) and where every moving thing will be by then (ghosts, bats, spiders,
// platforms, icicles, cracking stones), and picks the best move that doesn't get hurt.
// Best = furthest to the right, plus rubies collected, minus fake rubies.
//
// While the bot plays: the move and jump buttons are hidden, the player can't drop below 1 heart, and the
// level's stars and best score are not saved (they are the player's to earn). A button at the bottom of the
// screen turns the bot off and on.
[DefaultExecutionOrder(-50)] // decide before PlayerController reads the buttons
public class DemoBot : MonoBehaviour
{
    // On for the whole run (Level Select → won screen). Cleared on the main menu.
    public static bool RunMode;
    // The bot has played part of the current level (so its result isn't saved).
    public static bool UsedThisLevel;
    // The player took over: the next levels and restarts of this run start with the player in control.
    public static bool PlayerHasControl;
    public static bool Driving => instance != null && instance.driving;

    static DemoBot instance;

    enum Kind { Solid, Hazard, Ruby, Fake, Door }

    class Thing
    {
        public Collider2D c;
        public Kind kind;
        public Bounds now;          // world bounds this step
        public Transform mover;     // moves along one axis between lo and hi (null = still)
        public MovingPlatform platform; // moves by physics: read its rigidbody, not the (interpolated) transform
        public Rigidbody2D moverBody;
        public bool vertical;
        public float lo, hi, v, last, pad;
        public bool fullRange;      // spider resting: assume anywhere in its range
        public FallingIcicle icicle;
        public CrackingStone stone;
        public bool gone;           // collected / destroyed

        public Bounds At(float t)
        {
            var b = now;
            if (icicle != null) b = icicle.DangerZone;
            else if (stone != null) b = stone.HomeBounds;
            if (mover != null)
            {
                float p = Pos();
                float q = Bounce(p, v, lo, hi, t);
                b.center += vertical ? new Vector3(0f, q - p) : new Vector3(q - p, 0f);
                if (fullRange && vertical) { b.Encapsulate(new Vector3(b.center.x, lo - (p - now.min.y))); b.Encapsulate(new Vector3(b.center.x, hi + (now.max.y - p))); }
            }
            if (pad > 0f) b.Expand(new Vector3(pad * 0.5f, pad * 2f));
            if (kind == Kind.Hazard && mover != null && !vertical) b.Expand(new Vector3(0.5f, 0f)); // patrols: keep a little away
            return b;
        }

        public float Pos() => moverBody != null ? (vertical ? moverBody.position.y : moverBody.position.x)
                                                : (vertical ? mover.position.y : mover.position.x);

        // Solid / dangerous at time t? landedAt: when the simulated player landed on this (cracking stones).
        public bool On(float t, float landedAt)
        {
            if (icicle != null) return t >= icicle.SafeFor;
            if (stone != null)
            {
                if (t < stone.SolidFrom) return false;
                float until = stone.SolidUntil;
                if (landedAt >= 0f) until = Mathf.Min(until, landedAt + stone.holdTime);
                return t < until;
            }
            return true;
        }
    }

    struct Plan
    {
        public float h;         // -1, 0, +1
        public bool jump;       // jump now (only when on the ground)
        public float release;   // let go of jump after this many seconds (jump cut)
        public float pre, preH; // first walk (preH) or wait for `pre` seconds, then jump (getting a run-up / timing a platform)
        public float airDelay;  // after jumping, go straight up this long before steering (onto a platform beside us)
        public float horizon;   // simulate at least this long
        public bool safe;
        public float score, failTime, endX;
        public int rubies, fakes;
    }

    PlayerController pc;
    Rigidbody2D rb;
    Collider2D[] body;
    readonly List<Thing> things = new List<Thing>();
    float nextRefresh, killY, gravity, jumpSpeed, moveSpeed, cut;
    Vector2 boxOffset, boxSize;
    bool driving, holdJump, rising;
    float lastProgressX, lastProgressTime, airPlanUntil;
    GameObject[] moveButtons;
    UnityEngine.UI.Button toggle;
    TMPro.TextMeshProUGUI toggleLabel;

    public static void Attach(PlayerController player)
    {
        var bot = player.gameObject.AddComponent<DemoBot>();
        bot.pc = player;
    }

    void Start()
    {
        instance = this;
        rb = pc.GetComponent<Rigidbody2D>();
        body = pc.GetComponentsInChildren<Collider2D>();
        gravity = Physics2D.gravity.y * rb.gravityScale;
        jumpSpeed = pc.jumpSpeed;
        moveSpeed = pc.moveSpeed;
        cut = pc.jumpCutMultiplier;
        moveButtons = FindMoveButtons();
        BuildToggle();
        SetDriving(!PlayerHasControl);
        lastProgressX = pc.transform.position.x;
        lastProgressTime = Time.time;
    }

    void OnDestroy()
    {
        if (instance == this) instance = null;
        ReleaseAll();
    }

    // ------------------------------------------------------------------ on / off

    void SetDriving(bool on)
    {
        driving = on;
        if (on) UsedThisLevel = true;
        ReleaseAll();
        foreach (var b in moveButtons) if (b != null) b.SetActive(!on);
        if (toggleLabel != null) toggleLabel.text = on ? "BOT PLAYING  ·  " + (Application.isMobilePlatform ? "TAP" : "CLICK OR MOVE") + " TO TAKE OVER"
                                                       : "YOU ARE PLAYING  ·  " + (Application.isMobilePlatform ? "TAP" : "CLICK") + " FOR BOT";
    }

    // The toggle button and the PC keys. Remembered for the rest of the run.
    void Choose(bool botDrives)
    {
        PlayerHasControl = !botDrives;
        SetDriving(botDrives);
        // A clicked button stays "selected", and Space / Enter would click it again (Space is also jump).
        var es = UnityEngine.EventSystems.EventSystem.current;
        if (es != null) es.SetSelectedGameObject(null);
    }

    void Update()
    {
        // On PC, pressing a move or jump key while the bot plays hands control to the player.
        if (driving && Time.timeScale > 0f && !Application.isMobilePlatform &&
            (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.UpArrow) ||
             Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.W) ||
             Input.GetKeyDown(KeyCode.Space)))
            Choose(false);
    }

    static GameObject[] FindMoveButtons()
    {
        var list = new List<GameObject>();
        foreach (var b in FindObjectsByType<TouchButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (b.action != TouchButton.Action.Pause) list.Add(b.gameObject);
        return list.ToArray();
    }

    void BuildToggle()
    {
        UiKit.EnsureEventSystem();
        var safe = UiKit.Canvas("BotToggle", 12); // above the touch buttons (10), below the pause menu (20)
        toggle = UiKit.Button(safe, "", Vector2.zero, new Vector2(330f, 40f), () => Choose(!driving),
            new Color(0.08f, 0.04f, 0.12f, 0.75f));
        toggle.navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.None };
        var rt = (RectTransform)toggle.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, 30f);
        toggleLabel = toggle.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        toggleLabel.fontSize = 16f;
        toggleLabel.color = UiKit.Gold;
    }

    // ------------------------------------------------------------------ buttons

    bool r, l, j;

    void Press(bool right, bool left, bool jump)
    {
        if (right != r) { if (right) TouchInput.Press(TouchButton.Action.Right); else TouchInput.Release(TouchButton.Action.Right); r = right; }
        if (left != l) { if (left) TouchInput.Press(TouchButton.Action.Left); else TouchInput.Release(TouchButton.Action.Left); l = left; }
        if (jump != j) { if (jump) TouchInput.Press(TouchButton.Action.Jump); else TouchInput.Release(TouchButton.Action.Jump); j = jump; }
    }

    void ReleaseAll() => Press(false, false, false);

    // ------------------------------------------------------------------ the level, as the bot sees it

    void Refresh()
    {
        nextRefresh = Time.time + 0.5f;
        things.Clear();
        float lowest = float.PositiveInfinity;
        var cam = Camera.main != null ? Camera.main.transform : null;
        foreach (var c in FindObjectsByType<Collider2D>(FindObjectsSortMode.None))
        {
            if (PlayerController.IsPlayer(c) || (cam != null && c.transform.IsChildOf(cam))) continue;
            var t = new Thing { c = c, icicle = c.GetComponent<FallingIcicle>(), stone = c.GetComponent<CrackingStone>() };
            if (!c.enabled && t.icicle == null && t.stone == null) continue;
            var go = c.gameObject;
            if (t.icicle != null) t.kind = Kind.Hazard;
            else if (go.CompareTag("CorrectRuby")) t.kind = Kind.Ruby;
            else if (go.CompareTag("WrongRuby")) t.kind = Kind.Fake;
            else if (go.CompareTag("door") || go.CompareTag("Vdoor")) t.kind = Kind.Door;
            else if (go.CompareTag("ground")) t.kind = Kind.Hazard;
            else if (c.isTrigger) continue; // checkpoints and other markers
            else t.kind = Kind.Solid;

            var platform = c.GetComponentInParent<MovingPlatform>();
            var ghost = c.GetComponentInParent<GhostPatrol>();
            var spider = c.GetComponentInParent<SpiderMovement>();
            if (platform != null) { t.mover = platform.transform; t.platform = platform; t.moverBody = platform.GetComponent<Rigidbody2D>(); t.vertical = true; t.lo = platform.minY; t.hi = platform.maxY; }
            else if (ghost != null) { t.mover = ghost.transform; t.lo = ghost.minX; t.hi = ghost.maxX; t.pad = ghost.bobHeight + 0.15f; }
            else if (spider != null) { t.mover = spider.transform; t.vertical = true; t.lo = spider.minY; t.hi = spider.maxY; }
            if (t.kind == Kind.Hazard && t.pad == 0f) t.pad = 0.12f;
            // Keep measured speeds across refreshes.
            foreach (var old in oldThings) if (old.c == c) { t.v = old.v; t.last = old.last; break; }
            if (t.mover != null && t.last == 0f) t.last = t.Pos();
            things.Add(t);
            if (t.kind == Kind.Solid || c.bounds.size.x >= 20f) lowest = Mathf.Min(lowest, c.bounds.min.y);
        }
        killY = float.IsInfinity(lowest) ? -50f : lowest - 1f;
        oldThings.Clear();
        oldThings.AddRange(things);
    }

    readonly List<Thing> oldThings = new List<Thing>();

    void Observe()
    {
        float dt = Time.fixedDeltaTime;
        foreach (var t in things)
        {
            if (t.c == null) { t.gone = true; continue; }
            t.now = t.c.bounds;
            if (t.mover == null) continue;
            float p = t.Pos();
            float v = (p - t.last) / dt;
            t.last = p;
            if (t.platform != null) t.v = t.platform.Velocity.y;
            else if (Mathf.Abs(v) < 30f) t.v = v; // ignore teleports
            var spider = t.mover.GetComponent<SpiderMovement>();
            t.fullRange = spider != null && Mathf.Abs(t.v) < 0.05f; // resting at the top: it will drop
        }
        // The player's box, relative to the rigidbody (all its solid colliders together).
        bool any = false;
        var box = new Bounds();
        foreach (var c in body)
        {
            if (c == null || !c.enabled || c.isTrigger) continue;
            if (!any) { box = c.bounds; any = true; } else box.Encapsulate(c.bounds);
        }
        if (any) { boxOffset = (Vector2)box.center - rb.position; boxSize = (Vector2)box.size - new Vector2(0.1f, 0.04f); }
    }

    static float Bounce(float p, float v, float lo, float hi, float t)
    {
        if (Mathf.Abs(v) < 0.001f || hi <= lo) return p;
        float span = hi - lo, period = span * 2f;
        float q = Mathf.Repeat(p - lo + v * t, period);
        return lo + (q > span ? period - q : q);
    }

    // ------------------------------------------------------------------ simulation

    Plan Simulate(Plan plan, bool grounded, Vector2 velocity, bool risingNow)
    {
        float dt = Time.fixedDeltaTime;
        Vector2 pos = rb.position;
        float vx, vy = velocity.y;
        bool rise = risingNow, onGround = grounded, landedAfterJump = false;
        Thing support = null;
        float supportLanded = -1f;
        var stoneLanding = new Dictionary<Thing, float>();
        int rubies = 0, fakes = 0;
        var touched = new HashSet<Thing>();
        float x0 = pos.x;
        bool jumped = false;
        float jumpTime = 0f;
        float maxTime = 3f;
        plan.safe = false;
        plan.failTime = maxTime;

        // Only what is near.
        var near = new List<Thing>();
        foreach (var t in things)
            if (!t.gone && t.c != null && t.now.max.x > pos.x - 12f && t.now.min.x < pos.x + 24f) near.Add(t);

        // Hazards we already touch (just got hurt, blinking): not a new hit, but the move must get us out.
        var inside = new HashSet<Thing>();
        {
            Vector2 c0 = pos + boxOffset;
            foreach (var t in near)
                if (t.kind == Kind.Hazard && t.On(0f, -1f) && Overlap(c0.x, c0.y, boxSize * 0.5f, t.At(0f), 0f)) inside.Add(t);
        }

        for (float time = 0f; time < maxTime; time += dt)
        {
            // Controls (what PlayerController does this step).
            bool before = plan.jump && !jumped;
            vx = (before && time < plan.pre ? plan.preH : plan.h) * moveSpeed;
            if (jumped && time - jumpTime < plan.airDelay) vx = 0f;
            if (before && time >= plan.pre - 0.0001f && onGround) { vy = jumpSpeed; rise = true; onGround = false; support = null; jumped = true; jumpTime = time; }
            else if (onGround && support != null && support.mover != null && support.vertical)
                vy = support.v; // riding a moving platform
            else if (rise)
            {
                if (vy <= 0f) rise = false;
                else if (plan.release >= 0f && time - jumpTime >= plan.release) { vy *= cut; rise = false; }
            }
            if (!onGround) vy += gravity * dt;

            // Move sideways, then up/down, against the solid things.
            float t1 = time + dt;
            Vector2 half = boxSize * 0.5f;
            Vector2 c = pos + boxOffset;
            float nx = c.x + vx * dt;
            foreach (var t in near)
            {
                if (t.kind != Kind.Solid || !t.On(t1, Landed(stoneLanding, t))) continue;
                var b = t.At(t1);
                if (Overlap(nx, c.y, half, b, 0.02f) && !(c.y - half.y >= b.max.y - 0.05f))
                { nx = c.x; break; }
            }
            float ny = c.y + vy * dt;
            if (onGround)
            {
                // Still standing on something?
                support = null;
                float bestTop = float.NegativeInfinity;
                foreach (var t in near)
                {
                    if (t.kind != Kind.Solid || !t.On(t1, Landed(stoneLanding, t))) continue;
                    var b = t.At(t1);
                    if (nx + half.x <= b.min.x + 0.05f || nx - half.x >= b.max.x - 0.05f) continue;
                    float feet = c.y - half.y;
                    if (b.max.y <= feet + 0.3f && b.max.y >= feet - 0.3f && b.max.y > bestTop) { bestTop = b.max.y; support = t; }
                }
                if (support != null) { ny = bestTop + half.y; vy = 0f; }
                else onGround = false;
            }
            else
            {
                foreach (var t in near)
                {
                    if (t.kind != Kind.Solid || !t.On(t1, Landed(stoneLanding, t))) continue;
                    var b = t.At(t1);
                    if (!Overlap(nx, ny, half, b, 0.02f)) continue;
                    float feet = c.y - half.y, head = c.y + half.y;
                    if (vy <= 0f && feet >= b.max.y - 0.25f)
                    {
                        ny = b.max.y + half.y; vy = 0f; onGround = true; rise = false; support = t;
                        if (t.stone != null && !stoneLanding.ContainsKey(t)) stoneLanding[t] = t1;
                        if (jumped && time > jumpTime + 0.05f) landedAfterJump = true;
                        break;
                    }
                    if (c.y < b.center.y && head <= b.min.y + 0.4f)
                    {
                        // Head bump: we stop rising (and a platform coming down pushes us down with it).
                        float push = t.mover != null && t.vertical ? Mathf.Min(0f, t.v) : 0f;
                        ny = Mathf.Min(ny, b.min.y - half.y - 0.01f); vy = Mathf.Min(vy, push); rise = false;
                    }
                }
            }
            pos = new Vector2(nx, ny) - boxOffset;
            c = pos + boxOffset;

            // A moving platform coming down on our head or pushing into our side shoves us around
            // (and off ledges): count it as getting hurt.
            foreach (var t in near)
            {
                if (t.kind != Kind.Solid || t.mover == null || t == support || !t.On(t1, -1f)) continue;
                if (Overlap(c.x, c.y, half, t.At(t1), 0.06f)) { plan.failTime = t1; plan.endX = pos.x; return plan; }
            }

            // What we touch.
            foreach (var t in near)
            {
                if (t.kind == Kind.Solid || touched.Contains(t)) continue;
                if (!t.On(t1, -1f)) continue;
                bool overlapping = Overlap(c.x, c.y, half, t.At(t1), 0f);
                if (inside.Contains(t)) { if (!overlapping) inside.Remove(t); continue; }
                if (!overlapping) continue;
                touched.Add(t);
                if (t.kind == Kind.Hazard) { plan.failTime = t1; plan.endX = pos.x; return plan; }
                if (t.kind == Kind.Ruby) rubies++;
                if (t.kind == Kind.Fake) fakes++;
                if (t.kind == Kind.Door)
                {
                    plan.safe = true; plan.rubies = rubies; plan.fakes = fakes; plan.endX = pos.x;
                    plan.score = 10000f + rubies * 6f - fakes * 8f;
                    return plan;
                }
            }
            if (c.y - half.y < killY) { plan.failTime = t1; plan.endX = pos.x; return plan; }

            // Done: on the ground after the minimum time, or landed after a jump.
            if (plan.jump && !jumped && time >= plan.pre + 0.05f) { plan.failTime = t1; plan.endX = pos.x; return plan; } // never got to jump
            bool settled = onGround && (!plan.jump || jumped) && (time >= plan.horizon || landedAfterJump);
            if (settled && inside.Count > 0) { plan.failTime = maxTime * 0.5f; plan.endX = pos.x; return plan; } // still touching it
            if (settled)
            {
                // Standing on a cracking stone or rising platform is fine for now; make sure we're not
                // about to be dropped: it must stay solid a little longer.
                if (support != null && !support.On(t1 + 0.35f, Landed(stoneLanding, support))) { plan.failTime = t1 + 0.35f; plan.endX = pos.x; return plan; }
                plan.safe = true; plan.rubies = rubies; plan.fakes = fakes; plan.endX = pos.x;
                plan.score = (pos.x - x0) + rubies * 6f - fakes * 8f;
                return plan;
            }
        }
        plan.endX = pos.x;
        return plan; // still in the air after 3 s: not safe
    }

    static float Landed(Dictionary<Thing, float> d, Thing t) => d.TryGetValue(t, out var v) ? v : -1f;

    static bool Overlap(float x, float y, Vector2 half, Bounds b, float tolerance)
        => x + half.x > b.min.x + tolerance && x - half.x < b.max.x - tolerance
        && y + half.y > b.min.y + tolerance && y - half.y < b.max.y - tolerance;

    // ------------------------------------------------------------------ deciding

    void FixedUpdate()
    {
        if (!driving || Time.timeScale == 0f || pc == null) return;
        if (Time.time >= nextRefresh) Refresh();
        Observe();

        // Just pressed jump: the player leaves the ground on the next physics step. Don't re-plan from
        // "still on the ground" (that could let go of the button and cut the jump short).
        if (rising && holdJump && Time.time - jumpStarted < 0.15f)
        {
            Press(lastH > 0.5f, lastH < -0.5f, true);
            return;
        }

        bool grounded = pc.IsGrounded;
        if (pc.transform.position.x > lastProgressX + 1f) { lastProgressX = pc.transform.position.x; lastProgressTime = Time.time; }
        bool stuck = Time.time - lastProgressTime > 6f;

        var options = new List<Plan>();
        if (grounded)
        {
            rising = false;
            options.Add(new Plan { h = 1f, horizon = 0.6f, release = -1f });   // walk
            options.Add(new Plan { h = 0f, horizon = 0.3f, release = -1f });   // wait
            options.Add(new Plan { h = -1f, horizon = 0.3f, release = -1f });  // step back
            foreach (float h in new[] { 1f, 0f, -1f })
                foreach (float release in new[] { -1f, 0.32f, 0.16f })
                    options.Add(new Plan { h = h, jump = true, horizon = 0f, release = release });
        }
        else
        {
            // Carry on with the jump as planned (let go at the planned moment, or keep holding),
            // let go now, or (if a let-go was planned) keep holding after all.
            plannedLeft = rising && holdJump && releaseAt >= 0f ? Mathf.Max(0.001f, releaseAt - (Time.time - jumpStarted)) : -1f;
            foreach (float h in new[] { 1f, 0f, -1f })
            {
                options.Add(new Plan { h = h, release = plannedLeft });
                if (rising && holdJump) options.Add(new Plan { h = h, release = 0f });
                if (rising && holdJump && plannedLeft >= 0f) options.Add(new Plan { h = h, release = -1f });
            }
        }

        Plan best = default, walk = default, wait = default;
        bool haveBest = false;
        var velocity = rb.linearVelocity;
        for (int i = 0; i < options.Count; i++)
        {
            var p = Simulate(options[i], grounded, velocity, rising && holdJump);
            if (grounded && i == 0) walk = p;
            if (grounded && i == 1) wait = p;
            if (!p.safe) continue;
            if (stuck && p.jump && p.endX > rb.position.x + 0.5f) p.score += 3f; // try something different
            if (!grounded && p.h == lastH && p.release == plannedLeft) p.score += 1f; // don't change course for nothing
            if (!haveBest || p.score > best.score + 0.01f) { best = p; haveBest = true; }
        }

        // No simple move gets anywhere (e.g. waiting for a moving platform): try "walk back / wait /
        // walk on for a moment, then jump". Only the first part is done now; the next step plans again.
        // A run-up chosen earlier: keep to it while it is still safe (re-planning it every step would
        // only ever start the run-up and never jump).
        bool keepCommitted = false;
        if (committing && grounded)
        {
            var rest = committed;
            rest.pre = Mathf.Max(0f, committed.pre - (Time.time - commitStart));
            var p = Simulate(rest, grounded, velocity, false);
            if (p.safe && p.score >= 1f && (!haveBest || p.score >= best.score - 0.01f)) { best = p; haveBest = true; keepCommitted = true; }
        }
        if (!keepCommitted) committing = false;

        bool walking = walk.safe && !stuck && walk.score > 0.5f;
        if (!keepCommitted && grounded && !walking && (!haveBest || best.score < 3f))
        {
            foreach (float preH in new[] { 0f, -1f, 1f })
                foreach (float pre in new[] { 0f, 0.15f, 0.3f, 0.5f, 0.8f, 1.2f })
                    foreach (var (release, airDelay) in new[] { (-1f, 0f), (0.32f, 0f), (-1f, 0.25f), (-1f, 0.5f) })
                    {
                        if (pre == 0f && (preH != 0f || airDelay == 0f)) continue; // plain jumps were tried above
                        var p = Simulate(new Plan { h = 1f, jump = true, pre = pre, preH = preH, release = release, airDelay = airDelay }, grounded, velocity, false);
                        if (!p.safe || p.score < 1f) continue;
                        if (!haveBest || p.score > best.score + 0.01f) { best = p; haveBest = true; }
                    }
            if (haveBest && best.pre > 0f) { committed = best; commitStart = Time.time; committing = true; }
        }

        Plan chosen;
        if (grounded && walk.safe && !stuck && (!haveBest || best.rubies <= walk.rubies || best.fakes > 0) && walk.score > 0.5f) chosen = walk;
        else if (haveBest) chosen = best;
        else
        {
            // Nothing is safe: take the move that stays safe the longest.
            chosen = options[0];
            float longest = -1f;
            foreach (var o in options)
            {
                var p = Simulate(o, grounded, velocity, rising && holdJump);
                if (p.failTime > longest) { longest = p.failTime; chosen = p; }
            }
        }

        // Do it.
        if (!chosen.jump || chosen.pre <= 0f) committing = false;
        if (chosen.pre > 0f) { chosen.h = chosen.preH; chosen.jump = false; } // the run-up / wait part first
        else if (chosen.jump && chosen.airDelay > 0f) chosen.h = 0f;          // straight up first; the in-air planning steers
        if (chosen.jump) { rising = true; holdJump = true; jumpStarted = Time.time; releaseAt = chosen.release; }
        if (!grounded && rising && chosen.release == 0f) holdJump = false;
        if (!grounded && chosen.release < 0f) releaseAt = -1f;
        if (rising && holdJump && releaseAt >= 0f && Time.time - jumpStarted >= releaseAt) holdJump = false;
        if (!grounded && rb.linearVelocity.y <= 0f) rising = false;

        if (chosen.jump && j) TouchInput.Press(TouchButton.Action.Jump); // already held: press again
        lastH = chosen.h;
        Press(chosen.h > 0.5f, chosen.h < -0.5f, chosen.jump || (holdJump && rising));
    }

    float jumpStarted, releaseAt = -1f;
    Plan committed;
    float commitStart;
    bool committing;
    float lastH, plannedLeft = -1f;
}
