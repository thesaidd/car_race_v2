# Gece Hattı

Night street racing for Windows PC. Unity 6 (6000.3 LTS), HDRP, C#. The city is called Neon Merkez. In-game text is Turkish.

> **State of testing:** the project was written on a machine without a Unity editor. The C# compiles against Unity's published 6000.3 sources and the driving, AI, police and rules pass headless tests. In the real editor HDRP failed to start and the Game view stayed black. A repair command is written, but **nobody has confirmed a rendered picture in Unity yet**. Use the checklist below. Details are in [PROJECT_STATUS.md](PROJECT_STATUS.md).

## First run

1. Install Unity Hub, sign in, and activate a licence (Personal is enough).
2. In Hub, open **Installs > Install Editor** and install **6000.3.31f1** (or another 6000.3 patch). No extra modules are needed to play in the editor.
3. In Hub, open **Projects > Add > Add project from disk** and pick this folder (the one with `Assets`, `Packages` and `ProjectSettings`).
4. Open the project. The first import takes a while: HDRP is downloaded and its shaders are compiled.
5. The project builder then starts by itself. It creates the HDRP quality assets, materials, prefabs, audio mixer and the three scenes. If the scenes do not appear, run **Gece Hattı > Build Project**.
6. When the Console says `project built`, the `Bootstrap` scene is open. Press **Play**.
7. Commit the new `.meta` files, `Assets/Generated`, `Assets/Scenes`, `ProjectSettings` and `Packages/packages-lock.json`.

### If the first open fails

- **Unity offers Safe Mode, or the `Gece Hattı` menu is missing:** a script did not compile. Unity then runs none of the project's editor code, so no scenes, prefabs or materials are created. Start with the first red line in the Console, because later ones often follow from it.
- **The Console says `the build stopped at '...'`:** the scripts compiled, but the builder failed at that step. The red line below it gives the cause. After the fix, run **Gece Hattı > Build Project**.
- **The Game view is black**, or the Console shows `EncodeBC6H`, `Value was Null` or `Host type is not matching any asset type`: run **Gece Hattı > Repair HDRP and Rebuild Project**. It imports damaged HDRP package files again, fills the HDRP Global Settings, starts the pipeline, rebuilds the three scenes and puts them in the build list. The builder never runs before that check passes. If it reports files that still cannot be loaded, close Unity, delete the project's `Library` folder (Unity recreates it) and open the project again.
- **The full log** is `%LOCALAPPDATA%\Unity\Editor\Editor.log`, also under **Open Editor Log** in the Console window's menu.
- **Harmless:** the HDRP Wizard window at start, which can be closed, and a yellow line saying that the `HDRP Global Settings Asset` has been created for you.

Do not edit the generated scenes by hand. **Build Project** overwrites them. Change the builders in `Assets/Editor` instead.

Batch mode, with the editor closed:

```bash
Unity.exe -batchmode -projectPath . -executeMethod GeceHatti.EditorTools.ProjectBuilder.Batch -logFile build.log
```

A Windows player comes from **Gece Hattı > Build Windows Player** and is written to `Builds/Windows`.

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Throttle / brake, reverse | W / S or arrows | RT / LT |
| Steer | A / D or arrows | Left stick |
| Handbrake | Space | A |
| Nitro | Shift | B |
| Next camera (chase, close, hood, cockpit) | C | D-pad up |
| Look back (hold) | B or V | Left stick press |
| Shift up / down (manual gearbox) | E / Q | RB / LB |
| Put the car back on the road | R | D-pad down |
| Interact (enter garage) | F or Enter | Y |
| Pause, settings, start an activity | Esc or P | Start |

Wheels that appear as a generic joystick have default bindings in `Assets/Settings/GeceHatti.inputactions`. Axis names differ per wheel, so expect to rebind. There is no force feedback.

## What is in it

- **Cars:** Poyraz GT (AWD), Lodos RS (RWD drift), Karayel V12 (supercar). Handling modes: Arcade, Balanced, Simulation.
- **Activities:** free roam, 2-lap race against 5 rivals, 3-lap time trial, police escape.
- **Garage:** three bays, buying, paint, four upgrade types, repair.
- **Parking:** drive slowly into a marked bay, straight and inside the lines, and stop.
- **Save file:** `profile.json` in Unity's persistent data folder, with a backup. **Gece Hattı > Delete Save File** resets it.

## Manual checklist

First open
- [ ] Console has no errors after import and after `project built`
- [ ] `Bootstrap` shows the self check with every line passed, then opens the garage
- [ ] Test Runner: EditMode and PlayMode tests pass

Driving
- [ ] Each of the three cars drives, brakes, reverses, drifts with the handbrake and uses nitro
- [ ] Keyboard and gamepad both work; steering stays analog on the stick
- [ ] Headlights are at the front, wheels touch the road, nothing is mirrored or floating
- [ ] Arcade, Balanced and Simulation feel different

Cameras
- [ ] C cycles chase, close, hood, cockpit; B looks back
- [ ] Cockpit: wheel follows steering, needles, digital speed, gear, nitro bar and warning lights update, mirror shows the road behind (High and Ultra)

City and activities
- [ ] Race: countdown, checkpoints, position, lap count, result screen
- [ ] Time trial: lap times and best lap saved
- [ ] Police: siren and heat levels, roadblock at high heat, escape and arrest both work
- [ ] Traffic stops at red lights and does not pile up
- [ ] Parking reports too fast, crooked, outside the lines and success

Garage and saving
- [ ] Buy, select, paint, upgrade and repair; restart the game and everything is still there

Look and speed
- [ ] Night is readable, neon is not blown out, wet road reflects
- [ ] Dry, wet, rain and fog weather settings work
- [ ] All four quality levels switch without errors; note the frame rate of each

## Checks without Unity

Driving, AI laps, traffic, police and rules (needs .NET 8). Replace `drive` with `city`, `race`, `traffic`, `rules`, `police` or `test` (all):

```bash
dotnet run -c Release --project Tools/Headless -- drive
```

`Tools/UnityCompileCheck` compiles all assemblies against Unity's public source repositories. Usage is at the top of its `Program.cs`.

## Folders

| Folder | Content |
|---|---|
| `Assets/Scripts/Core` | Physics, city plan, AI, police, race, parking and profile rules. No scene access. |
| `Assets/Scripts/Game` | Unity components, UI, cameras, effects, audio |
| `Assets/Editor` | Import rules and the project builder |
| `Assets/Tests` | EditMode tests and PlayMode smoke tests |
| `Assets/Art/Source` | Blender, Krita and Audacity sources |
| `Assets/Art/{Models,Textures,Audio}` | Exports used by the game |
| `Tools/Pipeline` | Scripts that generate the art, see its [README](Tools/Pipeline/README.md) |
