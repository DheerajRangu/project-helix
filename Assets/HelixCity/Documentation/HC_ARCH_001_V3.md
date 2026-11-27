# HC_ARCH_001 V3 | Metropolitan Exchange materials

The V3 master uses V2 tower geometry and metre-scale UVs. Blender reimported the four V3 FBXs and verified that their mesh counts, vertex positions and triangle counts match V2. The Unity showcase builder reuses the 388-triangle V2 collision export. The lobby is exterior-only.

| Visual export | Triangles | Meshes |
| --- | ---: | ---: |
| LOD0 | 57,610 | 45 |
| LOD1 | 17,234 | 39 |
| LOD2 | 5,360 | 31 |
| LOD3 | 1,124 | 17 |

## Shared material library

The actual 1024 × 1024 PNG textures live in `Art/Production/ArchitecturalMaterials`. `Tools/Blender/bake_metropolitan_materials.py` rasterizes the architectural patterns and combines them with image data from the checked-in CC0 concrete scan. Blender reads the exported maps. The V3 scene packs the textures it uses.

| Family | Materials and detail |
| --- | --- |
| Limestone | Cool pale stone with staggered mortar joints, per-block tint variation, scan detail and restrained dirt near seams. |
| Granite | Darker stone for the entrance plinth and curb. It shares the scan source and uses a distinct tint. |
| Trim | Limestone trim sheet with repeating ribs and shared joint detail. |
| Bronze | Brushed directional lines, roughness variation and scan-derived oxidation. |
| WindowAtlas | Four repeating blue-grey tone bands and a separate warm/cool emission map. Existing warm-window geometry selects the occupied openings in the night render. |

Each family has BaseColor, Normal, AO, Metallic, Roughness and MetalSmooth. WindowAtlas adds Emission. BaseColor is imported as sRGB. Normal, mask and emission maps use linear data. The URP pack stores metallic in red, AO in green and inverse roughness in alpha. The export check verified these channels against the individual maps. The window atlas repeats over existing UVs, so warm and cool regions can appear within one pane. Fully furnished storefronts and window-by-window occupancy control are outside this pass.

The master uses the existing Meridian vehicle and Helix humanoid, surrounding review models, scanned street materials, paving, entrance fixtures, curb and lamp geometry. Those stage objects remain outside the tower FBX collections. The night view uses the emission map on a selection of tower panes and scene lights for the canopy, avenue, crown and antenna. The matched V2/V3 frames share the street, camera and daylight setup. [Poly Haven CC0 license](https://polyhaven.com/license) · [Concrete scan](https://polyhaven.com/a/concrete_wall_008) · [Daylight HDRI](https://polyhaven.com/a/kloofendal_48d_partly_cloudy) · [Asphalt](https://polyhaven.com/a/asphalt_track) · [Pavement](https://polyhaven.com/a/pavement_01)

## Unity handoff

The V3 showcase command resolves shared URP Lit definitions and configures texture colour space, compression and repeat wrapping. The occupied glass has its emission texture assigned with the day intensity set to zero. A night setup can raise the occupied material's emission colour and add the corresponding scene lights. The Blender street set, scene lighting and camera are review assets. The separate Unity scene, prefab, Play Mode screenshots, LOD transitions, traversal and Android performance require an activated Unity Editor.
