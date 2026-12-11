# Device testing checklist

Use this before every release build. Test on **one cheap phone** (2–3 GB RAM, Android 8–10) and, if possible,
one phone with a notch or punch-hole camera.

Build with **Development Build** ticked first: an fps counter appears in the bottom-left corner
(green 55+, yellow 30–55, red below 30). Do the final check with a normal (non-development) build.

## Speed
- [ ] Both levels stay green (55+ fps) while walking, jumping and collecting rubies.
- [ ] No hitch when a ruby sparkles, when the screen shakes or when you respawn.
- [ ] Scene fades are smooth; loading a level takes under ~3 seconds.

## Screen
- [ ] Rotate the phone: the game stays landscape and flips between left and right landscape.
- [ ] Nothing important is hidden behind the notch, rounded corners or the gesture bar (buttons, hearts, score, pause).
- [ ] Text is readable at arm's length (HUD line under the hearts, level select cards, results banner).

## Touch
- [ ] Left, right and jump can be pressed at the same time (walk + jump).
- [ ] A quick tap on JUMP gives a small hop; holding it gives a full jump.
- [ ] Every menu button is easy to hit with a thumb on the first try (main menu, help, pause, lost, won, level select, settings).
- [ ] Volume sliders can be dragged with a thumb.

## Android buttons and interruptions
- [ ] Back during a level opens the pause menu; Back again resumes.
- [ ] Back on level select goes to the main menu; Back with Settings open closes it.
- [ ] Press Home during a level, come back: the game is paused.
- [ ] Take a phone call / alarm during a level: paused afterwards, music comes back.
- [ ] Lock and unlock the screen during a level: paused.

## Sound and vibration
- [ ] Music plays without restarting between menus; it doesn't double up.
- [ ] Music and Sound sliders work and are remembered after closing the app.
- [ ] Phone on silent/vibrate: no sound plays (Android handles this for media volume).
- [ ] Vibration on hurt and stomp; turning it off in Settings stops it.

## Game flow
- [ ] Level 1 → level 2 intro (tap or wait 3 s) → level 2 → level 3 intro → level 3 → won screen. Score carries over.
- [ ] The door works with any number of rubies: below the target = 1 star, target = 2, every ruby = 3.
- [ ] Losing all hearts → lost screen → Restart retries the same level.
- [ ] Falling into the pit → fade → back at the last checkpoint flag, standing on the platform (not sunk into it).
- [ ] Level 3: icicles shake before they fall, cracked stones drop about a second after landing and come back, bats can be stomped, spiked platforms hurt.
- [ ] Bot mode: Level Select → BOT MODE: ON → PLAY. The goblin plays all three levels by itself to the won screen
      (it can lose hearts but never the last one). The bottom button hands control back and forth. Stars are not saved.
- [ ] Bot mode doesn't make the phone hot or drop below ~55 fps (it simulates moves ahead every physics step).
- [ ] Level select: each level is locked until the one before is finished; stars, best rubies and best time shown after.
- [ ] Settings → Reset progress (tap twice) clears stars and locks levels 2 and 3 again.
- [ ] Close the app fully and reopen: stars and settings are still there.

## Install and update
- [ ] App icon and name look right on the home screen and in the app drawer.
- [ ] Splash screen shows the Ruby Ammaser logo.
- [ ] Install a new build over the old one: progress is kept.
