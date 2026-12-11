# Ruby Ammaser: guide for Claude Code

A 2D Unity platformer: the player collects the correct rubies, avoids ghosts and spiders and reaches the door.
It started as a 2020 student project (Windows build). **Goal: a working Android APK with touch controls**, and
optionally a Play Store build later.

The owner wants to work **one step at a time**. Finish one phase, show what changed, and wait for an OK before the next phase.

## Ground rules
- Don't commit, push, create repos or change git remotes without asking first.
- Never commit the Android keystore (`*.keystore`, `*.jks`) or its passwords. Keep it outside this folder.
- Unity owns `.meta` files: never delete or hand-edit them, and always move or rename assets together with their `.meta`.
- Don't hand-edit `.unity` / `.prefab` / `.asset` YAML unless there is no other way. Prefer editor scripts or tell the
  owner what to click in the Unity Editor.
- `Library/`, `Temp/`, `Logs/`, `obj/`, `UserSettings/`, `*.csproj` and `*.sln` are generated and were left out of this copy on purpose.
  Unity rebuilds them on first open.

## Project facts (checked Dec 2026)
- **Editor version:** **Unity 6.6 (6000.6.12f1)**, upgraded from 2020.1.11f1 in Dec 2026, with the Android modules installed.
  Unity can't downgrade a project, so don't open it in an older editor.
- **Git:** remote `origin` = `https://github.com/sza619/Ruby-Ammaser.git` (the owner's repo, standalone, not a fork);
  `upstream` = `https://github.com/Prajwal2001/Ruby-Ammaser.git` (co-developer, kept for history and credit; don't push there).
  `master` ends at `065cdee` (Nov 2020). Work happens on branch `mobile-controls`.
- **The Sept 2022 mobile-controls work** (joystick and left/right/jump buttons, `Controls.cs`, `ButtonHandler.cs`,
  `AxisTouchButton.cs`, `Assets/Standard Assets/CrossPlatformInput`, `Assets/joystick/`, new button sprites in
  `Assets/characters/`) and the 2019.4 → 2020.1 upgrade are committed as-is on `mobile-controls` ("WIP: 2022 mobile controls ...").
- **Git LFS is required.** `.gitattributes` stores PNG, WAV, DLL and other binaries in LFS, and the history has LFS pointers.
  Without `git lfs` installed, a clone has no art or sound. After cloning run `git lfs pull` and check a PNG opens.
- **Animation:** SpriterDotNet (`Assets/SpriterDotNet`) plays `.scml` animations from the Spriter tool. The player's Animator
  (`Assets/characters/Idle/idle_000.controller`) has only the bool `isWalking`. `PlayerController` also sets `isJumping` /
  `isFalling`, but only if they exist.
- **Input:** `PlayerController` (`Assets/Scripts/PlayerController.cs`) is the only player controller, in both levels. It reads
  keyboard (Input Manager) + on-screen buttons. The buttons are `Assets/Prefabs/TouchControls.prefab` (`TouchButton` →
  static `TouchInput`). The old `Controls`, `PlayerMovement`, `animControl` and Standard Assets CrossPlatformInput were
  removed. To rebuild the prefab and re-apply it to both levels, use the menu **Ruby Ammaser → Set Up Level UI**
  (`Assets/Editor/TouchControlsSetup.cs`, Edit mode only). The leftover `CROSS_PLATFORM_INPUT` / `MOBILE_INPUT` scripting
  defines are harmless.
- **Pause:** `pausemenu` toggles on Escape (= Android Back), on the on-screen pause button (`TouchInput.ConsumePausePressed`),
  and automatically when the app goes to the background (`OnApplicationPause`). Both levels use
  `Assets/Prefabs/PauseMenu.prefab`, made from level 1's pause canvas. Its sorting order 20 is above TouchControls (10), so
  the open menu blocks the game buttons. `PlayerController` ignores input while `Time.timeScale == 0`.
- **Ground check:** contact normals on the player's Rigidbody2D (solid colliders below the player, triggers ignored). The `ground`
  tag is the **deadly** floor (`characterdestroy` loads `lost scene`). The `groundcheck` child collider has tag `groundT` in
  level 2, which lets it collect rubies.
- **Tags:** `forJumping`, `CorrectRuby`, `WrongRuby`, `door`, `Vdoor`, `ground`, `groundT`.

### Scenes and flow
`OpeningScene` → `MainMenu` → (`HelpMenu` → `HelpMenu2` controls) → `LevelSelect` → `GameScene` (level 1) → `level 2 text scene` →
`GameScene 1` (level 2) → `level 3 text scene` → `GameScene 2` (level 3) → `won scene`. Dying loads `lost scene`. Scenes are loaded **by name**, in
`Assets/Scripts/*` (`maintogame`, `tonextlevel`, `togamescene1`, `tovictory`, `characterdestroy`, `restartbutton`, `backtomainmenu`, ...).

Level exits: `tonextlevel` (level 1 player, tag `door`) and `tovictory` (level 2 and 3 players, tag `Vdoor`: the last level goes to the won scene) derive from
`DoorExit`, which works with solid or trigger doors. All loads that must not run twice go through `SceneFlow.Load`.
The level 1 score carries into level 2 (`Scoredisplay.CarryScoreToNextLevel`). The `level 2 text scene` continues on a tap
or after 3 s (`togamescene1`). To remove the stray `walk_000` and give each player its exit script, use the menu
**Ruby Ammaser → Fix Level Flow** (`Assets/Editor/LevelFlowSetup.cs`).

### Game features (Dec 2026, step 2)
Most of these set themselves up **at runtime**, so the level scenes barely change. `GameBootstrap` (`Assets/Scripts/Game/`)
creates `GameAudio` (music + volume, kept across scenes) and `ScreenFader` (fades, used by `SceneFlow.Load`), and adds a
`LevelManager` to any scene that has a `PlayerController`. `LevelManager` adds `PlayerHealth` (3 hearts) + `GameHud` (hearts, ruby goal, timer),
places 2 `Checkpoint` flags on still `forJumping` platforms (unless the level already has some), adds `rubyscript` to every
`CorrectRuby` object (the help text says some obstacles are secretly rubies) and `FakeRuby` to every `WrongRuby` object, and builds
the `ParallaxLayer`s (the level's camera-child background, plus two layers of hills drawn in code). It also records stars and the best score in
`Progress` (PlayerPrefs) when `DoorExit` finishes the level. `characterdestroy` now calls `PlayerHealth.Hurt`. A wide `ground`
collider (the pit floor) sends the player back to the last checkpoint, and other hazards knock the player back. `camfollow` is smooth, looks ahead, stays
inside the level and shakes. Sprites and sound effects are generated in code (`ProcArt`, `GameAudio.Synth`), so they need no new asset files.
The menu **Ruby Ammaser → Set Up Game Features** (`Assets/Editor/GameFeaturesSetup.cs`) does the saved parts: it runs Fix Level Flow,
creates `LevelSelect.unity`, makes MainMenu's Start button open it, tags each `defectruby` as `WrongRuby`, moves level 2's start
to the left end, makes level 2's 9 untagged rubies real, marks the highest ruby per level `secret`, spaces out the pause menu,
adds invisible `TouchArea`s to small menu buttons, and sets the app icon and splash from `Assets/Branding/`.

Step 3 (Dec 2026) additions:
- **Ruby counts:** level 1 has 10 rubies with a target of 7; level 2 has 20 with a target of 15. The targets are in
  `Progress.Levels`, and the counts include the obstacles tagged `CorrectRuby`. The door is **always open** (owner's choice,
  Dec 2026): fewer rubies just earn fewer stars. The door sparkles when the target is reached.
- **Stars:** 1 for finishing (any ruby count; unlocks the next level), 2 for the target, 3 for every ruby. `Progress` has a
  save version (3) and a `Migrate()` step that recalculates old saves.
- **Player feel:** `PlayerVisual` (a child sprite) does squash, stretch and the hurt blink. The player's own SpriteRenderer is
  hidden, but the Animator still drives it.
- **Moving things:** `MovingPlatform` moves a kinematic Rigidbody2D and the player rides it. Ghosts (`GhostPatrol`) can be stomped.
  The platform, spider and ghost ranges are now Inspector fields, and their defaults are the old hard-coded values.
- **Level timer and tutorial:** each level is timed and the best time is saved. `TutorialHints` shows hints in level 1 until it
  has been finished once.
- **Feedback:** `Haptics` gives Android vibrations, and they can be turned off in Settings. Respawns fade through black.
- **Menus and HUD:** the main menu gets a Settings panel (`SettingsPanel`). The HUD shows a ruby icon next to the score.
  `FpsCounter` appears only in Development Builds.
- **Camera (`camfollow`):** keeps the player's feet 35% up the screen (above the touch buttons) in every level;
  `offset.y` is ignored while `frameByFeet` is on. Level edges count wide platforms (only the wide `ground` pit floor is
  skipped), and the camera can drop until the pit floor shows. Colliders on camera children (level 1's `bg-1` edge) are disabled.
- **Ruby pickup:** `rubyscript` / `FakeRuby` accept any player collider (`PlayerController.IsPlayer`), including level 1's
  untagged `groundcheck`. Obstacles tagged `CorrectRuby` get `HiddenRubyHint` (glint + "Hidden ruby!" label nearby).
  Fake rubies keep their near-real colour on purpose (owner's choice); their tells are a wobble and dark smoke wisps.
- **Level 2 is harder on purpose** (`Level2Extras`, runtime): 9 extra fake rubies, 3 plain rubies swapped for hidden-ruby cacti
  (the total stays 20), 2 extra ghosts, all ghosts 30% faster. Positions are tables in that file.
- **Deadly moving platforms** (tag `ground`) get a yellow outline (`LevelManager.MarkDeadlyPlatforms`).
- **If `LevelManager.Awake` throws, the whole level breaks** (no HUD, and the background hides everything with sorting order 0).
  This happened in level 2: its ruby spider has a 3D `CapsuleCollider`, which blocks adding 2D colliders. `AddPickupCollider` removes it.
- **Level 3, "Frozen Cavern"** (`GameScene 2`): 25 rubies, target 18, 4 checkpoints. The menu **Ruby Ammaser → Build Level 3**
  (`Assets/Editor/Level3Setup.cs`) makes it and its intro scene from the level 2 scenes plus a layout table in that file. It
  **replaces** the scenes, so after editing them by hand don't run it again. Art is in `Assets/characters/level3/`. New traps:
  `FallingIcicle`, `CrackingStone`, `BatPatrol` (stompable; keep bats
  low over solid ground, never over gaps: the player is 2.75 units tall and touches them on every jump). `LevelTheme` gives a level its own parallax hills.
- **The player has no friction** (`PlayerController.Awake`), so holding a direction against a platform's side doesn't stick. Its Rigidbody2D
  interpolates: without it the goblin stutters (looks blurry) on high-refresh PC screens.
- **Help screens** (`HelpMenu` = rules, `HelpMenu2` = controls) are built in code by `HelpScreen`, with picture cards. The menu
  **Ruby Ammaser → Set Up Help Screens** (`Assets/Editor/HelpScreenSetup.cs`) places it and its sprites. Targets come from `Progress.Levels`.
- **Level Select** uses `UiKit.Canvas(fitWhole: true)` (Expand) so it fits 20:9; Back is pinned bottom-left.
- **Level music:** levels play `Resources/LevelMusic` if it exists, otherwise the menu track.
- **Bot mode (demo)** (`DemoBot`, Dec 2026): Level Select's **BOT MODE** button turns it on for the run (cleared on the main
  menu). The bot presses the same `TouchInput` buttons as a player. Every physics step it simulates candidate moves about
  3 s ahead (walk, wait, jumps, "run-up or wait, then jump", "jump straight up, then steer") against every collider and
  mover (`MovingPlatform` via its rigidbody, `GhostPatrol`, `SpiderMovement`, `FallingIcicle.DangerZone`/`SafeFor`,
  `CrackingStone.SolidFrom`/`SolidUntil`). It sticks to a chosen run-up plan while it stays safe. While it drives, the hearts
  never drop below 1 and `LevelManager.Finish` doesn't save stars or best scores. A bottom-centre button hands control back.
  Taking over is remembered for the rest of the run (`DemoBot.PlayerHasControl`). On PC a move/jump key also takes over,
  and the button is deselected after a click, because Space is also UI Submit and would click it again.
  Tested: it finishes all three levels in about 3.5 minutes, usually with 0 to 2 hits.
- **Checkpoints** (`Checkpoint` → `PlayerHealth.SetCheckpoint(feet)`): the respawn point is lifted by the distance from the
  player's pivot to its lowest collider. (It used to be +1, which respawned the player half inside the platform.)
- **PC build:** the menu **Ruby Ammaser → Windows: Build PC** (`Assets/Editor/WindowsBuildSetup.cs`) builds
  `Builds/PC/Ruby Ammaser.exe` (about 110 MB). Without it the PC build is about 400 MB, because only the Android texture
  settings shrink and compress the large art. It copies each texture's Android size limit to a PC override (this changes the
  texture `.meta` files on the first run) and packs the data with LZ4HC. It switches the editor to Windows.
- **Docs:** `docs/device-testing.md`, plus `docs/privacy-policy.md` and `.html` (to be hosted somewhere for Google Play).

All 12 scenes are enabled in flow order, with `OpeningScene` at index 0. To reset the list, use the menu
**Ruby Ammaser → Set Build Scenes** (`Assets/Editor/BuildScenesSetup.cs`).

## Known problems to fix
Fixed so far: `UnityEditor` import, the two jump systems, keyboard-only animation, the GitHub plugin and `collab-proxy`, and
CrossPlatformInput (replaced by `PlayerController` + `TouchControls`), the on-screen pause button, and the missing level 2 pause menu.
1. Menu and pause-menu buttons are Unity's default 160×30 (in 960×540 reference units, about 4 mm tall on a phone). They may
   be too small for fingers. Check this on the device in Phase 4.
   The fix so far: invisible touch areas of at least 220×64 (see Set Up Game Features). Check them on the device.
2. The secret rubies are just the highest ruby in each level. Move them somewhere properly hidden.
3. Level 3's art was made with Gemini (`docs/level3-gemini-prompts.md`). The originals, cleaned pictures and the cleaning scripts are in
   `ruby-kit/` (next to this repo). Level 3 hasn't been tried on a phone yet.
4. `Assets/joystick/` (js.png, jsbg.png) isn't used by any scene. Keep it in case a joystick replaces the left/right buttons.

## Phases (do in order, checkpoint after each)

### Phase 1: secure the work (DONE Dec 2026, pushed to `sza619/Ruby-Ammaser`)
1. `git checkout -b mobile-controls`, then commit the 2022 changes as they are ("WIP: 2022 mobile controls + 2020.1 upgrade").
2. Decided: use the owner's existing repo `sza619/Ruby-Ammaser` as `origin`, keep Prajwal2001's as `upstream`, push both branches.
3. Add to `.gitignore`: `UserSettings/`, `*.apk`, `*.aab`, `*.keystore`, `*.jks`, `Builds/`, `.idea/`, `*.csproj`, `*.sln`.
4. Add a `README.md` covering what the game is, credits (sza619, Prajwal2001), how to open it, and how to build.

### Phase 2: upgrade Unity (DONE Dec 2026: removed `UnityEditor` from `PlayerMovement`, the GitHub plugin, `collab-proxy`, `ide.vscode`; flow play-tested)
5. Open in Unity 6 LTS from Unity Hub, accept the upgrade, and let the API Updater run.
6. Fix compile errors (`PlayerMovement` `UnityEditor` first). Update packages in Package Manager and remove dead ones.
7. Play every scene in the editor and fix anything broken (missing scripts, sprite or animation issues, TextMeshPro essentials import).
8. Commit: "Upgrade to Unity 6".

### Phase 3: mobile gameplay (DONE Dec 2026)
9. DONE: one player controller (`PlayerController`) + `TouchControls` prefab in both levels; touch and keyboard both work.
10. DONE: left/right at bottom-left, jump at bottom-right, pause at top-right, all inside a `SafeArea` panel.
11. DONE, with a deliberate change. `TouchControls` uses reference 1920×1080, match 0.5. The original canvases (menus, HUD,
    `PauseMenu`) were laid out for about 960×540 with Constant Pixel Size, so they use reference **960×540, match 0 (width)**.
    That keeps them looking as designed, and the Help screen's side buttons at x = ±387 stay on-screen at 4:3. Each scene's UI
    sits under a `SafeArea` child, and full-screen backgrounds stay outside it. Checked at 16:9, 20:9 and 4:3.
    To re-apply, use the menu **Ruby Ammaser → Set Up Mobile Screen** (`Assets/Editor/MobileScreenSetup.cs`).
12. DONE: landscape left/right only (Player Settings, set by Set Up Mobile Screen), 60 fps (`Assets/Scripts/GameSettings.cs`),
    and pause on `OnApplicationPause` (`pausemenu`).

### Phase 4: Android build
14. File → Build Settings: switch to Android and enable all 10 scenes in flow order.
15. Player Settings:
    - Company name and Product name "Ruby Ammaser"
    - **Package name**: ask the owner (e.g. `com.<name>.rubyammaser`); it can never change after publishing
    - Version `1.0`, Bundle Version Code `1`
    - **IL2CPP**, **ARM64** (+ARMv7 optional)
    - Minimum API 24+; target = highest installed
    - Icon from the game's ruby art
16. Keystore: the owner creates it in Publishing Settings and stores it **outside the repo** with a backup. Don't handle the passwords.
17. Build `Builds/RubyAmmaser.apk`. The owner installs it on their phone and reports issues. Iterate.
18. Optional Play Store: build `.aab`, target the API level Google currently requires, and use Play App Signing.

## Other material in the kit (one folder up)
- `extras/mobile-controls-test-project/`: the 2022 Unity 2019.4 sandbox where the touch controls were first tried. Use it for reference only.
- `extras/raw-art/`: the original character art and animation frames (Knight, Goblin parts and so on), plus `managerjs.cs`.
- `extras/old-windows-build-2020/`: the playable Nov 2020 Windows build. Run `Ruby Ammaser.exe` to see the intended behaviour.
