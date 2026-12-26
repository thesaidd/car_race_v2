# Art pipeline

**All current art is procedural.** Python scripts generated the models, texture layers and sounds. Blender, Krita and Audacity were run by script to store the sources and export the files. Nobody modelled, painted or mixed anything by hand, and nobody has listened to the audio.

| Tool | Version used | Sources | Exports |
|---|---|---|---|
| Blender | 4.0.2 | `Assets/Art/Source/Blender/Files~` | `Assets/Art/Models/*.fbx` |
| Krita | 5.2.2 | `Assets/Art/Source/Krita/*.kra` | `Assets/Art/Textures/*.png` |
| Audacity | 3.4.2 | `Assets/Art/Source/Audacity/*.aup3` | `Assets/Art/Audio/*.wav` |

`Files~` ends with a tilde so that Unity skips it. Otherwise Unity starts Blender for each `.blend` and reports errors where Blender is not installed.

Running a script overwrites the source files as well as the exports. Once a source has been edited by hand, export from the tool instead.

## Blender

One car, all cars, or all props:

```bash
blender -b -P Tools/Pipeline/blender/cars.py -- poyraz_gt
```

```bash
blender -b -P Tools/Pipeline/blender/cars.py
```

```bash
blender -b -P Tools/Pipeline/blender/props.py
```

Rules for a handmade replacement: metres, FBX with -Z forward and Y up so the nose faces +Z in Unity, and the same file name, child names (`Body_LOD0..2`, `Wheel_LOD0/1`, `Caliper`; `<Name>_LOD0/_LOD1` for props) and material slot names. Unity assigns its HDRP materials by slot name.

## Krita

Generate the layers, then let Krita build the `.kra` files and export the PNGs:

```bash
python3 Tools/Pipeline/krita/textures.py /tmp/gh_layers
```

```bash
PYTHONPATH=Tools/Pipeline/krita kritarunner -s gh_krita_build -f run /tmp/gh_layers "$PWD"
```

`kritarunner` needs PyQt5 and may need the script copied to Krita's `pykrita` folder.

File name endings set the import: `_Normal` is a normal map, `_Mask` is linear data (R metallic, G occlusion, A smoothness), everything else is colour.

## Audacity

Synthesise the raw sounds, start Audacity with `mod-script-pipe` enabled, then build the projects:

```bash
python3 Tools/Pipeline/audacity/synth.py /tmp/gh_raw
```

```bash
python3 Tools/Pipeline/audacity/audacity_build.py /tmp/gh_raw "$PWD"
```

## Next assets to make by hand

Blender, in this order:
1. `Cars/poyraz_gt`: body with real panel gaps, lamp internals and grille; keep the wheel positions
2. `Cars/cockpit`: separate interiors per car, starting with the dashboard and steering wheel
3. `Cars/lodos_rs` and `Cars/karayel_v12`
4. Two or three hero buildings for the downtown blocks, and a second civilian car

Krita:
1. `Surfaces/Road_*`: painted cracks, patches and oil stains
2. `Signs/BillboardAtlas` and `Signs/GraffitiAtlas`: original artwork
3. `Facades/Facade0..3`: dirt, balconies and window variety
4. `Dashboard/GaugeSpeed`, `GaugeRpm` and `CenterScreen`

Audacity:
1. `Engine/*_{idle,low,high}`: seamless loops from your own recordings or CC0 sources
2. `Tires/tire_skid_loop` and `tire_wet_loop`
3. `Impacts/*`
4. `Ambience/city_loop`, `rain_loop` and `rain_roof_loop`
