# Phase 6 production asset integration

Phase 5 is preserved at `2702ac7`. The pre-edit checkpoint for Phase 6 is `d50c447`. The delivered source checkpoint is tagged `phase6-art-integration`. The current world remains 3,000 × 3,000 m with 448 buildings, 317 blocks, 298 local street links, six districts and 51 additive streaming sectors.

## Source and runtime integration

- Installed Blender 4.5.17 LTS from the official Apple Silicon image after verifying its SHA-256 checksum. Installed the official MPFB 2.0.18 extension for authoring. See [Blender](https://www.blender.org/releases/4-5/), [MPFB](https://extensions.blender.org/add-ons/mpfb/) and the [CC0 core asset licence](https://static.makehumancommunity.org/about/license.html).
- `Tools/Blender/build_characters.py` generates a weighted MPFB-derived body with original colouring, jacket trim, cargo pocket geometry and gait clips. The FBX carries three body LODs, a skeleton with fingers, named material slots and the seven in-place actions. The editable Blender file is stored alongside the script. Runtime variants reuse the same character FBX and differ in jacket colour. It remains a first-pass costume and face with shared anatomy, no photographic skin textures, and no distinct female or specialised uniform meshes.
- `ProductionArt.cs` imports the character as Humanoid and creates the locomotion controller. The player and six civilian outfits use it. Idle, walk, jog and sprint clips blend by measured speed. Ground and vertical velocity choose rise, fall and landing states. The original CharacterController, lift, stairs, camera input and movement code still own gameplay motion. There is no IK, pivot turn, strafing or hard landing authoring yet.
- `Tools/Blender/build_vehicles.py` generates a sedan, taxi, SUV, delivery van and shuttle as separate FBXs. Formed lofts create the body and glazing, and trim includes light lenses, mirrors, bumpers and rims. Near and middle models share four wheel pivots. Their runtime rotation is derived from distance travelled. Existing collision boxes and route ownership stay at the prefab root. No new vehicle categories, traffic planner or parking AI were added.
- The street pass covers the approximately 340 m commercial avenue along the south plaza and adjoining blocks. It adds shelter and bench meshes, light standards, two warm pools, a brighter sky response on facade glass, and closer third-person framing with smoothed follow and camera collision. The two original shops and their interiors are retained. This route is a working asset integration, with material detail and storefront variety still below the requested production benchmark.
- Six quiet, original mono ambience loops crossfade between district profiles with two AudioSources. They are synthesised wind, hum and traffic-like beds. Positional recordings, distinct voices, birds, vehicles and machinery cues are still open.
- Previous traffic/pedestrian loops continue to run. Turns are smoothed. No connected dynamic routing, pedestrian crossing logic, crowd pooling or rooftop graph was implemented. Existing collidable roofs, roof stairs and lift remain available. No final combat or superhuman ability was added.

## Regenerate art

From the project root, install and enable the [MPFB extension](https://extensions.blender.org/add-ons/mpfb/) in Blender 4.5. Use the following commands only when editing the generated source art. Normal Unity regeneration uses the checked-in FBXs and preserves manually authored materials elsewhere.

```sh
blender -b --python-exit-code 1 --python Tools/Blender/build_characters.py
blender -b --python-exit-code 1 --python Tools/Blender/build_vehicles.py
python3 Tools/Blender/build_ambience.py
```

Use `/Applications/Blender.app/Contents/MacOS/Blender` if it is outside PATH. Then run **Helix → Generate Downtown** in Unity. The import hook applies to the Production art directory. The wardrobe, Avatar, Animator and vehicle pivot setup are recorded in [ART_MANIFEST.md](ART_MANIFEST.md).

## Validation and viewing route

Unity static validation passed for 100 deterministic layouts, 32 core prefabs, 12 pilot meshes and 52 scenes. The final Play Mode run passed all 32 checks with zero runtime errors. The four additions verify the Humanoid Avatar and controller, original capsule dimensions, travel feeding the locomotion blend parameter, and wheel pivot rotation on moving traffic. All 28 previous checks passed, including the lift, rendered sign occlusion, bridge traversal and streamed collision. The result is recorded in `Logs/DowntownPlaySmoke.json`.

The 67 MB ARM64 IL2CPP development APK built successfully at `Builds/HelixCity-Android.apk`. Package ID `com.helix.city`, minimum API 23, target API 35. APK metadata, v1/v2 signatures and archive integrity verified. The prior APK was preserved as `Builds/HelixCity-Phase5-Android.apk`. ADB listed no attached phone, so installation, touch controls, device performance and thermals remain unmeasured.

Start from the default spawn by Switchback Records. Follow the south side of the plaza, then use the existing crossings to walk the avenue across the west and east adjoining blocks. The route runs roughly from x = −170 m to x = 170 m along z = −60 m. Use the development panel to compare daylight and night and to run the existing 90-second profiling sampler. The 17 captures are from Unity Play Mode. Run `HelixPhase3Capture.RunProduction` from a graphics-enabled batch Editor to reproduce them. The archive includes the matched Switchback comparison with Phase 5.

## Remaining priorities

- Author actual skin, eye, hair, fabric and leather maps, distinct body and wardrobe meshes, plus motion captured or hand-polished foot-planted locomotion. Reuse the imported Humanoid rig and preserve the controller capsule.
- Add the next vehicle body types, finish wheel arches, tune steering animation and profile the two LOD levels on Android.
- Complete deeper facade, rooftop, landmark and vacant block art after establishing the ground-level quality target. Add the rooftop graph and debug clearances. Introduce graph routing, signal-aware pedestrian states and bounded pools before increasing population.
- Run the Phase 5 90-second device route on Low, Medium and High, then run a separate sustained thermal and touch pass. No attached device has been detected for this phase.
