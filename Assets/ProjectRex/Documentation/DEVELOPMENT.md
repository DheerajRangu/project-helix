# PROJECT REX · Rudrapur

Rudrapur is a separate Unity 6 URP scene in the existing project. The scene reads `Data/Rudrapur.json` at startup and constructs the initial terrain, roads, characters and Bazaar Ward. `Helix City` remains the default scene in the existing player build. Project REX has its own editor menu and macOS build entry point.

Open **Project REX → Open Rudrapur**, then press Play. Walk with WASD, sprint with Shift, jump with Space and hold the right mouse button to look around. **M** opens the city map. Tap or click land to route, drag to pan and use the zoom buttons or scroll. **T** cycles afternoon, sunset, night and monsoon. The existing mobile joystick and movement buttons are available on mobile builds. **Project REX → Validate Rudrapur assets** checks scene references. **Project REX → Build macOS development player** builds the separate Rudrapur scene after validation.

## Development checklist

| Milestone | Status |
| --- | --- |
| World foundation | An 8 × 8 km terrain envelope, 16 district markers, a coastline, winding river, reservoir and hills. The machine-readable road network has 71 links, four bridge spans and approximately 36.9 km of centerlines. Rail and metro have map alignments. Terrain and roads use 500 m streaming tiles with two detail levels and near collision. |
| Bazaar Ward | A 500 × 500 m first-pass district with 192 plots. Five building families include layered storefronts, varied balcony rails, air conditioners, rooftop tanks and two exterior access stairs. Gulmohar's two paved courts include 32 vendor stalls, bus shelters and English, Hindi and Telugu sign textures. Building interiors remain pending. |
| Living systems | The slice uses the shared third-person controller, animated explorer and civilian prefabs, left-side auto-rickshaw and bus circuits, local pedestrians and vendor proxies. Basic traffic braking responds to the player and same-route traffic. Signal-controlled intersections, citywide spawning, parking and expanded pedestrian behavior remain pending. |
| Weather and navigation | The scene has day, dusk, night and monsoon presets, local rain, a storm flash, damp asphalt shading and market and coastal audio beds. The minimap and full map use the same graph for waypoint routes. |
| Expansion and gameplay | The outer district points identify future places. Detailed construction of the other 15 districts, rail operations, interior and underground networks, cinematic sequences, advanced traversal, powers, missions and destruction remain pending. |
| Validation | The runtime and editor C# assemblies compiled against the installed Unity 6 dependency set. The layout checks verified the connected graph, shoreline clearances, disjoint plot footprints and serialized scene references. An offline C# run produced and checked the mesh buffers, stair surfaces and route results for all 16 districts. Unity rejected both the editor validation and the macOS build attempt because no valid local license was available. Play Mode collisions, shader output, mobile input and device metrics remain unverified. |

The Bazaar Ward façade mesh buffers totaled 161,578 triangles in the offline review. This covers all plots in the test export, with detail concentrated around the market. It is a mesh count and does not establish performance. The Blender views in `Screenshots/ProjectRex` use meshes emitted by the same road, building and vendor generators under separate review lighting. The master map is a schematic from the checked-in layout data.

Run `python3 Tools/ProjectRex/build_layout.py` to regenerate the layout and `python3 Tools/ProjectRex/verify_layout.py` to check it. The sign atlas is already baked. On macOS it can be regenerated with `swift Tools/ProjectRex/draw_signs.swift Assets/ProjectRex/Art/RudrapurSignAtlas.png`.
