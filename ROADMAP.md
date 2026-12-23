# Web-first roadmap
F01: Unity URP editor project and Web build baseline; single-scene ride lifecycle.
F02: AE86 import, calibration, basic physics and keyboard controls.
F03: finite 1–2 km mountain pass, roadside turnout, terrain, PBR asphalt and guardrails.
- Seeded 1.68 km road geometry, lane/shoulder meshes and collider probe passed in Unity (240 rays; zero seam gap); EditMode result not separately reported. See [mountain road geometry](docs/mountain-road-geometry.md).
- Near-road terrain strips and collider probe passed in Unity (410 rays; zero edge/seam gaps). See [mountain terrain](docs/mountain-terrain.md).
- Integrated turnout widening and stationary AE86 probe passed in Unity (187 rays and four grounded wheels). See [mountain turnout](docs/mountain-turnout.md). Distant terrain, route following and infrastructure remain open.
F04: minimal live-world menu, camera blend, audio and first browser ride.
F05: improve road, vegetation, infrastructure and vistas.
F06: endless streaming, atmosphere, additional cars and traffic.
F07: optimized Web Alpha.
Desktop deferred. Test only affected modules except milestone integration.

## Approved atmosphere
Dynamic Dawn is the only supported atmosphere. See [canonical specification](docs/dynamic-dawn.md). It supersedes any fixed lighting or full day-cycle proposals above.

## Mandatory visual acceptance gate before First Ride
After all prerequisite implementation, integration and calibration, deliver a real browser Web URP build with the stationary AE86 in the live main-menu scene. See [visual acceptance](docs/visual-acceptance.md). Obtain user approval before progressing to public driving acceptance. This is not a concept render or an early placeholder demo.

## Approved endless-road sequencing
See [endless road architecture](docs/endless-road-architecture.md). After turnout calibration, prioritize curvature-based route extension, variable straight-section turnouts, bounded streaming, pooling/floating origin, endurance and Web profiling before large-scale scenery population. Existing visual acceptance gate remains mandatory.

## Limited backtracking
Approved 1000 m retreat from maximum route progress, hard forward respawn, spatial road residency. Finite diagnostic implementation and targeted tests added; user reported passed (detailed individual logs not supplied). See [limited retreat](docs/limited-retreat.md).


## Variable turnouts
Deterministic straight-only turnout layouts, terrain-side scoring, swept footprint clearance, optional streaming/route tracking integration and collider/park probe implemented; user confirmed all checks successful. See [variable turnouts](docs/variable-turnouts.md).


## Indexed endless regions
Bounded seeded region generator, disjoint world-space bands, exact portals, local reserved footprint checks, four-region LRU and long-ID spatial chunk selection implemented. User reported the preceding mathematical checks passed (individual endurance output not supplied). Shared terrain, actual endless meshes and Web frame budgeting remain open. See [endless regions](docs/endless-regions.md).


## Shared mountain terrain
Seeded world-space mountain height oracle, compact blended road constraints, shared normal halos, support underlay and actual tile/road collider probe implemented. Unity verification pending. Mixed LOD stitching, terrain residency/production indexed turnout planning and final atmosphere/visual acceptance remain open. See [world mountain terrain](docs/world-mountain-terrain.md).


## Terrain calibration and LOD
Corrected terrain probe and strict near-road zone passed locally (seed 2026); outer slope limits now advisory. Retain normalized 12 m kernel as experimental baseline. Next: mixed-resolution seam stitching, spatial LOD residency and Web frame budgeting. 16 m grid sampling enabled as a prerequisite, not a complete LOD implementation.

## Priority revision: five landscape conditions only
The canonical five-condition acceptance section in docs/endless-road-architecture.md supersedes earlier mandatory slope-zone acceptance, including near-road slope caps. Stop slope optimization unless necessary to satisfy those five conditions. Order: mixed LOD seams and normals; spatial residency including 180-degree turns and nearby branches; bounded streaming/pooling and floating origin; targeted integration/endurance and Web profiling; scenery; stationary browser visual acceptance; driving acceptance. Preserve Web-first and affected-module testing policy.
