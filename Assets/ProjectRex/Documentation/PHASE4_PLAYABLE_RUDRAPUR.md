# Rudrapur Phase 4 · Gameplay recovery

Checkpoint `7c338a0` preserves the complete Phase 3 scene and assets. Phase 4 uses the existing Rudrapur map, streamed tiles, road graph, market passage and roof connections. The earlier Helix City scene still uses its original player controller.

## Traversal and controls

The Rudrapur player uses the same 1.8 m high, 0.30 m radius gameplay capsule with a replaceable animated visual underneath it. The controller supports ground movement, super sprint, jump charge, airborne steering, one air dash per takeoff, vertical wall running, wall exit, roof transition and controlled landing. Wall runs acquire authored collision surfaces. The roof transition checks clearance and support above the same building and advances through capsule movement. Fast movement stops at tiles without near-detail collision and raises their load priority. The scene uses the existing walk, jog, sprint, rise, fall and landing clips with state-driven blend, stride and pose adjustments. The current art and traversal poses are still candidates.

| Action | Desktop | Android |
| --- | --- | --- |
| Move and look | WASD and right mouse drag | Left stick and a separate right-side drag |
| Walk or jog | Hold Left Alt for walking | Partial or full stick travel |
| Sprint or super sprint | Hold Left Shift or Left Ctrl | Cycle Jog, Sprint and Super with the speed button |
| Jump | Tap Space for a short jump. Hold and release for a charged jump. | Tap or hold and release Jump |
| Wall run and exit | Press E facing a wall in reach. Press E or Space to exit. | Context button shows Wall or Exit |
| Air dash | Press E in the air away from a climbable wall | Context button shows Dash |
| Environment | T cycles weather and M opens the city map | Weather and map buttons |

Rudrapur’s world component has adjustable travel speeds, jump charge and reach, stick radius, look sensitivity, button size and independent right and bottom insets. Starting targets are 1.8 m/s walking, 4.5 m/s jogging, 7 m/s sprinting, 18 m/s super sprinting, 10 m/s wall running, a 12 m charged-jump apex and a 12 m open-air dash. Offline math tests measured the tuning with discrete time steps. Play Mode and device tuning remain pending.

## Unity and Android status

The official Unity CLI returned a Unity Personal result after activation. A fresh native validation and a second native bake attempt both exited at licensing. Unity 6000.0.23f1 reported licensing-client signature validation code 10 and no valid Editor license. A standalone macOS signature check succeeded outside the sandbox, so the Editor log is the evidence of the failing validation. The replacement Apple Silicon Editor download is 4,956,862,759 bytes before unpacking. Free space fluctuated between 3.6 and 4.6 GiB during the audit. No external volume was mounted. ADB started successfully and listed no connected devices. [Official Unity 6000.0.23f1 release](https://unity.com/releases/editor/whats-new/6000.0.23f1) · [Unity Hub license management](https://docs.unity.com/en-us/hub/manage-license)

| Check | Result |
| --- | --- |
| Rudrapur map, Phase 2 and Phase 3 geometry regressions | Passed offline |
| Phase 4 speed, charge, jump and dash math | Passed at discrete 20, 30, 60 and 120 Hz |
| Spawn, market passage, tile boundary, three wall approaches and adjacent roof bounds | Passed offline against authored geometry |
| C# runtime and Editor compilation | Passed with Unity’s Roslyn compiler and the installed assembly references |
| Native shader import, candidate rig import and prefab baking | Blocked at Editor licensing |
| Full Play Mode benchmark, live traffic, rain, wall casts and collision response | Pending native run |
| Gameplay captures, Android development APK and physical device profiles | Pending Editor recovery and a connected device |

## Reproducible verification

The native bake command validates the scene, runs the existing building, prop and baseline vehicle prefab baker, bakes Kael V2 through the Humanoid importer, and writes nine refreshed vehicle prefabs with their wheel pivots, materials, LODs and collision. The existing Explorer prefab supplies the replaceable visual before the candidate is baked. From the repository root, set `UNITY` to the executable inside the clean signed Editor and run the benchmark without `-quit`. A rendered invocation can save a screenshot under `Logs/RexPhase4`. Use a fresh log path for each attempt.

```sh
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod ProjectRex.RexPhase4PlaySmoke.Run \
  -logFile /tmp/rex-phase4-play.log

"$UNITY" -batchmode -nographics -quit -buildTarget Android -projectPath "$PWD" \
  -executeMethod ProjectRex.RexEditor.BuildAndroid -logFile /tmp/rex-phase4-android.log
```

The benchmark spawns at `(966, −555)`, follows the east footway, crosses into Gulmohar at `z = −402.623`, and returns through the same service passage. It performs a super sprint, charges and lands a jump, runs onto the roof of REX-BLD-08, jumps to REX-BLD-07 and air-dashes to street level. It attempts wall-to-roof runs at REX-BLD-23 and REX-BLD-11, checks the timed signal and monsoon, and returns to spawn. The geometry reached the offline check. `Logs/RexPhase4/PlayMode.json` records the first actual runtime failure or the tests that passed.

Install the fresh APK at `Builds/ProjectRex/Rudrapur-Phase4-Development.apk` on a connected device. The development player’s Profiling control writes one 60-second JSON report per selected segment under the Android application’s persistent files. Record Walking, Traversal and a late Thermal segment after sustained play. The recorder collects FPS, median and p95 frame times, CPU and GPU timing where supported, peak profiled memory, draw calls, submitted triangles and tile-build latency. A value of `-1` means unavailable. Submitted triangles are pipeline statistics. Use Android thermal and memory diagnostics separately and measure end-to-end touch response from external capture. No physical-device samples exist yet.

```sh
adb install -r 'Builds/ProjectRex/Rudrapur-Phase4-Development.apk'
adb shell dumpsys thermalservice
adb shell dumpsys meminfo com.projectrex.rudrapur
adb pull /sdcard/Android/data/com.projectrex.rudrapur/files Logs/RexPhase4/Device
adb shell screenrecord --time-limit 120 /sdcard/Download/Rudrapur-Phase4-Gameplay.mp4
adb pull /sdcard/Download/Rudrapur-Phase4-Gameplay.mp4 Logs/RexPhase4/
```
