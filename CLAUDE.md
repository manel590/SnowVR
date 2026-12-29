# SnowVR

Ski and snowboard game for Meta Quest 3. Unity 6000.7.1f1, URP (Forward, 4x MSAA), OpenXR + Meta XR SDK 210, IL2CPP ARM64, Vulkan. The owner does not write code: explain results in short, simple English.

## The most important thing to know

**The scene is made by code. Never edit `Assets/Scenes/Snow.unity` or anything in `Assets/Generated` by hand**: `Assets/Editor/SceneBuilder.cs` overwrites them, and they are not in git. To change the world, change the code and rebuild the scene. A fresh clone has no scene until you run the first command below.

## Commands (PowerShell, from the project folder)

| Command | What it does | Time on an i7-12700F |
|---|---|---|
| `.\Tools\unity.ps1 scene` | Compiles and rebuilds scene, meshes and materials | 1 min |
| `.\Tools\unity.ps1 edit` | Rule tests (physics, runs, shop), no graphics | 25 s |
| `.\Tools\unity.ps1 play [name]` | Plays the real game with a robot, saves pictures in `Screenshots/` | 2 min |
| `.\Tools\unity.ps1 apk` | Builds `Builds/SnowVR.apk` | 7-10 min |
| `python Tools\sheet.py Logs\s1.jpg 3 640 01 116` | Puts pictures whose names start with 01 and 116 on one sheet | |

- Close the Unity editor first: only one Unity can have the project open. Unity Hub must be running for the licence.
- Set `UNITY_EXE` if Unity is not in the default folder. Logs are in `Logs/`.
- After a change in `SceneBuilder`, `Props`, `Houses`, `MeshKit` or a shader, run `scene` before `play`.
- Before you say something works: run `scene`, `edit` and `play`, **and look at the pictures**.

## Where things are

`Assets/Scripts/Core` has the rules, with no scene objects, so tests can run them quickly:
- `RideSim.cs`: ski and board physics. `BodyReader.cs`: from head and hands to steering.
- `Mountain.cs`: the height of the ground at any place. `Track.cs`: the four colours. `Runs.cs`: the 24 runs, and where you can walk in the village.
- `RunPlan.cs`: jumps, rails, trees and rocks of a run. `LiftPath.cs`: ropes, towers and chairs. `Landmarks.cs`: houses, cafes, ski jump, gondola.
- `Shop.cs`, `Gear.cs`: outfits, coins, skis and boards. `Bot.cs`: the robot that tests ride with.

`Assets/Scripts/VR` is the player:
- `Game.cs`: the whole flow (village, lift, ride, back). Start reading here.
- `Body.cs`: headset and controllers. `Comfort.cs`: against motion sickness. `Pace.cs`: measures pictures a second and makes the picture simpler when needed.
- `Lodge.cs`, `Panel.cs`: signs and menus. `Ears.cs`: sound.

`Assets/Scripts/World` is what you see: `World.cs` (draws trees, poles and houses in groups), `Props.cs` and `Houses.cs` (shapes), `MeshKit.cs` (tools to make shapes), `Lift.cs`, `Rider.cs`, `Weather.cs`, `SnowFx.cs`.

`Assets/Scripts/Online`: `Net.cs` (what friends see) and `NetLink.cs` (Unity Relay rooms). `Assets/Tests`: `RidingRules.cs` and `GameTests.cs`. `Tools/*.py` make the sounds, skies, trees, mountains, stone and map.

Down the mountain is +z: the runs start near z = 0 and the village is at the bottom.

## Rules that matter

**Motion sickness is the biggest open problem.** Early players got very sick, and the newest version has not been checked by many people yet.
- Never turn or shake the view by yourself. The right stick turns in one quick step.
- Hide every jump of the view with `Comfort` fades.
- Bumps go through `Knees()` in `Game.cs`, so only a part reaches the eyes.
- Keep `NothingMakesYouSick` passing.

**The Quest is weak.** `SmoothOnTheQuest` fails above 450k triangles while riding, 620k in the village, or 520 draws. Do not raise the limits: make shapes simpler far away, like `Houses.Make(kind, simple)` and `Town.Draw`. The target is 72 pictures a second.

**Online:** everybody in a room must have the same version. If you change a message in `Net.cs`, also raise `Version` at the top of that file. `Mountain`, `RunPlan` and `Landmarks` must give the same result on every headset, so use only seeded random numbers there.

**Player wishes:** free skiing with no scores or timers, a real ski resort, soft round shapes, holding the left grip moves you, coins are earned and never bought with real money.

## Do not

- Do not commit keys, tokens or `.apk` files. `DevAgentSettings.asset` is ignored on purpose because it has a token.
- Do not add art or sounds unless the licence allows games that are sold. Add everything to `CREDITS.md`.
- Do not use the names or logos of real resorts or brands.
- Do not change the Unity Cloud project ID: the online rooms need it, and another game of the owner uses the same one.

## Not done yet

There is no signing key for the store: APKs use Unity's debug key. An APK built on another computer has another debug key, so uninstall the old game from the headset first (this deletes saved coins). See `ROADMAP.md` for ideas.
