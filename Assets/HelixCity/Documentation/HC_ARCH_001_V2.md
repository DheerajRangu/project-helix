# HC_ARCH_001 V2 | Metropolitan Exchange

The revised Art Deco exterior retains the 26-storey composition and 123.78 m antenna height. The avenue entrance now has three paired bronze doors, stone piers and a named canopy. The other elevations include secondary entrances, loading shutters, cabinets and drainpipes. Office bays, storefronts and upper windows use different proportions. The crown and terraces add layered cornices, parapets, roof equipment and antenna supports. The separate collision export includes the tower hull, entrance landing, terrace bulkhead and major parapets.

The entrance and roof access doors are visual assemblies. The collision hull encloses the tower. Rooftop walkability and future wall running need Unity validation. The four LODs were built by reducing window detail and coverage at distance. LOD3 retains the tiered massing, cornices and antenna. Rendering cost depends on screen coverage and material batches as well as triangle count.

## FBX validation

All five final exports reimported in Blender with UV layers and zero faces below the area tolerance. The four visual exports fall within the requested starting triangle ranges.

| Export | Triangles |
| --- | ---: |
| LOD0 | 57,610 |
| LOD1 | 17,234 |
| LOD2 | 5,360 |
| LOD3 | 1,124 |
| Collision | 388 |

The checks cover export integrity, bounds and degenerate faces. The façade is assembled from overlapping architectural pieces and still needs visual approval and an in-engine performance check.

## Material manifest

| Family | Inputs |
| --- | --- |
| Limestone, stone trim and granite | Shared 1K concrete scan, tinted by material. Blender adds UV-aligned masonry joints with a bump layer. Granite uses a darker tint. |
| Bronze and dark steel | Parameter-based metallic and roughness values. |
| Standard glazing | Opaque blue-grey reflective material with geometric frames, transoms and sills. |
| Warm glazing | Select panes use warmer glass. The night review enables a separate emissive material on those panes. |
| Roof membrane | Dark rough material with subtle bump. |

The original CC0 scan maps are in `Assets/HelixCity/Art/ThirdParty/PolyHaven`. The diffuse and OpenGL normal maps plus the AO, roughness and metallic source pack are embedded in the V2 Blender source for the stone shaders. UVs repeat every two metres. The URP builder uses the shared scan with the V2 `Stone Mask.png`, an AO, metallic and smoothness repack. The Blender masonry finish and night emission currently live in Blender nodes and material assignments. Separate baked joint, weathering and emission-mask textures are pending. [Concrete Wall 008](https://polyhaven.com/a/concrete_wall_008) · [Poly Haven CC0 license](https://polyhaven.com/license)

The Blender review lighting uses the project’s CC0 daylight HDRI, sunlight, AgX, a neutral ground plane and a 1.78 m scale mannequin. The review archive includes 12 individual renders, a matched-lighting V1/V2 comparison, a four-LOD board and a UV sample taken from the imported LOD0 FBX. [Daylight HDRI](https://polyhaven.com/a/kloofendal_48d_partly_cloudy)

## Unity status

The V2 editor command **Helix → Build Metropolitan Tower V2 Showcase** targets the separate `Helix_Asset_Showcase_V2` scene and has a matching `CaptureV2` entry point. The command prepares URP materials, a four-level LOD group, lightweight collision and climbable metadata for the main hulls. Unity batch mode stopped at license activation. The saved Unity prefab and scene, Play Mode screenshots, roof collision checks and Android measurements remain pending. [Unity build log](../../../Logs/MetropolitanTowerV2Build.log)
