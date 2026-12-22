# Variable roadside turnouts — finite integration, 2026-12-22

User requirement: irregular widths/lengths and only genuine straight intervals including both tapers. Initial menu turnout stays on the left. No imported route geometry.

## Implementation
- Immutable seed-based TurnoutLayout, widths 2.8–6 m, plateau lengths 12–50 m, different entry and exit lengths. Quintic smoothstep has zero first and second derivatives at the joins. Maximum taper derivative 0.4 (provisional). Minimum straight margin 8 m on both ends and 80 m minimum spacing, with additional seeded variation. Not every straight has sufficient room.
- Side choice requires a natural world-space height callback. Sample the full pocket+tapers, plus 1 m support apron; reject road grade over 5.5%, maximum cut/fill request over 2 m or mean over 1.2 m. Compare left/right suitability with seeded tie-break; reject both if neither qualifies. These are provisional game design thresholds. Initial left turnout uses the approved 3.2 x 32 m plateau and fails explicitly if unsuitable. The actual natural terrain tile sampler is not yet implemented; the probe supplies a synthetic smooth height function.
- Preserve the 6.5 m travel corridor. Move only the outer paved and shoulder edges on the selected side. The current five-column road mesh carries physical-metre UVs and shared curve/taper normal calculations; future road markings need independent geometry/material data for the unchanged lane boundary.
- RoadFootprintClearance samples convex swept quads at approximately 1 m (actual asymmetric extents). Checks planar overlap for every nonadjacent potentially overlapping pair and a 2 m nominal buffer away from legitimate local joins, using a spatial hash and 2.5 cm edge approximation allowance. Adjacent convex cells share a cross-section. Height is not an exemption. More selective than reserving 10.25 m on both sides of the route. An overlapping layout is rejected as a whole; deterministic regional candidate retry and bounded historical occupancy are future work. This sampled check is not a continuous-geometry proof.
- SerpentineRoadStream builds the same optional layout meshes/colliders and conservatively expands chunk bounds for widening. The connected route tracker permits a larger signed offset only within the actual pocket; normal-road limits and hard respawn policy are unchanged. Finite diagnostic track, no production terrain/props yet.
- VariableTurnoutProbe builds the finite synthetic route using the same mesh builder, validates road seam/normals/UVs, all widened edge positions, positive triangles and spatial bounds, raycasts pocket/shoulder surfaces, and parks the real calibrated AE86 in the narrowest generated non-menu pocket. It does not claim visual acceptance or manual driving.

## Independent numerical checks
A separate JS approximation of sampled quad/SAT math (not C# or Unity execution) accepted a 15 m radius hairpin and a finite monotonic-Z fixture with three 6 m turnouts, rejected a closed loop. The C# tests also cover an ordinary road whose opposing pockets create a nonlocal footprint conflict, deterministic generation, suitable side/rejection, tapered joins, width profile and asymmetric route tracking. User subsequently reported all checks successful; individual logs were not supplied.

## Verification on the reference Mac
1. Fetch/pull main, let Unity compile.
2. Run VariableTurnoutTests (6), RoadFootprintClearanceTests (5). Run directly affected regression RouteRetreatTests (6); optionally rerun MountainRetreat test to confirm prior validated road-only path.
3. Nihongo Ride > Open variable turnout test. Press Play; allow up to 8 simulation seconds after the initial mesh build. Expected Console marker VARIABLE TURNOUT TEST PASSED, >=4 turnouts, four grounded wheels, lateral margin >0.25 m, stable hold >=1 s, zero/negligible seam gaps. Send report.
4. Proceed to deterministic nonoverlapping endless progression, shared smooth spatial terrain and production bounded streaming only after verification.

No new project assets or desktop build changes. No actual Web FPS/memory measurement.

