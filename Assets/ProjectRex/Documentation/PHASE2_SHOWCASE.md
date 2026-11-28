# Phase 2 · Bazaar Avenue

The Rudrapur scene references the new artwork at the original spawn. The 180 m showcase extends along the existing avenue from z = −560 to −380 m. It includes both sides of the avenue and the Gulmohar west market court. Thirty authored buildings replace 14 overlapping Phase 1 plots in this corridor. The original world layout, district and road graph data still drive terrain, streaming and the map. The surrounding plots retain their earlier art pending visual and Play Mode approval.

## Work delivered

| Area | Phase 2 implementation |
| --- | --- |
| Architecture | Thirty building designs covering houses, apartments, a clinic, hotel, restaurants, grocers, a bank, school, offices, workshops, arcade and construction. The models use inset glazing, balcony rails, awnings, drainage, grilles, shutters, tanks, rooftop access structures and service equipment. Two adjacent roofs have exterior stairs and a link. Façades and shells use simplified exterior collision. |
| Market | Twenty-four placed stalls across ten categories, two dense aisles, multilingual entrance boards, overhead lights, seating and parked vehicles. Produce, fish, cookware, textiles and small goods are modeled at representative stalls. A 3.25 m opening through the frontage connects the court to the original avenue. |
| Traffic and props | Nine original vehicle models with two detail levels. The existing left-hand traffic system uses the shared vehicle meshes and adds two avenue circuits. New street assets include electrical poles and cables, shelters, drains, trees, bus-stop signs and intersection fixtures. Four existing animated character outfits supply pedestrians. A dedicated crossing circuit uses the marked crosswalks and passes nearby pedestrians into the traffic braking check. |
| Surface and lighting | A 2048 × 1024 shared PBR atlas with 32 tiles stores color, normals, metallic, occlusion and smoothness. A separate multilingual sign atlas preserves readable script. The scene has an URP post-processing profile, a local reflection probe and a four-light pool. Lamps and selected panes respond to the existing time of day. Road patches and cracks supplement the scanned asphalt and existing monsoon system. |
| Delivery | Packed Blender master in `Tools/ProjectRex/Phase2/BazaarAvenue_Phase2.blend`, FBX building gallery, compressed mesh libraries, layout/collision manifest, Unity materials and scene wiring. **Project REX → Bake Bazaar Phase 2 prefabs** saves 30 building, nine vehicle and 17 prop prefabs into `Art/Generated/`. |

## Review and verification

The runtime artwork comprises nine spatial batches. The exported near surface meshes contain 343,692 triangles and their far meshes contain 29,962. Sign and collision meshes are counted separately in the layout manifest. Shared mesh references and materials let compatible vehicle draws use instancing. Streaming, file size and triangle counts were checked offline. Actual CPU/GPU time, memory, shader stripping, occlusion and mobile frame rate require Play Mode profiling.

The Python checks reopened all seven mesh payloads and checked triangle indices, finite positions, UVs, normals and triangle areas. All collision boxes clear the avenue lanes, the cross street and the central market passage. Blender reimported the FBX building gallery. The C# runtime and Editor assemblies compiled using the installed Unity references. Unity closed during licensing before native import, prefab baking and Play Mode checks.

The nine numbered images in `Screenshots/ProjectRex/Phase2` are Blender renders of the exported environment. The first three have matched Phase 1 views under the same review lighting and camera. The monsoon image uses staged Blender rain. The people in these renders reuse posed review meshes. The runtime scene uses its own rain particles and animation systems.

This is a showcase art pass. Remaining work includes the other Ward blocks, higher-fidelity character and rider art, interactive shop interiors, working intersection signal phases, expanded pedestrian behavior and native validation of roof access and parked-vehicle collision. The approved visual target and measured performance gate remain open.

### Unity activation on this Mac

The CLI sees the signed-in account and reports Unity Personal assigned. `unity license activate --personal --accept-eula` returned success. The 6000.0.23f1 Editor still reported `No valid Unity Editor license found`. macOS `codesign --verify --strict` independently reported an invalid signature on that Editor's bundled `UnityLicensingClient.app`. At diagnosis the disk had 916 MB free. The installed Editor with its modules occupies 8.6 GB.

1. Free enough disk space for a clean Editor installation alongside the existing copy. Open the current Unity Hub and sign in with the Unity ID that has the Personal entitlement.
2. In Hub **Licenses**, select **Refresh** and confirm Unity Personal is active. If Hub leaves it inactive, choose **Add license → Get a free personal license**, review the terms and accept them.
3. In Hub **Installs**, install a clean Apple Silicon **6000.0.23f1** copy using the official archive. Leave the project folder and its existing `ProjectVersion.txt` in place.
4. In Hub **Projects**, add the existing `project helix` folder and open it using the fresh Editor. In Unity, run **Project REX → Validate Rudrapur assets**, then open Rudrapur and press Play.

[Unity Hub license activation](https://docs.unity.com/en-us/hub/manage-license) · [Unity Editor archive](https://unity.com/releases/editor/archive)

## Rebuild

Bake the surface maps with `python3 Tools/ProjectRex/Phase2/bake_surfaces.py`. Run `swift Tools/ProjectRex/Phase2/draw_showcase_signs.swift Assets/ProjectRex/Art/Textures/Showcase_Signs.png` for the sign atlas. Run the Blender script `Tools/ProjectRex/Phase2/build_showcase.py` from the project. The optional `--baseline` flag takes a directory of Phase 1 review mesh buffers. Verify the packed geometry with `python3 Tools/ProjectRex/Phase2/verify_showcase.py` and the retained layout and scene references with `python3 Tools/ProjectRex/verify_layout.py`.
