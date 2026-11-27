# Helix Street V2 | Blender benchmark

The first-pass collection remains a source library. This review assembles a 132 m portion of avenue from the existing silhouettes and three new street-facing treatments. The Blender scene is separate from the original collection and the Unity city.

The earlier daylight camera at x = 3, y = −51 fell within the Grand Meridian Hotel podium footprint in the original layout. The V2 eye-height cameras sit at 1.77 m world height near the sidewalk. The third-person camera sits at 2.74 m, behind the existing Helix character. The saved camera center rays were checked against evaluated scene geometry for immediate obstructions. The seven individual views and two matched boards were also inspected visually.

## What is in the benchmark

| Area | Work delivered |
| --- | --- |
| Aurora Financial Tower | Recessed-frame modules, taller podium windows, a revised main entrance and storefront row, and lower-shaft office bays. |
| Brickline Apartments | Projecting sills, paired residential modules, a street-side fire escape, shopfronts and a signed entrance. |
| Corner Market | Shopfront frames, bays, balconies, a signed entrance and a roof with condensers, water tank, ducting, access, parapets and maintenance paving. |
| Avenue | Four-lane surface, connecting cross streets, curbs, sidewalks, lane markings, stop bars, crossings, traffic and pedestrian signals, lamps, benches, bins, drains, planters and parking marks. |
| Context and lighting | Existing Helix vehicles and people, low-detail urban blocks extending the avenue, geometric tree crowns, daylight, golden-hour and night review lighting. |
| Reusable exports | Window, doorway, frontage, balcony, fire escape, column, fin, grille, canopy, drainage and selected street modules. The companion Blender library lays out the road, entrance and façade modules for editing. |

The matched original/V2 view holds the camera, street layout, props and light constant and swaps the three source exteriors for the dressed versions. The matched day/night view holds camera and geometry constant. All review frames are from Blender.

The model treatment concentrates on street-facing portions of the three representative buildings. It uses reusable window and storefront pieces over the existing silhouettes. Some glazing still looks opaque and repetitive, the storefront display proxies are simple, and vegetation is represented by geometric leaf clusters. Background roofs and several upper elevations still show their original massing detail. The visible result remains a review candidate for the street, with citywide work subject to human approval.

## Export validation and Unity

Blender reimported 42 FBXs with material assignments, UV layers and finite positions and normals. No zero-area faces were found at the audit tolerance. The geometry report records each file's triangle count and bounds and the seven camera center-ray distances. The saved review scene opened with no missing external image textures.

The separate parking FBX provides deck slabs with ramp openings, ramps, parapets, columns and a core. The construction FBX provides individual floor slabs and major structure. These are candidate collision layouts. Ramp transition clearance, deck traversal and roof walkability require in-engine checks. Existing tower LODs remain the base assets. The new kit pieces and full street have no independently tuned four-level LOD chain yet.

The Unity editor entry point **Helix → Build Street V2 module prefabs** prepares module prefabs, uses the shared architectural URP definitions and adds MeshColliders to the separate collision assets. The known Unity activation blocker leaves editor import, the playable benchmark and Android performance pending.

The scene uses the existing Helix character and vehicles, the shared architectural materials and Poly Haven asphalt, pavement and concrete scans. [Poly Haven CC0 license](https://polyhaven.com/license)
