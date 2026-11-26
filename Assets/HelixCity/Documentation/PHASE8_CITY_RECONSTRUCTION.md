# Phase 8 city reconstruction

## Status

**Incomplete: the production building assets needed for the benchmark are not available in the project.** The requested 15–25 complete-building neighborhood cannot be assembled to the stated standard from the installed files. Phase 7’s apartment and factory resources are façade modules, and reusing them to imply complete authored buildings would repeat the limitation this phase is intended to fix.

The installed Unity project targets 6000.0.23f1. The rollback point before Phase 8 is commit `52c4649`, tagged `phase7-art-benchmark`. Commit `2417c0e`, tagged `phase8-pre-reconstruction`, marks the reconstruction checkpoint. The playable city, six districts and their gameplay systems remain intact. No paid pack was acquired.

No Phase 8 benchmark scene or city reconstruction was produced. Creating a row of provisional facades or boxes would not satisfy the complete-building acceptance criteria.

## Local asset inventory

Inventory was performed after Phase 7 and before Phase 8 environment edits.

| Local resource | Available content | Finding |
| --- | --- | --- |
| `Art/ThirdParty/PolyHaven/Facades` | Eight FBX subsets exported from the Modular Urban Apartments Facade and Modular Factory Facade glTF kits, plus 1K atlas maps. | Architectural wall/window/door/cornice modules. They are not complete building shells, assembled streets or a neighborhood. |
| `Art/ThirdParty/PolyHaven` | CC0 asphalt and concrete PBR maps, Kloofendal HDRI, retained brick and paving maps. | Suitable surface and lighting sources. No full city models. |
| `Art/Production/DowntownFacades` | Twelve combined mesh batches used by the Phase 7 pilot. | Partial façade overlays for twelve existing buildings. |
| `Art/Production/Characters` and `Art/Production/Vehicles` | One existing playable humanoid model and five original Helix vehicle models. | Functional Phase 6 assets. Not a production character or vehicle replacement library. |
| Project prefabs and scenes | Existing procedural building prefabs, six-district world, 51 sectors, bridge, lift, roads and landmarks. | Functional greybox and game systems. Existing building geometry is not the requested authored architecture. |

## Candidate acquisition report

These candidates were checked against their publishers’ current listings. Prices are displayed USD before tax. A listing and its demo scene can support selection, but screenshots and marketing terms alone cannot establish that an asset meets the project’s visual standard.

| Candidate | Official listing | Price and licence | Published contents, formats and compatibility | Evaluation and import work |
| --- | --- | --- | --- | --- |
| Urban City Modular Environment Pack Vol. 2 | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/urban-city-modular-environment-pack-vol-2-nyc-buildings-streets--342968) | $29.99. Standard Unity Asset Store EULA, single-entity option. | Listing gives Unity 6000.0.50f1 URP/HDRP, 3.9 GB and 202 assets. Specific model file formats and per-model triangle counts are not published on the public listing. | Closest Downtown candidate, but its declared Unity editor is newer than the project editor. Compatibility with 6000.0.23f1 and the full building silhouettes, backs, interiors, LODs, colliders and mobile cost require a licensed import and review. |
| Street New York | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/urban/street-new-york-183319) | $37.99. Standard Unity Asset Store EULA, single-entity option. | Publisher describes 281 unique prefabs, LOD groups, interior and exterior pieces, 2048 textures and a demo scene. The published demo scene has 1.7 million triangles and 2,700 batches. Original editor 2020.3.25, URP/HDRP/SRP support advertised. 4.0 GB. | The publisher describes modular houses, streets and props, with some enterable houses. Strong candidate for a residential block test. The demo’s scene-wide counts are not per-building counts. A project-version import, inspection of all building elevations and a mobile profiling pass are still required. |
| New York Streets – Modular City | [Unity Asset Store](https://assetstore-fallback.unity.com/packages/3d/environments/new-york-streets-modular-city-250923) | The accessible public listing did not expose a price or the complete licence text. Confirm in the Unity checkout before acquisition. | Original editor 2020.3.38f1; URP-compatible listing. 15 unique models / 34 prefabs, 79 PBR textures, demo scene, 625.8 MB. Public listing reports selected triangle counts, including an 8.6k-triangle building, 16.6k-triangle bus stop and 29k-triangle tree. | Has modular houses, roof pieces, road pieces and props. Building families, full building assembly, individual LOD coverage and license should be inspected before purchase. |
| City Pack – Modular and Tileable | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/city-pack-modular-and-tileable-83163) | $34.95. Standard Unity Asset Store EULA. | Listing version 1.3 advertises 37 buildings, 22 props, 48 building blocks, six diffuse atlas textures plus normal and emissive maps and demo scenes. URP listing versions 6000.0.46f1 and 2022.3.62f3. Public listing did not provide a per-building triangle range or source mesh format. | Candidate for a dense block composition and mid-distance skyline. Newer tested editor versions, appearance at pedestrian height, LOD coverage, available colliders and import compatibility need verification. |
| City Terrace & Roofs Pack | [Unity Asset Store](https://assetstore.unity.com/packages/3d/environments/city-terrace-roofs-pack-263026) | $34.95. Standard Unity Asset Store EULA. | Listing gives 21 modular buildings, 30 props including 22 roof props and eight ducts, six road/pavement textures, diffuse and normal maps, Unity packages, 333.6 MB, and a polygon range of 100–1,000. URP listing versions 6000.3.3f1 and 2022.3.62f3. LODs are listed as absent. | Roof set could supplement another architecture collection. No LODs and project editor compatibility require attention. The listing does not establish complete apartment or skyscraper families for the neighborhood. |
| City Buildings Pack – 20 Unique Buildings & 24 Street Props | [Fab](https://www.fab.com/listings/14968cdb-0674-47a4-934d-bb113c62a0fb) | Public listing did not expose the price or selected license tier. The page marks the content as unavailable for AI usage. Confirm license terms directly with Fab before acquisition. | Listing describes 20 buildings, 24 props, FBX/glTF/GLB options and 2K PBR maps as a separate 653 MB download. Per-model triangles and Unity URP support were not published. | Promising asset count, but each full shell, roof, LOD, material, collision setup, license tier and import compatibility need manual confirmation. |

### Source and usage notes

The existing Poly Haven art is licensed CC0. Poly Haven states downloads are publicly accessible without an account and released under CC0. The paid Unity candidates require a legitimate Store account and asset license before downloading. This inventory does not purchase or bypass access to any pack.

## Required next step

Acquire or provide at least one licensed, complete building collection suitable for the selected 200 × 250 m benchmark. Before using it in the benchmark, inspect the supplied demo scene and source files for full-height building silhouettes, all visible elevations, ground-floor entrances, roofs, materials, LODs, colliders and mobile suitability. Include enough differentiated full shells to compose 15–25 buildings with medium- and high-rise variation. A roof-prop-only pack or façade-only set is supplementary and does not cover this need.

When the package is locally available, the benchmark can use its actual prefabs and materials in a separate `Helix_ProductionArt_Benchmark` scene. Keep the existing world and sector content intact. Map each model to a selected plot only after checking footprint, foundation, entrance, roof access and LOD behavior. Capture the same street-level and skyline camera positions from the existing Unity harness, then install the resulting APK on the connected Android phone and record a sustained profile.

## Acceptance record

- **Scene:** `Helix_ProductionArt_Benchmark` not created. Required authored building library unavailable.
- **15–25 complete buildings:** not placed.
- **All six districts:** no Phase 8 art changes.
- **Player, world size, streaming, roads, bridge and observation lift:** retained from Phase 7.
- **Paid assets:** none acquired.
- **Android build:** Phase 7 APK remains in `Builds/HelixCity-Android.apk`. It is not a Phase 8 build.
- **Approval:** no Phase 8 visual standard established. No district rollout made.
