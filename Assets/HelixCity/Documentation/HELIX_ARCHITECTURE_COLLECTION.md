# Helix architecture collection | Blender review

HC_ARCH_001 V3 is provisionally approved for library use. The collection adds 19 original exterior designs in three batches. Each new asset has a compressed editable Blender master, four visual FBXs and a collision FBX under `Art/Production/HC_ARCH_###`. The original 001 uses its approved V3 visual exports and the separately validated V2 collision export.

`Helix_Architecture_Collection.blend` assembles one instance of each design on an approximately 214 × 253 m street surface. The scene uses original asset geometry, a manually placed plot grid, paved sidewalks, curbs, markings, crossings, lights, signals, trees, a plaza, existing Helix cars and character instances. A van follows keyframed motion along the central avenue in the Blender timeline. The night overview is a Blender lighting preview. Batch A, B and C street renders are camera views of this shared scene.

## Measured export inventory

Blender reimported all 95 new FBXs. All mesh objects had UV layers and material assignments. Vertex values and normals were finite. No zero-area faces were found at the audit tolerance. Heights are measured from the LOD0 origin and include visible roof features such as the construction crane. Mesh and collision bounds are included in the accompanying JSON audit. Collision verification covers export bounds and mesh integrity. Playable clearances, ramp access, wall-running surfaces and walkable roofs remain unverified.

| Asset | Exterior design | Height (m) | LOD0 | LOD1 | LOD2 | LOD3 | Collision |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 001 | Metropolitan Exchange | 123.78 | 57,610 | 17,234 | 5,360 | 1,124 | 388 |
| 002 | Aurora Financial Tower | 176.60 | 6,648 | 3,536 | 1,760 | 532 | 112 |
| 003 | Meridian Corporate Centre | 83.98 | 4,176 | 2,168 | 1,112 | 392 | 56 |
| 004 | Crescent Glass Tower | 140.20 | 4,948 | 2,852 | 1,844 | 924 | 276 |
| 005 | Nexus Twin Towers | 128.95 | 6,788 | 3,356 | 2,044 | 700 | 112 |
| 006 | Grand Meridian Hotel | 78.08 | 5,176 | 2,436 | 1,232 | 448 | 84 |
| 007 | Historic Brick Apartments | 25.03 | 3,440 | 3,016 | 616 | 392 | 56 |
| 008 | Skyline Luxury Residences | 66.42 | 3,140 | 1,540 | 892 | 448 | 84 |
| 009 | Brownstone Townhouses | 11.25 | 1,792 | 1,540 | 592 | 448 | 84 |
| 010 | Suburban Residential House | 8.00 | 904 | 808 | 456 | 404 | 56 |
| 011 | Residential Courtyard Complex | 27.90 | 3,432 | 1,668 | 1,064 | 448 | 84 |
| 012 | Mixed-Use Corner Apartments | 21.08 | 1,096 | 800 | 548 | 392 | 56 |
| 013 | Helix Shopping Centre | 21.60 | 1,328 | 888 | 684 | 448 | 84 |
| 014 | Commercial Retail Complex | 13.98 | 864 | 684 | 488 | 392 | 56 |
| 015 | Helix General Hospital | 34.40 | 1,824 | 1,164 | 840 | 504 | 84 |
| 016 | Police Headquarters | 18.38 | 1,056 | 728 | 504 | 392 | 56 |
| 017 | Parking Garage | 23.05 | 3,584 | 2,604 | 1,820 | 1,064 | 28 |
| 018 | Construction Site | 101.75 | 11,116 | 7,756 | 4,844 | 2,492 | 28 |
| 019 | Industrial Warehouse | 11.20 | 342 | 250 | 210 | 158 | 28 |
| 020 | Central Railway Station | 21.80 | 1,372 | 1,028 | 700 | 516 | 84 |

## Material and texture provenance

Stone and trim use the shared V3 limestone, granite and trim maps, derived from the existing CC0 concrete scan. The concrete family in this batch uses the darker shared granite treatment. Bronze uses the V3 metallic, roughness and brushed normal maps. Glass uses the WindowAtlas material with two constant-tint variants. Dark steel and roof finishes use material parameters. Brick uses the CC0 brick diffuse map. The Blender masters pack the maps referenced by their shaders. Use the corresponding standalone PNG maps in `Art/Production/ArchitecturalMaterials` for engine material setup. The audit lists FBX material slot names per asset and LOD. Street surfaces use the project asphalt and pavement scans. [Poly Haven CC0 licence](https://polyhaven.com/license) · [Brick Wall 001](https://polyhaven.com/a/brick_wall_001) · [Concrete Wall 008](https://polyhaven.com/a/concrete_wall_008) · [V3 shared material manifest](HC_ARCH_001_V3.md)

## Reusable roof components

`Art/Production/RooftopComponents` contains an editable Blender master and nine individual FBXs. The components include a condenser, duct, water tank, roof access bulkhead, antenna, dish, solar panel, pipe and metal stairs. They share the collection materials and use metre-scale geometry. The metal stairs are a visual asset awaiting a separate traversal check.

## Review limits

These are first-pass exterior assets. Their silhouettes and typologies differ, but repeated curtain-wall bays, sparse rear servicing, simple rooftops and largely opaque storefronts limit the street-level result. The garage frame has visible decks and the construction site has exposed slabs. Their collision hulls are massing approximations. The station needs a detailed train hall, and the hospital and hotel need more specific arrival details. The neighborhood has simplified trees and streetscape dressing. Additional window atlas families, interiors and structural collision detail remain production tasks.

The review bundle contains ten views and boards for each of the 19 new assets, three batch contact sheets and eleven neighborhood views. These are Blender renders. Unity licence activation, URP material review, prefab assembly, Play Mode captures, traversal checks and Android profiling remain outstanding. Citywide rollout remains subject to review of the separate benchmark.
