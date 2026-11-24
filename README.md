# HELIX CITY

A native Unity 6.0.23f1 exploration project with a 3 × 3 km metropolitan plan. Phase 5 develops the existing land with 317 polygon blocks, 298 local street links, four new civic landmarks and the Stormgate cargo quay.

The [Phase 6 record](Assets/HelixCity/Documentation/PHASE6.md) covers the Blender-to-Unity pipeline, imported humanoid, new vehicles and commercial avenue. The [Phase 5 record](Assets/HelixCity/Documentation/PHASE5.md) covers the street plan, six districts, screenshots, regression results and Android profiling route. The [Phase 4 record](Assets/HelixCity/Documentation/PHASE4.md) covers the coastline and bridge.

## Open and generate

1. Open this directory in Unity Hub with **Unity 6000.0.23f1**. Android Build Support, SDK, NDK and OpenJDK are installed for this Editor. Add iOS Build Support on macOS for iOS exports.
2. Unity resolves the pinned URP 17.0.3 and Input System 1.11.2 packages on first open.
3. First import runs `CityProjectBuilder.Generate`. It creates the URP renderer and pipeline, materials, 32 core building prefabs, the Downtown bootstrap, 51 additive building scenes and the build scene list. To regenerate, run **Helix → Generate Downtown**. Put hand-authored work outside the generated scenes and prefab directories.
4. Open `Assets/HelixCity/Scenes/Downtown.unity`, run **Helix → Validate Generated Project**, then press Play. Building sectors load asynchronously around the player. Generation happens in the Editor, not each game launch.
5. Change `Assets/HelixCity/Settings/World.asset` to change seed, movement, population counts or streaming distances, then regenerate. Core sectors are 100 m across. New districts group their building shells in 275 m cells.

Headless, with the Editor already installed:

```sh
unity run . --editor-path "$HOME/Applications/HelixUnity/6000.0.23f1/Unity.app" --timeout 900 -- -executeMethod CityProjectBuilder.Generate
unity run . --editor-path "$HOME/Applications/HelixUnity/6000.0.23f1/Unity.app" --timeout 600 -- -executeMethod CityProjectBuilder.Validate
```

`unity` in these commands is Unity's CLI. The Editor is installed at the path shown; adjust `--editor-path` if you install it elsewhere. A direct Editor invocation can instead use `-projectPath` with this directory and the same execution flags. Do not invoke generation against unsaved hand-authored scenes in batch mode.

## Controls

- WASD: move; Shift: sprint; Space: jump; hold right mouse button and drag: camera.
- Mobile: left-side drag joystick; right-side drag for camera (keep clear of buttons); Jump; Sprint toggle.
- At the call pedestal on the south side of Helix Tower, press E or tap **Observation Deck** to ride to the roof. Use the same control at the roof stop to return to the plaza.
- M or **Map** opens the metropolitan road map. Stormgate Bridge is highlighted. Tap to place a waypoint. Scroll or use + / − to zoom. Right drag pans.
- Follow the arterial east from the southeast corner of the original Downtown grid to walk across Stormgate Bridge.
- Development builds: F or panel toggles flight, Space ascends. The panel changes time, cloud/fog preset and quality, reports FPS/memory/sectors, saves/loads and returns to the plaza. Disable **Development Build** for release to exclude these controls. No combat or traversal powers are implemented.
- Saves use `Application.persistentDataPath/helix-save.json`; loads reject mismatched world seeds. Loading restores x/z on retained ground rather than an unloaded rooftop.

## Project scope

The bootstrap retains collision on terrain, local streets and Stormgate Bridge. Building detail streams asynchronously, with merged skyline meshes for distant sectors. The core has three enterable plaza shops, rooftop stairs and the Helix Tower lift. Vehicles follow the core and Stormgate routes. Five districts have an additional local vehicle and pedestrian loop.

The existing vehicle and character art is still in use. District interiors, service activity, detailed landmark art, higher speed streaming safeguards, and mobile performance tuning remain open. The Low, Medium and High presets control render scale, shadow distance, texture mip limit and frame cap. Phone performance requires on-device measurement.

## Asset workflow

Use metres, Y-up, stable pivots at ground level; apply transforms before FBX export. Keep source `.blend`/FBX and licences together. Import replacements into `Assets/HelixCity/Art`, create prefabs outside the generated directory, then integrate them in the generator. Use opaque glass, shared trim sheets/atlases and instanced repeated props. Start at 256–512 px for props, 512–1024 for normal assets and 1024–2048 for shared facades; profile before increasing. Pack metal/smoothness/AO as required by the selected URP shader; use normal maps selectively. Provide LOD meshes and accurate simplified wall/roof collision. Don't place a collider across a real lobby opening. Test Android ASTC/ETC2 and iOS ASTC support on chosen devices rather than assuming settings suit every phone.

## Mobile builds

Generate and validate first. Android Build Support, SDK, NDK and OpenJDK are installed in the Editor. The **Helix → Build Android Development APK** command switches to Android, selects IL2CPP/ARM64, includes the generated Downtown and sector scenes, and writes `Builds/HelixCity-Android.apk`. Development builds use the debug signing key and remain suitable for profiling. Configure a private keystore and release application identifier before distribution.

The Phase 6 development build is `Builds/HelixCity-Android.apk` (67 MB, package `com.helix.city`, minimum Android API 23, target API 35). The ARM64 APK uses Android debug signing. No physical phone was connected for installation or profiling. The [Phase 5 report](Assets/HelixCity/Documentation/PHASE5.md) includes a repeatable route and instructions for the on-device profiling logger.
