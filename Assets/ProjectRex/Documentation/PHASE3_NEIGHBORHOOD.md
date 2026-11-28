# Rudrapur Phase 3

Phase 3 adds a commercial and market art pass to the 180 m Bazaar Avenue showcase in `Rudrapur.unity`. The Phase 2 checkpoint is `fdba671`. The scene uses the existing road graph, district lookup, streaming tiles, left-hand traffic circuits, Phase 2 architecture and market layout.

## What is in the scene

- **Bazaar Avenue.** Twelve open shopfronts and two shuttered units cover fourteen business types. Displays use modeled merchandise, shallow interior shelving, recessed shop lighting and original English, Hindi and Telugu signs. The signs have not had native-speaker review.
- **Gulmohar Market.** The 24 existing stalls have stock across all ten original categories. Four residential buildings frame the vacant strip south of the court. Electrical cabinets and fixtures dress the service lane. New exterior building colliders load with the near tile.
- **Vehicles and traffic.** The rickshaw has a rounded cowl, canopy, two seats, three independently pivoted wheels and open sides. The motorcycle and scooter use updated suspension and fender geometry. The other six vehicles retain Phase 2 body designs. All nine have separate wheel meshes and two distance LODs. The main avenue circuit includes two-wheelers and slows for a timed junction signal. Complex turning and overtaking are outside this pass.
- **Weather and lighting.** Low, Medium and High controls use the existing quality settings. Monsoon intensity controls local particles, fog, surface dampness and the rain and thunder audio. Shallow curb puddles use the shared atlas and local probe reflections. Night lights use a distance-selected pool of up to four on Medium and six on High. Blender preview pedestrians and traffic are staged.
- **Rooftops.** The asset manifest records the two linked roof elevations, the approximately 0.7 m gap, landings, existing stair approaches, and candidate climb and grapple positions.

The Phase 3 pass adds 94,580 near and 4,980 far street triangles, including signs. Monsoon puddles add 560 near triangles. These are exported totals. Frame time and simultaneous visible geometry depend on camera, streaming, LOD thresholds and quality setting.

## Visual review

The packed Blender scene is `Tools/ProjectRex/Phase3/BazaarAvenue_Phase3.blend`. The image archive in `Screenshots/ProjectRex/Phase3` contains fourteen Blender views and a comparison using the original Phase 2 avenue entrance, market aisle and aerial cameras. The daytime, nighttime and monsoon images are authored renders. Gameplay capture requires the Unity Editor.

The broad aerial still contains the earlier ward context. The crowd in Blender uses posed character instances. The Unity scene still uses the earlier pedestrian wardrobe and animation system. Distinct civilian rigs, role-specific animation, the larger neighborhood build-out and district-specific traffic and market audio remain unfinished.

## Validation

The Rudrapur layout, Phase 2 mesh and clearance checks and the Phase 3 payload and scene-reference checks passed offline. Unity's Roslyn compiler compiled the project runtime and Editor assemblies against the installed references. Native shader import, prefab baking, Play Mode traffic and streaming, character movement, collision, rooftop access, APK generation and Android performance remain unverified.

The official Apple Silicon 6000.0.23f1 installer download is 4,956,862,759 bytes before unpacking. The Mac had 5.2 GiB free at the installer check and 3.0 GiB at the final verification. macOS still reports an invalid signature on the original Editor's bundled licensing client. There is no room for a clean side-by-side Editor installation. Once storage is available, use Unity Hub to install a clean copy and refresh the Personal license, then run **Project REX → Validate Rudrapur assets** in the fresh Editor. [Official 6000.0.23f1 release](https://unity.com/releases/editor/whats-new/6000.0.23f1) · [Unity Hub license management](https://docs.unity.com/en-us/hub/manage-license)

## Rebuild

From the repository root, run the generation commands below. Set `BLENDER` to the installed Blender executable. Archive generation uses Pillow.

```sh
export PYTHONDONTWRITEBYTECODE=1
"$BLENDER" -b --python-exit-code 1 -P Tools/ProjectRex/Phase3/build_neighborhood.py -- --geometry-only
swift Tools/ProjectRex/Phase3/draw_neighborhood_signs.swift \
  Assets/ProjectRex/Art/Phase3/Neighborhood.json \
  Assets/ProjectRex/Art/Phase3/NeighborhoodSignage.png
python3 Tools/ProjectRex/Phase3/bake_weather_audio.py
"$BLENDER" -b --python-exit-code 1 -P Tools/ProjectRex/Phase3/build_neighborhood.py
python3 Tools/ProjectRex/Phase3/package_review.py
python3 Tools/ProjectRex/verify_layout.py
python3 Tools/ProjectRex/Phase2/verify_showcase.py
python3 Tools/ProjectRex/Phase3/verify_neighborhood.py
```
