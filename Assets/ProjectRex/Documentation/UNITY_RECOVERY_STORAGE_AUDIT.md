# Unity recovery storage audit

The internal volume had approximately 3.6–4.6 GiB available during the checks. The official Unity 6000.0.23f1 Apple Silicon Editor download alone requires 4,956,862,759 bytes. Extraction, the Android modules and a development build need additional working space. A second install could not be started with the current headroom. No external volume was mounted.

| Location | Approximate size | Finding |
| --- | ---: | --- |
| Existing `~/Applications/HelixUnity/6000.0.23f1/Unity.app` | 8.6 GiB | Only Editor bundle found. Unity’s own validator rejects its licensing connection. Preserve the existing installation while testing a replacement. |
| Existing sibling `PlaybackEngines/AndroidPlayer` | 7.1 GiB | Existing Android tools. Preserve along with the original Editor. |
| Project `Library` | 4.1 GiB | Generated cache, including 2.7 GiB Bee and 1.2 GiB PackageCache. A fresh import rebuilds it and downloads missing dependencies. |
| Unity user caches | 197 MiB combined | Approximately 173 MiB Unity Editor cache and 24 MiB Unity cache. |
| `Builds` | 203 MiB | Four exported Helix City APKs. They predate the Rudrapur Phase 4 build. |
| `Screenshots` | 662 MiB | Exact hashing found 83 redundant standalone image copies, or approximately 100 MiB. The Phase 2 and Phase 3 Rudrapur ZIP archives together use approximately 8 MiB and deliberately repeat most of the corresponding loose review images. |
| Known REX temporary files | Approximately 78 MiB | The largest are the 64 MiB Swift compilation cache and 12 MiB offline scratch build. The staged preview images and individual compile outputs are smaller. |
| Git database and Phase 3 Blender source | 1.2 GiB and 42 MiB | Preserve the repository and master scene. |

## Cleanup candidates for approval

Closing Unity and deleting the generated `Library/Bee` cache would reclaim approximately 2.7 GiB. Clearing the project PackageCache would add approximately 1.2 GiB and require downloading packages again. The verified image duplicates, old APKs and temporary files offer comparatively little space. Tracked duplicates should stay with the project review history. No cleanup was performed. The cache candidates alone do not provide room for a side-by-side Editor and Android build setup.

Use Unity Hub to install the signed Apple Silicon Editor and the official Android Build Support, SDK, NDK and OpenJDK modules on a sufficiently large volume. Refresh Unity Personal from the Hub and open the existing repository. [Official Unity editor release and component installers](https://unity.com/releases/editor/whats-new/6000.0.23f1) · [Unity Hub license management](https://docs.unity.com/en-us/hub/manage-license)
