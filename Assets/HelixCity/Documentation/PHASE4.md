# Phase 4 metropolitan foundation

The Phase 3 checkpoint is `750a73f`. The Unity 6000.0.23f1 project keeps its original Downtown layout, 32 core buildings, shop interiors, stairs, observation lift, third-person controller, traffic, pedestrians, map and save systems. The city generates from seed 17321.

## What is in the city

| Item | Current scope |
| --- | --- |
| Terrain and water footprint | 3,000 × 3,000 m planned land and channels. The outer water plane extends to the horizon. |
| Road-accessible districts | Six. Downtown retains playable interiors. The other five districts have walkable exterior foundations and collidable buildings. |
| Background-only districts | Zero. Each district is accessible by road. Individual distant buildings use merged skyline geometry until their detail sectors load. |
| Buildings | 212 total. 32 retained core buildings and 180 expansion shells. |
| New architectural massing templates | 15 UV-mapped exterior designs, each with a distant mesh. |
| Streaming | 46 additive scenes, 16 core and 30 outer sectors. The bootstrap scene keeps terrain, roads, bridge and distant proxies resident. |
| Road graph | 46 nodes and 60 links, connected to four ports on the existing Downtown grid. |
| Stormgate Bridge | 255 m cable-stayed alignment with a collidable four-lane deck, sidewalks, guardrails and a two-vehicle route. |
| Imported art | No new external assets. The existing CC0 brick and paving scans remain in use. |

| District | Expansion shells | Long-term target |
| --- | ---: | ---: |
| Central Downtown | 44, plus 32 retained core buildings | 140 |
| Old Town | 39 | 120 |
| Ironworks | 24 | 65 |
| Red Zone | 25 | 85 |
| Blackwall Research | 24 | 40 |
| Stormgate Harbor | 24 | 50 |

## Implementation

- `Scripts/WorldGeneration/MetroPlan.cs` defines the six district areas, connected road graph, bridge grades, deterministic coast and heightfield. `Editor/Metropolis/` bakes the terrain tiles, uses the same coastline to generate a shoreline map, and lays out the transport meshes and collidable shells.
- The mainland contains the core, southwest Old Town, northwest Red Zone and northern Blackwall. The opposite shore provides Ironworks and Stormgate Harbor. Folded hills, coves, beaches and the channel surround the original core. Follow the road east from the southeast corner of the old Downtown grid to the bridge.
- The reusable architectural shapes include a tapered financial tower, stepped concrete tower, twin apartment blocks, perimeter apartments, gabled commercial fronts, barrel-vault mall, stepped hotel, hospital wings, courtyard school, police station, open-deck garage, retail arcade, sawtooth warehouse, factory stacks and exposed construction frame. These are exterior shells with simplified materials and collision. Their institutional names describe the forms and planned uses.
- `ChunkStreamingController.cs` now prioritizes the closest predicted sector and uses hysteresis for unloading. One asynchronous scene operation runs at a time. The corresponding merged proxy takes over when an outer scene unloads. Roads and terrain are retained so the player can continue moving during the transition.
- `MetroTerrain.shader`, `MetroSilhouette.shader`, `EstuarySky.shader` and `EstuaryWater.shader` introduce terrain colour bands, distant window lighting, layered clouds, length-dependent wave detail, Fresnel and foam driven by the terrain's shore mask. Low quality omits the third wave layer.
- Liberty Park has an irregular loop path, public entrances, grouped trees, a central stone basin and a bronze sculpture. The map shows the six districts and highlights the bridge. The development overlay shows frame time estimated from FPS, memory, active population, sector count and the latest scene load duration.
- Generated terrain, architecture, transport sections, park meshes and shoreline imagery live in `Art/Metropolis/`. Streaming scenes live in `Scenes/Metropolis/`. Regenerate with **Helix → Generate Downtown**. For the Play Mode screenshots, run the batch method `HelixPhase3Capture.RunMetropolis` without `-quit`. A graphics device is required.
- See [the art manifest](ART_MANIFEST.md) for licences and current asset dependencies.

## Validation

Static validation passed for 100 seeded Downtown layouts, 32 core building prefabs, 12 Phase 3 pilot meshes and 47 enabled scenes. The metropolitan checks verified that all 46 transport nodes are reachable from the original grid, road grades are within the configured limit, and unbridged links remain above the channel.

The Editor Play Mode suite passed 25 checks with no logged runtime errors. The six new checks verified 420 road collider samples, the eastern skyline before detail loads, a player crossing of more than 250 m on foot, a simulated vehicle crossing, detailed eastern shore loading, and skyline restoration on unload. All 19 prior checks still passed, including the observation lift round trip and rendered sign occlusion. See `Logs/DowntownPlaySmoke.json`.

The captures in `Screenshots/Phase4/` show the metropolitan aerial, the matched Downtown views, both bridge viewpoints, district foundations, the observation deck, Liberty Park, night, and matching Low and High bridge views. These are Unity Play Mode renders. The distant geometry in the overview is the actual runtime skyline representation.

The final ARM64 IL2CPP development APK is `Builds/HelixCity-Android.apk` (52 MB, package `com.helix.city`, minimum API 23, target API 35). The latest build completed successfully and passed package metadata, v1/v2 signature and archive integrity checks. The previous Phase 3 package is preserved at `Builds/HelixCity-Phase3-Android.apk`. ADB reported no attached device. Touch controls, on-device rendering, frame pacing and thermals remain unmeasured.

## Remaining milestones

The outer districts are exterior foundations. The four planned landmarks beyond Helix Tower and Stormgate Bridge, detailed interiors, district services, local traffic and pedestrian schedules, transit, coastline props and complete highway interchanges remain open. The 15 new forms establish the silhouettes. Production façade kits, material variations and individual landmark modelling remain to be completed. The existing player, civilian and vehicle art was reused. That art still needs original or licensed game-ready models, mobile LODs and appropriate animation sets. No physical Android phone was available for profiling.
