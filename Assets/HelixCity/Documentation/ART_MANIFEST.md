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
