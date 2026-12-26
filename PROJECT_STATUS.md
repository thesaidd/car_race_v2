# Project status

Last updated 2026-12-26.

## Tools

| Tool | Version | Path | Note |
|---|---|---|---|
| Unity | 6000.3.31f1 (target) | not installed | The build machine was a Linux container without an editor or GPU |
| HDRP | 17.3.0 | `Packages/manifest.json` | Resolved by Unity on first open |
| Blender | 4.0.2 | `/usr/bin/blender` | Run by script |
| Krita | 5.2.2 | `/usr/bin/krita` | Run by script |
| Audacity | 3.4.2 | `/usr/bin/audacity` | Run by script |
| .NET SDK | 8.0.134 | `/usr/bin/dotnet` | Headless tests and compile check |

## Verified

- All five C# assemblies compile with 0 errors and 0 warnings against Unity's public 6000.3 sources (engine reference, HDRP and Core RP from the 6000.3 branch, Input System), each with only the references its `.asmdef` declares
- `Effect.shader` compiles in both stages, with and without GPU instancing, with DXC against the HDRP includes
- `GeceHatti.uss` passes Unity's own style sheet importer, run outside the editor
- 133 headless checks pass: acceleration, braking, cornering and drifting of each car in each handling mode; AI laps in dry and wet; race, parking and save rules; traffic; police pursuit
- Models re-import into Blender with the right scale and direction

## Not verified

- The HDRP repair described in "Black Game view"
- A clean open in Unity, the project builder, a player build and playing. See "First open" below
- Everything visual in HDRP: exposure, bloom, reflections, fog, materials, UI layout
- Frame rate at any quality level
- How the driving feels, how the audio sounds, and any gamepad or wheel hardware
- The EditMode and PlayMode tests compile (with a stub for the Unity test attribute) but have never run

## First open

The first open in Unity reported Console errors. Their text is not recorded here, so the fixes below come from checking the project against Unity's source.

| Problem | Effect | State |
|---|---|---|
| The EditMode test assembly used HDRP types without referencing HDRP | Compile errors `CS0234` and `CS0246` in `ProjectTests.cs`. Unity then loads no editor code, so the project builder and the menu are missing | Fixed |
| The builder read settings files that may not be on disk yet | The builder could stop at its first step | Fixed |
| Default quality levels pointed past the four levels the builder keeps | A player could start at an invalid quality level | Fixed |
| Imported car models could keep a second LOD group while being assembled | Possible warnings during the build | Fixed |
| A prop that was knocked over and reset ignored the car that hit it | The same car drove through it afterwards | Fixed |

Earlier versions of this file claimed 0 compile errors before the first row was fixed. That was wrong for the test assembly: the compile check was given its references by hand. It now reads them from the `.asmdef` files.

## Black Game view

Reported from Unity 6000.3.31f1. The cause below is read from Unity's and HDRP's source. The repair has not been run in Unity.

1. HDRP `.shadergraph` package files were in Unity's import cache without a shader in them. That is what `Host type is not matching any asset type` means. The files themselves are fine: every resource path that HDRP 17.3.0 asks for exists in the package.
2. Unity fills HDRP's resource groups field by field and stops a whole group at the first file that fails. In the runtime shader group `DefaultFogVolume.shadergraph` comes before `EncodeBC6H.compute`, so the latter stayed empty in the HDRP Global Settings asset.
3. The `HDRenderPipeline` constructor asserts on that empty field. No pipeline exists, so nothing is drawn.
4. The project builder did not check any of this, and it wrote the build list only as its last step. A failure on the way left the scenes out.

Why the import cache was wrong is not proven. The likely reason is the compile error in the next section: Unity cannot load the Shader Graph importer while scripts fail to compile. The repair prints which importer produced each damaged file, which settles it.

| Change | Where |
|---|---|
| Check, import again, fill or recreate the global settings, start the pipeline | `Assets/Editor/HdrpRepair.cs` |
| Menu command, builder waits for a working HDRP, scenes listed after each one is built | `Assets/Editor/ProjectBuilder.cs` |
| Full shadows, distance shadowmask and high quality lightmap encoding | `Assets/Editor/ProjectSetup.cs` |
| The self-check tests that the pipeline runs, not only that an asset is assigned | `SelfCheck.cs`, `BootScene.cs` |
| Tests for HDRP resources and pipeline start, and a Play mode test that fails on a black picture | `Assets/Tests` |

## Milestones

"Written" means the code and data exist and pass the checks above.

| Milestone | State |
|---|---|
| 1. HDRP foundation, input, four quality levels, bootstrap | Written, needs Unity |
| 2. Vehicle physics, three cars, effects | Written, physics tested headless |
| 3. Cameras and cockpit | Written, needs Unity |
| 4. Neon Merkez, race track, traffic lights, weather | Written, layout and geometry tested headless |
| 5. Garage, upgrades, parking, saving | Written, rules tested headless |
| 6. Rivals, traffic, police | Written, tested headless |
| 7. Art and audio pipeline | Working, all content procedural |
| 8. HUD, menus, settings | Written, needs Unity |

## Remaining

1. In Unity run **Gece Hattı > Repair HDRP and Rebuild Project**, press Play in Bootstrap and fix whatever the Console still shows
2. Run the test assemblies and the manual checklist in the README
3. Tune exposure, neon and lamp brightness on a real display
4. Profile Low on a mid-range PC, then set the lamp, shadow and traffic budgets in `QualityManager`
5. Replace procedural art and audio in the order given in `Tools/Pipeline/README.md`

## Known limitations

- One track, one city, one generic cabin shared by the three cars
- Damage lowers engine power (down to 60 %) and costs money to repair; bodies do not deform
- Cinemachine is not used. A small custom rig handles the cameras
- No force feedback and no rebinding screen
- The audio mixer is created through an internal editor class. If that fails, volumes still work without mixer groups
