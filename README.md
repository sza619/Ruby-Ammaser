# Ruby Ammaser

A 2D platformer made in Unity. Collect the correct rubies, avoid the wrong ones, dodge the ghosts and spiders,
and reach the door. There are two levels.

It started in 2020 as a student project with a Windows build. The current work brings it to **Android**, with
on-screen touch controls.

## Credits
- **sza619** (Zain)
- **Prajwal2001**: co-developer. The original repo is [Prajwal2001/Ruby-Ammaser](https://github.com/Prajwal2001/Ruby-Ammaser).

## Branches
| Branch | What's on it |
|---|---|
| `master` | The finished 2020 Windows version |
| `mobile-controls` | Android work: touch controls and the Unity upgrade |

## Get the project
You need [Git LFS](https://git-lfs.com). All the images, sounds and DLLs are stored in LFS, so without it
the project opens with no art.

```sh
git lfs install
git clone https://github.com/sza619/Ruby-Ammaser.git
cd Ruby-Ammaser
git checkout mobile-controls
git lfs pull
```

## Open it
1. Install **Unity Hub** and an editor. The project is being upgraded to **Unity 6 LTS**; it was last saved with 2020.1.11f1.
2. In Unity Hub choose **Add → Add project from disk** and select this folder.
3. Open `Assets/Scenes/OpeningScene.unity` and press Play.

Unity creates `Library/` and the other cache folders on first open. Git ignores them.

## Build for Android
1. Install the Unity modules **Android Build Support**, **OpenJDK** and **Android SDK & NDK Tools** through Unity Hub.
2. Open **File → Build Settings**, switch the platform to **Android**, and check that every scene is enabled with `OpeningScene` first.
3. Build to `Builds/RubyAmmaser.apk`, then copy the APK to a phone and install it.

Keep the release keystore **outside this repo** and back it up. `*.keystore` and `*.jks` are git-ignored.

## Controls
| | Keyboard (editor/PC) | Touch (Android) |
|---|---|---|
| Move | ← → / A D | Left and right buttons (bottom-left) |
| Jump | Space | Jump button (bottom-right) |
| Pause | Esc | Pause button (top-right) or Back button; also pauses when the app goes to the background |
