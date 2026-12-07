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
- **Animation:** SpriterDotNet (`Assets/SpriterDotNet`) plays `.scml` animations from the Spriter tool, plus Unity Animator bools
  `isWalking` / `isJumping` / `isFalling`.
- **Tags:** `forJumping`, `CorrectRuby`, `WrongRuby`, `door`, `Vdoor`, `ground`, `groundT`.

### Scenes and flow
`OpeningScene` → `MainMenu` → (`HelpMenu` → `HelpMenu2` controls) → `GameScene` (level 1) → `level 2 text scene` →
`GameScene 1` (level 2) → `won scene`. Dying loads `lost scene`. Scenes are loaded **by name**, in
`Assets/Scripts/*` (`maintogame`, `tonextlevel`, `togamescene1`, `tovictory`, `characterdestroy`, `restartbutton`, `backtomainmenu`, ...).

All 9 scenes are enabled in flow order, with `OpeningScene` at index 0. To reset the list, use the menu
**Ruby Ammaser → Set Build Scenes** (`Assets/Editor/BuildScenesSetup.cs`). Level 1 (`GameScene`) uses `Controls`;
level 2 (`GameScene 1`) still uses `PlayerMovement` + `animControl`.

## Known problems to fix
1. `Assets/Scripts/PlayerMovement.cs` has `using UnityEditor;`, which breaks every player build. Remove it.
2. **There are two jump systems.**
   - `PlayerMovement.Jump()` reads `Input.GetButtonDown("Jump")` inside `FixedUpdate`. That misses presses, and on-screen buttons never trigger it.
   - `Controls.cs` reads `CrossPlatformInputManager` (works with the touch buttons) and also applies `AddForce`.
   - Merge them into one player controller: read input in `Update`, apply physics in `FixedUpdate`, and use a proper ground check
     instead of `velocity.y == 0`. Keep the ruby-pickup trigger logic from `PlayerMovement`.
3. `animControl.cs` drives animation from the keyboard (`Input.GetKey(LeftArrow/A/...)`), so it won't react to touch. Drive it from the
   same horizontal input value as the controller.
4. `pausemenu.cs` uses `KeyCode.Escape`. On Android that's the Back button, which is fine to keep. Also add an on-screen pause button.
5. `Assets/Plugins/GitHub/` (the old "GitHub for Unity" extension) and the package `com.unity.collab-proxy 1.3.9` are outdated.
   Remove both if they cause errors after the upgrade.
6. The Standard Assets CrossPlatformInput package dates from 2015–2018. If it causes trouble in Unity 6, replace it with the Input System
   package's `OnScreenStick` / `OnScreenButton`, and set Active Input Handling = Both during the transition.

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

### Phase 3: mobile gameplay
9. One player controller (see problems 2–3). Make sure touch buttons and the keyboard both work, so it can still be tested in the editor.
10. Lay out the touch UI in game scenes: left/right (or joystick) at bottom-left, jump at bottom-right, pause at top-right.
    Buttons at least about 15 mm, inside the safe area.
11. Every Canvas: Canvas Scaler = *Scale With Screen Size*, reference 1920×1080, match 0.5. Check 16:9, 19.5:9 and 4:3.
12. Lock orientation to Landscape Left/Right, set `Application.targetFrameRate = 60`, and pause on `OnApplicationPause`.
13. Commit after each working piece.

### Phase 4: Android build
14. File → Build Settings: switch to Android and enable all 9 scenes in flow order.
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
