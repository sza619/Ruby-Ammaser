# Level 3: asset guide

Specs that match how levels 1 and 2 are built, so new art drops in without code changes.
To make the art with Gemini, use the prompts in [level3-gemini-prompts.md](level3-gemini-prompts.md).

## General rules (all sprites)
- **PNG with transparency**, imported as *Sprite (2D and UI)*, **Pixels Per Unit 100** (same as every existing sprite).
- **Trim the empty space.** Many current images are mostly transparent canvas (the cactus is a small drawing on a
  1890×1417 image, the ruby on 776×312). Crop tight to the drawing: it saves memory on phones and makes colliders easy.
- **Size for the camera.** The camera shows 8 units tall (orthographic size 4), about 14 units wide on a 16:9 phone.
  At 100 PPU, 100 px = 1 unit. The player is about 2.5 units tall on screen.
- **Max 2048 px** on any side, ideally power-of-two-friendly sizes (e.g. 512, 1024) for compression.
- Keep the **hand-drawn, thick dark outline** style of the current art.
- Name files plainly (`lava_platform.png`, not `spider4,png.png`).

## Background (parallax)
The game scrolls the level's background slowly and repeats it, and draws two layers of dark hills in front automatically.
- **Far background:** 1 image, about **1890 × 1417** (like `bg-1`/`bg-2`), no characters or platforms painted in it.
  The left and right edges should **match when mirrored**: the game alternates flipped copies to hide the seam.
- Optional **mid layer** (instead of the generated hills): a wide strip, e.g. **2048 × 512**, transparent top, that
  **tiles seamlessly** left-to-right (its left edge continues its right edge). Silhouettes in a darker tone of the background.
- Pick a clear theme and palette per level: level 1 is purple night mountains, level 2 is orange lava.
  Ideas for level 3: icy cavern (blues/teal), haunted forest (greens), or crystal mine (pinks/cyan, fits rubies).

## Platforms
| Asset | Suggested size (px) | Notes |
|---|---|---|
| Static platform, long | ~860 × 180 | flat walkable top edge, drawn edge-to-edge (no empty border) |
| Static platform, small | ~200 × 180 | same style, for stepping stones |
| Moving platform | ~640 × 150 | visually different from static ones (e.g. chains, gears, glow) |
| Hazard platform (spiky) | ~640 × 150 | must *look* dangerous (tag `ground`) |
| Pit floor / lava strip | tileable ~512 × 128 | stretched or tiled along the bottom (tag `ground`, collider ≥ 20 units wide = respawn at checkpoint) |

Make the **walkable surface the very top edge** of the image, so the collider can match it exactly.

## Collectables
- **Ruby:** reuse `Ruby.png` (cropped) so players recognise it. Real rubies glow/sparkle.
- **Fake ruby:** reuse the ruby; the game already tints it and makes it wobble. Optional: a slightly cracked variant.
- **Secret ruby:** the game tints a ruby gold; optional dedicated gold gem ~250 × 220.
- Hidden "deceiving" obstacles (tag `CorrectRuby`) can reuse the hazard art. That's the joke.

## Enemies (with movement already coded)
- **Patrolling enemy** (like the ghost, `GhostPatrol`): ~300 × 300, facing **right**, 2–4 frame float/flap loop optional.
- **Vertical enemy** (like the spider, `SpiderMovement`): ~400 × 400 plus a thread/web image (~150 × 1400, tileable vertically).
- A **stomped/poof** frame is optional; the game already shows a sparkle burst.
- New enemy idea for level 3: a bat that swoops (would need a little code).

## Door and checkpoints
- **Exit door:** ~300 × 450. The door is always open; the game sparkles it when the ruby target is reached. An optional
  "glowing" version would make that moment clearer.
- **Checkpoint flag:** the game draws a simple flag; optional art ~120 × 300 in two states (grey / lit).

## Audio
- **Level music:** a seamless loop, 1–2 minutes, **OGG Vorbis** (preferred) or WAV, normalised to about -14 LUFS so it
  sits with the current menu track. Put it in `Assets/Resources/` named `LevelMusic` and it plays in every level
  automatically. (For a different track per level, ask for a small code change: `LevelMusic3`, etc.)
- Optional SFX (short WAV/OGG, < 1 s, mono): ruby pickup, fake-ruby crack, stomp, checkpoint, door opening, landing.
  The game currently generates simple beeps for these. Real sounds would be a nice upgrade.
- Use only sounds/music you made or that are **CC0** or properly licensed for commercial use; keep the licence/credit in a `CREDITS.md`.

## UI (nice to have)
- **Level select thumbnail** for each level, ~480 × 270.
- A **heart** icon (~128 px) and **star** icon (~128 px) in the game's drawn style to replace the generated ones.
- **Buttons:** a 9-slice button frame (~128 × 64 with ~24 px corners) to replace Unity's default grey buttons in the old menus.

## Level layout checklist (for when you build it in Unity)
- Copy `GameScene 1` as a starting point (it already has the player, camera, HUD, pause menu, touch controls).
- Start at the left; door (tag `Vdoor` or `door`) at the right end.
- Use tags: `forJumping` for normal platforms (checkpoints are placed on still ones), `ground` for anything deadly,
  `CorrectRuby` + `rubyscript` for rubies, `WrongRuby` for fakes; tick `secret` on one well-hidden ruby.
- Add it to `Progress.Levels` (name + rubies needed), `BuildScenesSetup.ScenesInFlowOrder`, and decide what
  `tovictory` / `tonextlevel` loads after it.
