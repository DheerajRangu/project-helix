# Phase 5 urban development

The Phase 5 starting checkpoint is `8c46995`, containing the completed Phase 4 workspace. Phase 4 started from `750a73f`. The game still uses Unity 6000.0.23f1, URP, and seed 17321. The planning footprint remains 3,000 × 3,000 m including water.

## Urban subdivision

The generator planarizes crossings in the original arterial layout, traces bounded faces, and excludes the Downtown core, unstable terrain and the coast. It recursively subdivides eligible polygons with connected local streets. Each cut terminates at an arterial or an earlier local street. District zoning sets the block size, plot dimensions, building types and height ranges. Frontage plots fit inside the block and clear the road and sidewalk. Selected blocks reserve space for civic sites. Some blocks have a paved service route and court. Road-accessible ground outside the subdivision retains some Phase 4 frontage.

The graded land envelope and surface tints come from the same polygons, with brown masonry and paved areas in Old Town, work yards on the industrial shore, a brown-grey Red Zone and a cooler research district. Natural land remains outside the development envelope. The map renders local streets from the same plan as the collision mesh.

| Metric | Value |
| --- | --- |
| Developed zone area | 1.627 km² gross area of accepted block polygons, including circulation and open sites |
| Blocks | 317 polygon blocks |
| Road layout | 46 arterial control points and 60 arterial links, plus 298 local street links. The generated alignment has 641 distinct arterial control points and local endpoints after merging positions within 0.1 m. |
| Building count | 448 including 32 retained core buildings and 416 exterior shells; civic and port props are counted separately |
| Shells by district | Downtown 140 including the 32 core buildings; Old Town 98; Ironworks 35; Red Zone 85; Blackwall 40; Stormgate Harbor 50 |
| Building templates | 15 metropolitan shell designs with facade modules and separate distant meshes |
| Streaming | 51 additive sectors; roads, terrain, bridge and civic assets are resident |
| Functional building interiors | Three original plaza shops. The Helix Tower observation lift and shop roof stairs remain in service. The new outer shells and civic buildings are exterior-only. |

## District identity and assets

- Liberty Square has a colonnaded hall, paved forecourt and central monument.
- Titan Power Station has two cooling towers, chimneys, a generator hall and pipe runs.
- Spine Nest is a fictional damaged masonry tower with branching, stylized growth over the façade.
- Blackwall Citadel has paired research volumes, structural piers and a raised connecting span.
- Stormgate Harbor has a collidable quay connecting to the existing road, deck pilings, container stacks and two cranes.
- Downtown, Old Town, Red Zone, Blackwall and Stormgate Harbor each have one local vehicle and one local pedestrian loop using the existing prefabs. Ironworks has no local population loop in this seed. Motion pauses outside 175 m. They do not route dynamically, cross at pedestrian signals or use pooling.

Main sources are `Scripts/WorldGeneration/UrbanSubdivision.cs`, `Editor/Metropolis/MetroArchitecture.cs`, `MetroLandscape.cs`, `NeighborhoodArt.cs`, `CityProjectBuilder.cs`, `CityHUD.cs` and `RouteAgent.cs`. Generated meshes are under `Art/Metropolis/` and streaming scenes under `Scenes/Metropolis/`. The Phase 4 route and bridge share the original world plan. No new third-party production models, rigs or animation packs were imported. See [ART_MANIFEST.md](ART_MANIFEST.md) for the existing CC0 scans and generated asset inventory.

## Validation

Static validation passed for the arterial layout, generated urban block and street connections, 100 original Downtown seeds, 32 building prefabs, 12 Phase 3 pilot meshes and 52 enabled scenes. Play Mode passed 28 checks with zero runtime errors in the final run. The three additions check 894 collider samples across the 298 local road links, civic and quay collider presence, and the existence of bounded local vehicle and pedestrian routes. The prior 25 checks cover the original player, sign, map, bridge, vehicle and streaming flows. These checks do not constitute an exhaustive walk of all entrances or a save/restore route test.

Run `HelixPhase3Capture.RunNeighborhoods` with a graphics-enabled batch Editor to reproduce the 22 Unity Play Mode captures. The matched comparison uses the same metropolis, Downtown and Old Town camera transforms as Phase 4. District views load nearby detail scenes. Aerial captures also show merged skyline geometry outside the loaded scenes. Some graded blocks are still vacant, especially at the edges of the development envelope.

The final ARM64 IL2CPP development APK is `Builds/HelixCity-Android.apk` (65 MB, `com.helix.city`, minimum API 23, target API 35). Android SDK tools verified the package metadata and v1/v2 signatures. Archive integrity passed. The Phase 4 fallback is preserved as `Builds/HelixCity-Phase4-Android.apk`. ADB listed no attached device, so installation and profiling are pending.

## Device profiling route

The development panel has **Record 90 s profile**. Run one sample per Low, Medium and High preset, using the same device, camera direction, daylight hour and route. Start near the west end of Stormgate Bridge. Sprint across the sidewalk, follow the east approach into the first harbour blocks, turn back, and finish with the camera facing the loaded and distant sectors. Repeat from the Downtown core through an Old Town street for the dense residential case. Let the phone cool before switching presets. Run a separate extended session for heating and sustained performance.

Reports are written as `helix-profile-*.json` in the app's persistent data directory. The logger records FPS, p50/p95 frame intervals, CPU and GPU timing when reported, peak Unity memory, renderer draw calls and triangles when supported, managed allocation and collections, and reported scene load latency. A metric of `-1` means the counter is unavailable. Record device model, OS, graphics API, touch behaviour, thermals and battery separately. The 30 FPS mobile target remains unmeasured.

## Scope remaining

Outer façades still use generated geometry. Full public-service interiors, rear-door access across all blocks, continuous rooftop routes, population pooling, district schedules, transit, ambient audio and further water/lighting work remain open. The current vehicles and rigged civilian/player placeholders still need production replacement models and animation sets. No physical phone was attached. The city structure and landmark sites establish the neighbourhoods, with detailed environment and performance work remaining.
