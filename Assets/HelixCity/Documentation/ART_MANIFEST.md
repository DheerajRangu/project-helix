# Helix City art manifest

## Imported assets

| Asset | Source / licence | Local Unity path and format | Dependencies / LOD |
| --- | --- | --- | --- |
| Brick Wall 001 | [Poly Haven, Dimitrios Savva and Rob Tuytel](https://polyhaven.com/a/brick_wall_001), [CC0](https://polyhaven.com/license), attribution optional | `Assets/HelixCity/Art/ThirdParty/PolyHaven/brick_wall_001_*.jpg`, 1K JPG imported as Unity Texture2D | Diffuse, OpenGL normal, packed AO/roughness/metallic. No mesh triangles or LOD. |
| Pavement 01 | [Poly Haven](https://polyhaven.com/a/pavement_01), [CC0](https://polyhaven.com/license), attribution optional | `Assets/HelixCity/Art/ThirdParty/PolyHaven/pavement_01_*.jpg`, 1K JPG imported as Unity Texture2D | Diffuse, OpenGL normal, packed AO/roughness/metallic. No mesh triangles or LOD. |

These scans were imported in Phase 3. Phase 4 adds original Unity mesh and texture assets from the project generators.

## Generated art

- `Assets/HelixCity/Art/Metropolis/` contains terrain tile meshes and the shoreline texture, architectural shell pairs, merged skyline meshes, transport meshes, Liberty Park, four civic sites and the Stormgate container and gantry mesh. Phase 5 added local roads and courts and expanded the near façade meshes. Source is `Assets/HelixCity/Editor/Metropolis/`.
- `Assets/HelixCity/Art/EnvironmentKit/` contains the Phase 3 storefronts, trees and rooftop condenser. These continue to use the documented material and tree LOD setup.
- `Assets/HelixCity/Art/StreetModels/` contains the current original player, civilian and vehicle placeholders. The two Stormgate vehicles reuse existing prefabs.

## Art still needed

No new licensed character, animation or vehicle packs were added. The protagonist needs a game-ready humanoid rig with skinning and a compatible locomotion and jump set. Civilians need shared skeletons with believable proportions and distinct clothing. Vehicles need new body meshes, wheels and LODs. Any future FBX model or texture dependency should be registered here with its licence, source path, triangle count, LODs and Unity import path before being shipped.

## Phase 6 production source and exports

| Asset | Licence and provenance | Runtime asset and budget |
| --- | --- | --- |
| Helix humanoid and wardrobe | [MPFB core mesh, morphs and rig weights](https://static.makehumancommunity.org/about/license.html), CC0, attribution optional. Original Helix colour regions, trim geometry and animation actions. The MPFB GPL authoring extension is installed separately and is not shipped in the APK. | `Tools/Blender/HelixCharacter.blend` → `Art/Production/Characters/HelixCharacter.fbx`. 18,996 body triangles plus 1,048 near trim and eye triangles. Medium 7,758, far 2,808. Shared solid-colour URP materials, no texture maps. Humanoid Avatar and seven in-place actions. |
| Meridian, Signal, Pioneer, Quay and Shuttle | Original meshes produced by `Tools/Blender/build_vehicles.py`, no external geometry or texture assets. | `Art/Production/Vehicles/*.fbx`. Approximately 14,700–15,100 near triangles and approximately 4,000 at the second LOD. Seven material classes, solid colours and four wheel pivots. |
| Avenue shelters and furniture | Original generated mesh via `Editor/Metropolis/BenchmarkStreet.cs`. | `Art/Metropolis/Avenue furniture and shelters.asset`. Metal, stone, wood and marking finishes reference existing shared Unity materials. |
| District audio beds | Original synthesised audio via `Tools/Blender/build_ambience.py`. | `Art/Production/Ambience/District 0.wav` through `District 5.wav`, mono 16 kHz, eight seconds each. |
