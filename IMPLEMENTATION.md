# HELIX CITY development record

## Completed

- Created and opened the Unity 6.0.23f1 URP project; URP 17.0.3 and Input System 1.11.2 resolved.
- Generated the 400 × 400 m Downtown slice at seed 17321: grid roads, sidewalks, pocket park, plaza, estuary edge, Helix Tower, 32 buildings and 16 additive building sectors.
- Generated reusable building and street population assets, facade/sky/water shaders, collision, roofs, shop interiors, LODs, traffic, signals, pedestrians, mobile controls, map, save/load, day/night, weather presets and quality settings.
- Fixed Unity's `ShadowQuality` compile ambiguity and traffic-signal `MaterialPropertyBlock` construction errors found during Editor runs.
- Static validation passed: 100 layouts, reproducible configured seed, nine tower silhouettes, building prefabs and all 17 build scenes.
- Editor Play Mode smoke passed 12 checks covering initialization, movement/jump, map state, traffic, pedestrian animation, clock, rendered camera and sector streaming. Screenshot: `Logs/DowntownCamera.png`.
- Android Build Support, SDK, NDK and OpenJDK installed. Built `Builds/HelixCity-Android.apk` for ARM64 IL2CPP (37 MB, package `com.helix.city`, min API 23, target API 35); archive and v1/v2 APK signatures verified. Unity Personal was activated via Hub after the CLI-only entitlement did not register locally.
- Updated project README and validation record to reflect the generated, tested state and remaining acceptance work.

## Not yet verified

- Phone touch controls and device rendering/performance. No Android device was attached.
- iOS export, full storefront/roof traversal, all-road visual inspection, save/load walkthrough and extended traffic signal observation.
- Production asset polish, all six districts, audio, rain and safe high-speed streaming.

## Run locally

Open this project in Unity Hub using Unity 6000.0.23f1, open `Assets/HelixCity/Scenes/Downtown.unity`, then press Play. Use **Helix → Generate Downtown** to rebuild generated scenes and **Helix → Validate Generated Project** to rerun static validation. See `README.md` and `Assets/HelixCity/Documentation/VALIDATION.md` for controls, build steps and acceptance gaps.
