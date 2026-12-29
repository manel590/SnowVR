# SnowVR

A ski and snowboard game for Meta Quest 3, made with Unity. You start in a mountain village, walk to one of 24 chairlifts, ride up and ski down. Friends can join online with a room code.

![The village](Pictures/new_1_village.jpg)

## Get it running

You need Windows and about 25 GB of free space.

1. Install **Unity 6000.7.1f1** with Unity Hub. Add **Android Build Support** with OpenJDK and the Android SDK & NDK tools.
2. Install Python 3 with `numpy` and `pillow` (for the test summaries and the art scripts).
3. Clone this repo, and open Unity Hub so that your licence is active.
4. **Build the scene first.** The scene and its meshes are not in the repo, because code makes them:

   ```powershell
   .\Tools\unity.ps1 scene
   ```

   The first time is slow, because Unity downloads its packages and imports everything.
5. Open the project in Unity and open `Assets/Scenes/Snow.unity`, or build the headset version:

   ```powershell
   .\Tools\unity.ps1 apk
   ```

   The file is `Builds/SnowVR.apk`. Install it with Meta Quest Developer Hub.

Press Play in Unity without a headset and the arrow keys act as your body.

## Work on it with Claude

Open Claude Code in this folder. It reads [CLAUDE.md](CLAUDE.md) by itself, which explains the code, the commands and the limits.

## Who may use this

You can look at the code here, but all rights to the game are reserved: please don't copy, publish or sell it. The free art, font and people models keep their own licences, see [CREDITS.md](CREDITS.md).

## More

- [HOW-TO-PLAY.md](HOW-TO-PLAY.md): the controls
- [ROADMAP.md](ROADMAP.md): ideas for later
- [CREDITS.md](CREDITS.md): where the art comes from, and the licences
