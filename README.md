# HELIX CITY

Native Unity project for the first 400 × 400 metre Downtown exploration slice. It now opens and runs in Unity 6.0.23f1, with generated scenes and prefabs, passing layout validation, and a passing Editor Play Mode smoke run. It is a procedural game-graphics prototype that still needs production art and testing on real phones.

The Phase 3 pilot rebuilds the Switchback Records and Quay Market façades with reusable mesh assets and scanned surface textures. It adds branched trees with three LODs, depth-tested signs, and a playable observation lift. See the [Phase 3 record](Assets/HelixCity/Documentation/PHASE3.md) for regeneration, captures, and regression results. The [Phase 2 record](Assets/HelixCity/Documentation/PHASE2.md) documents the earlier street and shoreline pass.

## Open and generate

1. Open this directory in Unity Hub with **Unity 6000.0.23f1**. Android Build Support, SDK, NDK and OpenJDK are installed for this Editor. Add iOS Build Support on macOS for iOS exports.
2. Unity resolves the pinned URP 17.0.3 and Input System 1.11.2 packages on first open.
3. First import runs `CityProjectBuilder.Generate`. It creates the URP renderer/pipeline, configuration, materials, 32 building prefabs, Downtown scene, 16 additive sector scenes and build scene list. If generation fails, fix the Console error and run **Helix → Generate Downtown**. Generated scenes, materials and prefabs are replaceable outputs; put hand-authored work elsewhere.
4. Open `Assets/HelixCity/Scenes/Downtown.unity`, run **Helix → Validate Generated Project**, then press Play. Building sectors load asynchronously around the player. Generation happens in the Editor, not each game launch.
5. Change `Assets/HelixCity/Settings/World.asset` to change seed, movement, population counts or streaming distances, then regenerate. The current generator uses fixed 100 m sectors.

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
- M / Map button: map of the actual Downtown road and building layout. Tap to place a waypoint. Scroll / + / − zoom; right mouse drag pans. Full six-district geography is not implemented.
- Development builds: F or panel toggles flight, Space ascends. The panel changes time, cloud/fog preset and quality, reports FPS/memory/sectors, saves/loads and returns to the plaza. Disable **Development Build** for release to exclude these controls. No combat or traversal powers are implemented.
- Saves use `Application.persistentDataPath/helix-save.json`; loads reject mismatched world seeds. Loading restores x/z on retained ground rather than an unloaded rooftop.

## Implemented source

| Area | Current implementation |
| --- | --- |
| Layout | Seeded plots; connected grid roads; reserved park/plaza; footprint validation |
| Architecture | Nine tower silhouettes across three structural families; variable real-scale footprints/heights; three walk-in, furnished shops with roof stairs; 300 m stepped Helix landmark; solid wall/roof collision; surface metadata |
| Rendering | URP; facade reflection/window shader; day and night interiors; custom twilight sky and animated shoreline water; shared car paint; static building batching and two LOD levels |
| Exploration | CharacterController walk/run/jump/gravity; touch and keyboard input; orbit camera sphere casts |
| Population | Two disjoint looping routes; five low-poly vehicle models; six animated skinned pedestrians; ten curbside parked cars; traffic obstacles and three-color synchronized signals |
| Streaming | Sixteen additive building scenes; distance hysteresis and two-second velocity prediction; serialized async loads; retained roads/ground/population |
| Navigation | Layout-derived minimap/full slice map, waypoint selection/clear/distance, zoom and desktop pan |
| Environment | Clock-driven sunlight/fog/window emission; clear and overcast lighting presets; three rendering quality presets |
| Persistence | Position, seed compatibility, clock, quality, waypoint; no full-world serialization |

These describe source behavior. Unity compiled and generated the scenes successfully. The Editor smoke run exercises startup, movement, jumping, map toggling, traffic, pedestrians, clock progression, rendering and sector streaming. It does not replace hands-on visual checks or phone profiling.

## Validation status

Environment: Unity 6000.0.23f1, arm64 macOS. Generated seed 17321: 32 building prefabs, 16 additive sectors and 17 enabled build scenes. Static validation passed for 100 deterministic layouts, all building prefabs and the scene list. The Editor Play Mode smoke run passed 12 checks and saved a camera capture at `Logs/DowntownCamera.png`. The Android development APK was built and its package metadata, archive integrity and v1/v2 signatures verified. No phone was connected during validation.

See [the validation procedure and run record](Assets/HelixCity/Documentation/VALIDATION.md). Layout and prefab validation catches static defects but does not substitute for hands-on checks and device profiling.

## Known limitations and next work

The procedural art is temporary. The custom mobile facade shader, nine tower silhouettes, furnished shops, five vehicle models, seven rigged civilian variants, animated movement, dynamic estuary sky and shoreline water provide an initial game-graphics base, while the slice still needs production asset polish. It has no external asset imports or finished vegetation. Vehicles use generated low-poly meshes and pedestrians use generated skinned meshes with lightweight stride cycles. Cars turn sharply and are not driveable. Traffic has no dynamic route selection, physics response or lane changes. Pedestrians do not react to obstacles/player or cross roads. Exterior-only buildings have visual door panels, no enterable lobbies. The three plaza shops have open entrances, furnished walkable interiors and exterior rooftop stairs. The ordinary tower roofs still require development flight. Wall climbing is not implemented.

The ocean has a low-cost animated water shader and a square shoreline with basic waterfront props. Terrain contours, wave displacement and curved coast shaping remain unfinished. No terrain blending, bridges, curved roads, six-district world, underground system, rain, audio, destruction, pooling or occlusion bake is implemented. No live population-density controls or seed/regeneration controls exist in the runtime panel; use the Editor configuration and generation menu. Many of the brief's debug tools remain future work.

Building-only streaming has no persistent distant skyline proxies, no loading barrier at unloaded building footprints, and no near/mid/far simulation tiers. Ground/roads remain loaded to prevent falling through unloaded terrain, but fast flight can enter a sector before its buildings activate. Initial nearby sectors may be visible loading. Player collision with buildings follows sector activation. Before high-speed traversal, add preload gating, retained landmark proxies and streamed population. The simplified LOD retains collision and silhouette but can visibly lose facade detail. Property-block facade sizing is reserved for future atlas variants; current windows use world-space repetition.

Quality settings currently change render scale, shadow settings, texture mip limit and FPS cap. They do not yet change population density, shader variants or texture compression. A high preset is not evidence of 60 FPS.

Next gates: inspect all buildings, roads, interiors and controls in the Editor; profile on named Android/iOS hardware; implement safer streaming activation and distant silhouettes; then expand districts.

## Asset workflow

Use metres, Y-up, stable pivots at ground level; apply transforms before FBX export. Keep source `.blend`/FBX and licences together. Import replacements into `Assets/HelixCity/Art`, create prefabs outside the generated directory, then integrate them in the generator. Use opaque glass, shared trim sheets/atlases and instanced repeated props. Start at 256–512 px for props, 512–1024 for normal assets and 1024–2048 for shared facades; profile before increasing. Pack metal/smoothness/AO as required by the selected URP shader; use normal maps selectively. Provide LOD meshes and accurate simplified wall/roof collision. Don't place a collider across a real lobby opening. Test Android ASTC/ETC2 and iOS ASTC support on chosen devices rather than assuming settings suit every phone.

## Mobile builds

Generate and validate first. Android Build Support, SDK, NDK and OpenJDK are installed in the Editor. The **Helix → Build Android Development APK** command switches to Android, selects IL2CPP/ARM64, includes the generated Downtown and sector scenes, and writes `Builds/HelixCity-Android.apk`. Development builds use the debug signing key and remain suitable for profiling. Configure a private keystore and release application identifier before distribution.

The current Phase 3 pilot build is `Builds/HelixCity-Android.apk` (52 MB, package `com.helix.city`, minimum Android API 23, target API 35). It is a debug-signed development APK for ARM64. No physical phone was connected for install or profiling. For iOS, add iOS Build Support, select IL2CPP/ARM64, set your bundle identifier, export to Xcode, choose your team/signing and test on a physical device. Apple provisioning and distribution need your developer account. The iOS export has not been produced.
