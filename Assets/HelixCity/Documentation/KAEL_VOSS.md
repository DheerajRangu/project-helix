# Kael Voss | Fracture

Kael is 25 years old and 1.82 m tall. He gained Adaptive Flux during the fictional Blackwall research incident. The supplied portrait guides the grounded streetwear and copper-red right forearm trace. The Unity candidate builder scales the visual to the target height. The Blender master uses the existing Helix rig's source scale.

## Character candidate

The visual pass gives Kael a charcoal jacket, a raised burgundy collar, a grey shirt, dark cargo trousers, fingerless glove shading and sneaker colours. Swept hair locks, zipper lines, the fractured emblem and the right eyebrow scar are skinned details. The character uses the existing clothed body mesh. The model still has visible body-painted garment boundaries, basic footwear, a stylized face and simple pockets. The portrait remains the reference for a future tailored clothing and facial-detail pass.

`KaelVoss.fbx` includes the three existing body LOD meshes and the seven locomotion and jump clips. The added outfit detail meshes belong to the closest LOD in the candidate builder. The separately exported `KaelVoss_FluxVisuals.fbx` uses the same skeleton. Its copper filament, cyan arc, graphite forearm and violet orbit are visual prototypes. The editable Blender master groups these effects by state for previewing Awakened, Ion, Adaptive Armor and Overdrive alongside Dormant.

## Adaptive Flux design

| Family | Visual language | Planned gameplay |
| --- | --- | --- |
| Flux Filaments | Copper-red forearm traces and graphite armor | Flux Edge, Filament Lash and Adaptive Guard |
| Ion Surge | Cyan electrical arcs | Ion Bolt and Thunder Step |
| Mass Field | Violet field contours | Gravity Grip and Mass Crush |
| Overdrive | Layered Flux, Ion and Mass effects | Temporary fusion with combined abilities |

The traversal and combat targets from the brief cover super sprint, wall runs, vaults, assisted jumps, gliding, dashes, grappling, shockwaves and landings. They are design targets. This asset pass implements the character and visual state meshes. Ability logic, speed tuning, transformation animation, combat, parkour and traversal animation still need implementation.

## Verification

Blender reimported both FBXs. Each had a 64-bone armature, UV layers, finite positions and no zero-area faces at the audit threshold. The base FBX contains 38 mesh objects and 31,817 triangles across all LODs and accessories. The effects FBX contains four skinned meshes and 378 triangles. Idle, Walk, Jog, Sprint, Rise, Fall and Land were present in the base file.

The editor entry point **Helix → Characters → Build Kael Voss candidate** prepares a separate URP prefab using the existing locomotion controller. Unity import, avatar retargeting, deformation and Android performance await editor validation. The Blender reviews show the asset and effect combinations. They are not gameplay captures.
