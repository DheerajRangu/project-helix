# Phase 3 asset pipeline and Switchback Street pilot

The Phase 3 checkpoint is Git commit `61d7372`. This pass keeps the 32 Downtown buildings, 16 streaming sectors, layout seed, existing shop interiors and stair colliders, and current population and traffic systems.

## Regenerate the art

Blender was unavailable on the workstation. The mesh source is under `Assets/HelixCity/Editor/EnvironmentArt/`. From Unity 6000.0.23f1 use **Helix → Generate Downtown**. The generator writes reusable UV-mapped mesh assets into `Assets/HelixCity/Art/EnvironmentKit/` and inserts them into the existing scenes and prefabs. Mesh assets retain their asset paths when regenerated. The street kit groups geometry into material slots and keeps render geometry and collision separate.

- **Switchback Records** has a combined six-bay façade with masonry arch segments, inset glazing, framed plinth displays, a metal canopy, bevelled sills, and rainwater pipes. **Quay Market** uses rectangular transoms, a sloped standing-seam awning, a different sign band, and framed display bays. The original shop entrances and exterior stairs stay in use.
- The three avenue tree variants have tapered trunks and branches, shaped leaf geometry, a shared leaf texture, two distance meshes, and simple trunk collision. Park and street placements use the same library. Leaves use opaque geometry and do not require blended foliage cards.
- The twin-fan condenser uses one mesh with two material slots. It has grilles, fan blades, and a drain elbow. It is placed on the two shop roofs and the Helix observation deck.
- Scanned brick and paving use 1K diffuse, normal, and packed ambient occlusion, roughness, and metallic maps. The locally stored files are credited in `Art/ThirdParty/PolyHaven/README.txt`. No third-party models or animation packs were imported.
- Sign lettering uses its font atlas and tests against scene depth. The Quay Market regression compares a clear view of the label with a render in which an opaque foreground object covers it.
- Walk to the call pedestal on the south side of Helix Tower. Press **E** or tap **Observation Deck**, then use the same control near the roof stop to return. The lift is an instant transition that works with developer flight off. A save whose ground projection is inside the tower restores at the plaza approach.

## Validation and capture

Unity 6000.0.23f1 static validation passed for 100 seeded layouts, 32 building prefabs, 17 scenes, and 12 baked pilot meshes. The mesh checks cover missing or empty meshes, UV coverage and finite values, and empty material slots. The Play Mode smoke run passed 19 checks, including a grounded lift round trip without developer flight, visible and fully occluded shop lettering, and the existing movement, map, population, roof collision, and streaming regressions. See `Logs/DowntownPlaySmoke.json`.

The archive under `Screenshots/Phase3/` contains camera renders from Unity Play Mode. The first five match the baseline screenshots in framing and time setting. The street view compares the façades and tree silhouettes directly. The aerial views document the unchanged district footprint. The additional captures include a close look at the observation deck, the existing park with the new trees, and Low and High at the same street angle. The batch capture entry point is `HelixPhase3Capture.Run` and it requires a graphics device. Omit `-quit` so the capture can finish after entering Play Mode.

| Asset | Mesh triangles |
| --- | ---: |
| Switchback frontage | 2,616 |
| Quay frontage | 2,448 |
| Avenue tree per variant, near / medium / far | 2,520 / 956 / 362 |
| Twin-fan condenser | 700 |

These are individual mesh counts. No phone was connected, so there are no device CPU or GPU frame times, memory, draw-call, or loading measurements.

The Android development build succeeded at `Builds/HelixCity-Android.apk` (52 MB, ARM64 IL2CPP, app ID `com.helix.city`, min API 23, target API 35). Android SDK tools verified the package metadata, v1/v2 signatures, and archive integrity. The earlier APK is preserved at `Builds/HelixCity-PreOverhaul-Android.apk`.

## Work still open

The benchmark still needs an art pass on the glass, street furniture, lighting, vehicles, and people. The parked-vehicle image shows the existing vehicle art. This pass does not deliver the 15-template architecture library, a full landmark silhouette redesign, rooftop routes between buildings, a landscaped park redesign, a bridge, new landmasses or distant skyline, revised sky and water, new vehicle classes, or rigged civilian replacements. Production characters and animations, vehicle silhouettes, and a broader set of architectural materials and trim sheets still need original modelling or licensed game-ready assets. The bridge and district expansion remain gated on the street benchmark and device profiling.
