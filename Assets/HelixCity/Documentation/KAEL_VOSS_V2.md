# Kael Voss V2

HC_CHAR_001 V2 is a review candidate on the existing 64-bone Helix rig. It improves the outfit construction, facial controls and texture coverage. It falls short of the supplied realistic turnaround, especially in the face, hair, fabric drape and garment fit in motion. Keep the existing playable character while this pass is under review.

## Source and exports

The editable `HC_CHAR_001_V2_KaelVoss.blend` and the FBXs are in `Assets/HelixCity/Art/Production/Characters/HC_CHAR_001_V2/`. Kael V1, its model exports, the player controller and the gameplay capsule were preserved. The V2 Blender source keeps the original rig scale so the existing clips can be reused. The candidate prefab builder scales the visual to 1.82 m.

| FBX | Triangles | Skinned meshes | Content |
| --- | ---: | ---: | --- |
| LOD0 | 34,463 | 6 | Seven locomotion takes and seven facial targets |
| LOD1 | 14,103 | 3 | Reduced body, clothing and hair |
| LOD2 | 5,849 | 3 | Distant silhouette |
| FluxModules | 1,844 | 42 | Independent effect and armor attachments |

The near model has distinct jacket, lined collar, Henley, cargos, sneakers and fingerless gloves. The head reuses and reshapes existing topology, with separate eyes, brows, lashes and a scar. The Blender source includes a subdivided head for further sculpting. Blink, jaw and expression targets are available on the near head. The swept hair cap carries directional surface detail. The face still needs an original production sculpt and retopology, and the hair needs finer clumps and a more irregular hairline. Some garment joins and folds remain visible in review poses.

The texture folder has 1024² skin and 2048×1536 wardrobe sets with base color, normal, roughness, metallic, AO and a packed URP mask. Both sets were generated for Helix. The wardrobe atlas also supplies the hair, eye and armor surfaces. It was authored directly in texture space. A production high-to-low sculpt bake and production skin and hair shading remain outstanding.

## Motion and powers

The seven existing rig actions are Idle, Walk, Jog, Sprint, Rise, Fall and Land. `KaelV2_MotionReview.blend` and the eight motion videos show locomotion blends, jump and landing, and new blocking for super sprint, vertical wall run, air dash and a staged Flux transformation. This pass retains the original locomotion actions. Polished replacement cycles, foot plants, corrective garment shapes and the rest of the traversal suite remain outstanding.

The studio previews show Dormant, Awakened, Flux Edge, Adaptive Armor, Ion Surge, Mass Field and Overdrive. The modular FBX contains skinned plates, traces, arcs and debris. The transformation clip stages those attachments and returns to Dormant. Leg armor, collision, dynamic debris pooling and full transformation animation are still outstanding.

## Verification

All four FBXs were reimported into Blender. The geometry report records the unchanged 64-bone count, triangle counts, normalized vertex weights and a maximum of four bone influences. The near FBX round-trip preserved all seven locomotion takes and facial targets. UVs and the image references on the reopened Blender source were also checked.

`Screenshots/KaelVossV2/KaelVossV2_Review.zip` includes the Blender studio and street stills, UV layout, LOD comparison and eight motion videos. The street portrait uses the existing Helix Street V2 scene.

The editor entry point **Helix → Characters → Build Kael Voss V2 candidate** prepares an independent URP prefab using the existing movement controller. Unity activation is still required to verify the Humanoid Avatar, material appearance, active camera, collision, LOD behavior and touch controls. Android performance remains unmeasured.
