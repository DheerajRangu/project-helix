# Phase 2 visual pilot

The pilot covers the retail frontage on Switchback Street and the adjoining Helix plaza block. It keeps 32 buildings and 16 additive sectors. The playable city has the same layout, walk-in shops, rooftop stairs, and third-person controls.

- The road surface is split into carriageways that meet at intersections. The pilot street has granite curbs, parking marks, stop bars, drain grates, a manhole, patch repairs, parked vehicles, lamps, benches, bins, and planting beds. The inner traffic loop follows its lane instead of running over the center line.
- Asphalt, paving, and brick use locally generated 128 px albedo and normal tiles with metre-scale projection, mipmaps, and texture compression. The three shops have different enamel colors and frontage details. Their exterior roof stairs and door openings remain clear.
- Helix Tower has mechanical belts and an observation roof with parapets and a service enclosure. The roof is reachable with development flight. There is no new access route from street level.
- Downtown retains its level core. A collidable graded mesh extends the land around it, marking the bank, riprap, and submerged edge. Water color and foam follow the new shoreline. Multi-island geography, beaches, bridges, and coastal highways remain future work.
- Daylight has a revised sun path and lighter atmospheric haze. Night uses a cool sky and ambient fill, clustered window occupancy, and three shadowless warm streetlights on Medium and High. Low omits those spotlights. URP render scale and shadow distance follow the selected preset.

## Comparing the captures

The first five files under `Screenshots/Phase2/` match the viewpoints and time settings of the original Downtown screenshots. The street shot shows more material and storefront detail at normal gameplay distance. The aerial views show the graded shore around the original road grid. The night skyline shows clusters of occupied floors and clearer silhouettes. Two extra street angles document the pilot in day and night. All are camera renders from Unity Play Mode.

Unity 6000.0.23f1 static validation passed for 100 seeded layouts, 32 building prefabs, and 17 scenes. The final Editor Play Mode run passed all 12 smoke checks, including grounding, jump, rooftop collision, map state, traffic and pedestrian movement, and sector loading and unloading. The report is at `Logs/DowntownPlaySmoke.json`. This run used Unity on Apple M3 and does not measure phone performance.

## Remaining work

The pilot still uses procedural foliage and models. Citywide architecture still has nine tower variants, with no complete 15-template production kit. The other districts, large parks, new vehicle classes, pedestrian crossing and idle behavior, rooftop routes between buildings, and population pooling remain open. No external art assets were imported. There was no connected Android device, so there are no mobile frame time, memory, or thermal measurements for this pass.
