# Helix City Phase 7 art overhaul

## Downtown benchmark and approval

The review boundary is x = −150 to 150 m and z = −150 to 150 m around the existing Downtown street grid. The first production-art pass dresses two adjoining elevations on **12 existing buildings**, covering the ground podium and two or three courses of their lower tower. The actual work is a façade retrofit. The upper towers, skyline silhouettes, road geometry, and most street furniture remain Phase 6 work. The asphalt and HDR sky also apply outside the review boundary through shared materials.

The surveyed sites are in `DowntownFacadeArt.cs`. The south commercial approach uses brick factory modules with broad industrial windows. The street across from the plaza uses the apartment kit, with paired and single windows on the residential approach and masonry caps at the transition. Existing storefronts and their functional interiors stay in place. The composition uses the existing parallel streets, intersections, park, plaza, alleys, traffic and pedestrians. Full-height architecture and a deliberate street layout are still needed to meet the intended production standard. Wider rollout requires human approval of the complete benchmark.

Phase 6 checkpoint `62a8df9`. Phase 7 rollback checkpoint `11ca6fd`. World specification remains 3 × 3 km, 448 buildings, 317 blocks, six districts and 51 sectors. The retrofit reuses the existing floor plans, plots, collision, gameplay routes, lift, bridge and streaming assignments. The new standard-tower door visuals denote closed entries. Walkable shop entrances still use the existing openings.

## What shipped in this pass

| Area | Changes and limits |
| --- | --- |
| Architecture | Eight extracted FBX modules use James Ray Cock’s apartment and factory walls, windows, doors, and cornices. The Blender export dissolves redundant coplanar triangles and simplifies small detail. The nominal 3 m bay height and width, authored UVs and texture layouts were retained. |
| Visual integration | Combined mesh per material per building. Near and middle distance use the authored facades. Existing distant renderers use their original threshold and shell. The new renderers receive existing sun and street shadows and use the original volume for shadow casting. |
| PBR surfaces | 1K albedo, tangent normals, AO, metallic and smoothness on the authored facades. Asphalt uses the scanned road material. Retained paving and brick scans are paired with a scanned poured-concrete foundation. |
| Sky and glass | A 1K photographed HDR panorama blends into the daytime sky and tints the existing tower glazing at sky-facing angles. A custom probe lights URP materials within the Downtown benchmark and dims at night. The time-of-day system, fog and Low / Medium / High presets remain in use. |
| Population | The five Phase 6 vehicle models, protagonist, rig, seven animations and civilians are retained. Their capture views document the Phase 6 art. New character models, vehicle models, animations and original architecture are outstanding. |
| Parks and rooftops | Existing park, planting and rooftop assemblies are visible in the screenshots. The benchmark reuses the Phase 6 park and rooftop assets. |

## Replacement editor

Select a scene building with a root LOD Group and choose **Helix → Building Visual Replacement**. Assign the near prefab, optional middle prefab and optional single-material override. Set foundation offset, yaw and uniform scale. Use mesh-only prefabs. If the building has child `Entrance` or `Roof` markers, author corresponding markers in both visual prefabs. The tool rejects misaligned markers or visual bounds outside the allowed tolerance. Changes are undoable, and the original root retains its sector and colliders.

The window checks aggregate bounds and authored markers. Shape-by-shape clearance checks and any roof collision rebuild require manual work. An edited instance must be saved as a scene or prefab variant. Regeneration owns the benchmark placements in `DowntownFacadeArt.cs`; manual scene overrides should be captured separately before regeneration.

## Source manifest

| Source and license | Imported use |
| --- | --- |
| [Modular Urban Apartments Facade](https://polyhaven.com/a/modular_urban_apartments_facade) and [Modular Factory Facade](https://polyhaven.com/a/modular_factory_facade), James Ray Cock, [Poly Haven CC0 1.0](https://polyhaven.com/license) | Eight subsets of the official 1K glTF packages, converted to FBX. The entire upstream collections list 118k and 175k triangles, respectively. Their UV sets and albedo/normal maps were retained. The ARM map supplies AO and the URP metallic/smoothness channels. |
| [Asphalt Track](https://polyhaven.com/a/asphalt_track) and [Concrete Wall 008](https://polyhaven.com/a/concrete_wall_008), Poly Haven CC0 1.0 | 1K albedo, OpenGL normal and packed AO/roughness/metallic scans. |
| [Kloofendal 48d Partly Cloudy](https://polyhaven.com/a/kloofendal_48d_partly_cloudy), Poly Haven CC0 1.0 | Equirectangular 1K HDR image and a Unity cube import of the same file for the custom probe. |
| [ambientCG](https://docs.ambientcg.com/license/), [Sketchfab](https://sketchfab.com/developers/download-api/guidelines) | Evaluated as additional sources. ambientCG publishes CC0 assets. Sketchfab license, author and source must be checked per candidate. Both remain candidate sources. |
| Original Helix models | Phase 6 Blender character and vehicle models remain in `Art/Production`. |

Source files were retrieved from the official Poly Haven file API and checked against its asset checksums. To re-export the facade meshes, download and unpack the two official 1K glTF kits so each kit directory contains its glTF, BIN and textures. Run Blender headless with `Tools/Blender/export_poly_haven_facades.py`, followed by `-- INPUT_DIRECTORY Assets/HelixCity/Art/ThirdParty/PolyHaven/Facades`. The repository already includes the output and URP texture packs.

## Paid asset evaluation

Prices are publisher listings in USD before tax. Quality observations come from the publishers’ previews and descriptions. All acquired assets are CC0.

| Pack | Public listing and gaps |
| --- | --- |
| [Urban City Modular Environment Pack Vol. 2](https://assetstore.unity.com/packages/3d/environments/urban-city-modular-environment-pack-vol-2-nyc-buildings-streets--342968) | $29.99, Unity Asset Store EULA. The previewed NYC-style façades and street props directly target street-level composition. Publisher lists 202 models and URP with Unity 6000.0.50f1. Per-mesh triangle counts and 6000.0.23f1 compatibility are unverified. |
| [City Pack – Modular and Tileable](https://assetstore.unity.com/packages/3d/environments/city-pack-modular-and-tileable-83163) | $34.95, Unity Asset Store EULA. 37 buildings, 22 props and shared textures make it a candidate for varied mid-distance architecture. Publisher lists URP with Unity 6000.0.46f1 and 2022.3.62f3. Per-mesh triangle counts and the appearance at player height require import verification. |
| [City Terrace & Roofs Pack](https://assetstore.unity.com/packages/3d/environments/city-terrace-roofs-pack-263026) | $34.95, Unity Asset Store EULA. 21 buildings, 22 roof props, 8 ducts, published range of 100–1,000 **polygons** without model-by-model triangle counts. Publisher lists URP for 6000.3.3f1 and 2022.3.62f3. Rooftop props fit the target use. LODs are absent, and the exact project version and roof collision would need validation. |
| [City Buildings Pack on Fab](https://www.fab.com/listings/14968cdb-0674-47a4-934d-bb113c62a0fb) | 20 buildings and 24 street props. Listing supplies FBX/glTF and 2K PBR maps. Public page left price, specific license tier and triangle counts unverified, and marked the listing as excluding AI usage. Unity material and LOD import would require separate confirmation. |

## Remaining production assets

The primary gap is the silhouette and the top half of almost every tower. Artist-authored Art Deco crowns and stepped upper floors, full-height curtain-wall office models with usable lobbies, and complete apartment shells with roof structures and fire escapes are still needed. Street-level assets still needed include furnishings and signage for interiors, tree models with natural silhouettes and authored LODs, and façade corner returns. The Helix Tower needs a bespoke crown, services and observation cladding fitted to the working lift. The vehicles need production exterior meshes and materials fitted to their existing wheel and route contracts. Civilians need distinct textured meshes, plus higher-quality faces, hair and clothing. The existing shots should be judged with those gaps in view.

## Verification and files

The editable assets are in `Art/ThirdParty/PolyHaven`, with baked prefab mesh assets and materials under `Art/Production/DowntownFacades`. Related changes include the building prefabs and sector scenes, Downtown scene, common asphalt and façade materials, `EstuarySky.shader`, `Facade.shader`, `EnvironmentController.cs`, the Unity generator and screenshot runner, both new editor tools, and the Blender export script.

### Unity captures

- [Original, Phase 6 and Phase 7 comparison](../../../Screenshots/Phase7/Phase7-Matched-Comparison.jpg). The Phase 6 and Phase 7 shots share camera positions and view settings. The original street shot is the closest available archived view.
- [Screenshot contact sheet](../../../Screenshots/Phase7/Phase7-Contact-Sheet.jpg). The street, park, plaza, roof, interiors and population appear at a mix of gameplay and fixed review cameras.
- [All 28 screenshots and baseline references](../../../Screenshots/Phase7/HelixCity-Phase7-Screenshots.zip). Each current PNG is a 1920 × 1080 Unity Play Mode frame. The capture script uses `HelixPhase3Capture.RunArtOverhaul`.

The matching avenue shot shows visible brick, window frames, and bay rhythm where Phase 6 had plain podiums and repeated glass. The residential and glazing shots show the new sill and trim detail. The transition band, unwrapped façades and unchanged upper silhouettes remain visible in all wide shots. The Switchback street view changes little because its shopfront is the existing Phase 6 kit. The shop interior, park, population and lift roof are reference views of the current game. The result demonstrates the local asset pipeline and requires further full-building art before citywide approval.

### Regression and rendering checks

- Unity static validation passed for 100 deterministic layouts, 32 core building prefabs and 52 build scenes. The standalone Downtown prefab comparison found 574 collider shapes and local poses identical to the Phase 6 checkpoint.
- All 32 Play Mode smoke checks passed. Coverage includes controller movement and jumping, observation lift, map HUD, streaming, traffic and pedestrians, building and road collision, and crossing Stormgate Bridge. See [Play Mode results](../../../Logs/Phase7PlaySmoke.json).
- The newly baked façade geometry ranges from 26,245 to 44,684 triangles per building and totals 436,294 triangles across the 12 assets. A building uses four or five material batches. These are asset counts. Visible triangle and draw-call totals depend on camera, LOD and streaming.
- Android targets 30 FPS on all three graphics presets. The representative test target is a Google Pixel 6a. The existing 90-second profiler is included. [Google hardware specifications](https://support.google.com/pixelphone/answer/7158570?hl=en) An Android 16 Vivo V2437 was connected over USB. The release candidate installed and opened into Downtown Play Mode. The built-in screen profiler showed 30 FPS and 33.2 ms in one captured frame, with 182 MB memory, 15 of 51 sectors active and a 64 ms sector load. This is a spot observation, not a sustained 90-second measurement. Battery was 23% and system temperature 28.2°C at capture time. The [actual device screenshot](../../../Logs/Phase7Device/vivo-V2437.png) is included in the screenshot archive. Sustained frame-time distribution, CPU/GPU timing, thermal response under load and touch latency remain unmeasured.
