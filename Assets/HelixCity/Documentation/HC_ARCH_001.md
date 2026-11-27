# HC_ARCH_001 Metropolitan Art Deco Office Tower

**Status** Exterior model ready for art review. Unity integration awaits Editor license activation.

The original 26-storey design uses five stepped tiers on a 42 × 32 m footprint. The antenna reaches about 124 m. The avenue elevation has a bronze canopy and a stepped stone entrance. The rear has a separate service entrance. All four elevations have modelled frames, piers and sills. Mechanical louvers, setback parapets, an access bulkhead, ventilation units, roof tanks and the stepped crown are part of the mesh.

The editable Blender master keeps the four visual levels and collision hulls in separate collections. Its stone shading uses procedural grain and bump. The Unity material builder pairs the model’s repeating two-metre UV tiles with the project’s existing CC0 Poly Haven concrete scan. The included Stone Mask packs metallic in red, ambient occlusion in green and smoothness in alpha for URP Lit. Glazing and metal use material parameters. [Poly Haven concrete scan](https://polyhaven.com/a/concrete_wall_008)

| FBX | Triangles after reimport | Meshes |
| --- | ---: | ---: |
| LOD0 | 55,336 | 38 |
| LOD1 | 27,568 | 35 |
| LOD2 | 15,848 | 33 |
| LOD3 | 872 | 17 |
| Collision | 140 | 5 |

All five FBXs reimported in Blender with UV layers and expected dimensions. Six Blender previews cover front, rear, side, roof, street perspective and wireframe. The exterior currently has regular window spacing and simple material variation. The doors are exterior details, and the collision hulls enclose the building. An enterable lobby and verified roof traversal require further work. The mesh counts are per asset. Mobile rendering and lighting quality still need on-device review.

The editor command **Helix → Build Metropolitan Tower Showcase** creates the reusable prefab and a separate showcase scene with the player controller and a scale-reference character. The batch capture entry point is `MetropolitanTowerShowcase.Capture`. Two Unity batch attempts returned “No valid Unity Editor license found.” The Unity prefab, showcase scene and Play Mode screenshot are pending; the Blender previews show the source model. [Unity build log](../../../Logs/MetropolitanTowerRetry.log)
