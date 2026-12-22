# Shared world-space mountain terrain — first geometry integration

User reported the indexed endless route checks passed; detailed endurance output was not supplied. This is the next technical geometry gate, not the finished artwork or the required final Web menu visual acceptance.

## Surface
WorldMountainSurface generates one deterministic height field in logical double X/Z coordinates:
- Seeded multi-scale C2 value noise, broad mountain masses and small hill variation. No separate random height per road section or per tile.
- Nearby indexed road segments contribute compact smooth point kernels. The occupied width includes shoulders and an optional immutable turnout layout. The blended terrain considers nearby nonadjacent legs, not only the player's station. A near-road analytic projection refines the centerline position and supports the road plane with an intentional 0.12 m underlay. The 3 m apron and 3 m fade are provisional. A smooth dominance factor suppresses the nearest-branch override as two nonlocal constraints become equally close; the shared kernel blend avoids abrupt branch-height switching. This is a sampled approximation, not a proof of C2 everywhere or a final engineered cut/fill solution.
- Strongly differing road heights may require steep cut/fill, retaining walls or constrained route/elevation selection. The slope is reported, not yet accepted as a production limit.
- Region spatial index uses 32 m cells, 2 m sampled segments and compact 64 m road influence plus width. Four-index LRU by default. Per-sample candidate scratch is reused and segment tangents cached. No visited history retained. Synchronous index construction must be budgeted/prefetched for Web.
- Layout provider can supply deterministic immutable indexed layouts. It must not depend recursively on the final terrain. Future variable turnout planning must query a separate road-only/pre-carved sampler; the probe uses the approved first left pocket and a reserved 6 m test pocket near its selected hairpin, not a finalized terrain-selected layout.

## Tiles and physical support
64 x 64 m tiles; diagnostic spacing 2 m, 33 x 33 points and 2,048 triangles per tile. The same world coordinates and one halo of neighboring samples generate exact shared equal-resolution boundary heights and normals; tile-local Unity mesh positions prepare for floating origin. Mixed-resolution stitching/skirts for terrain LOD (distinct from the road thickness skirt) remain unimplemented.
- Terrain meshes extend underneath the road. The road visuals have side skirts extending from outer shoulders into the support terrain to avoid a floating sheet. Road collider remains the existing upper mesh. No artificial terrain collision on top of road is desired; probe measures actual upper-road/lower-terrain ray gap between .012 and .32 m.
- An indexed switchback fixture is displayed over a 5 x 5 tile neighborhood (320 x 320 m, 27,225 vertices, 51,200 terrain triangles). 25 tiles generated one per frame in this diagnostic, with actual road mesh/colliders and a wide turnout. Checks ≥100 road support rays including wide-pocket rays, 1,320 same-resolution seam samples and 48 terrain coverage ray samples around the hairpin (16 directions x 3 radii, up to 120 m). Actual view occlusion/sky visibility and mixed LOD are not proven by radial coverage rays. Camera is diagnostic only, fog disabled.
- A separate numerical model of two parallel straight legs 40 m apart with a 22 m elevation difference gave zero analytical underlay error and left/right midpoint slope approximately 0.90429/0.90417. Maximum sampled slope about 1.72 rise/run; confirms the need to profile and eventually engineer steep slopes rather than claiming all slopes drivable. This is independent JS modeling, not C#/Unity execution.

## Local verification
1. Fetch/pull main, let Unity compile.
2. Run WorldMountainSurfaceTests (7 EditMode).
3. Nihongo Ride > Open world mountain terrain test. Press Play; wait until 25 tiles build and all support checks complete; CPU timing is unmeasured and depends on Mac. Expected Console marker WORLD MOUNTAIN TERRAIN TEST PASSED. Send the full report. Exit Play afterwards.
4. Then production indexed mesh/terrain streaming, tile residency and mixed LOD stitch checks, origin rebasing, terrain-based variable turnouts, retaining structures and tunnels. Distant ridge/coastal sea/vegetation and weather/material acceptance remain separate later gates. No Web FPS, heap/VRAM or visual acceptance claims.

URP/Web only. No desktop work, external game assets, or new vehicle assets.

## Natural slope calibration, stage 1
TerrainSlopePolicy tests reported successful. NaturalHeight now scales noise wavelengths uniformly by the analytic worst-case gradient bound (sqrt(2)*3.75*sum(amplitude/wavelength)), preserving amplitudes and guaranteeing the uncarved natural field slope <=45 degrees. This changes the seeded landscape appearance, not the road route. The road-conditioned blend is unchanged and may still exceed local slope limits; no retaining walls generated. Run NaturalMountainSlopeTests (4), WorldMountainSurfaceTests (7), and the world mountain terrain probe because the final heightfield consumes NaturalHeight. Record peak slope; do not treat it as a 45-degree acceptance gate yet.

## Adaptive transition experiment
Stage 1 user probe passed, slope 3.523, unchanged seam/support metrics. Stage 2 expands support fade from 3 to 3–40 m using natural height difference at projected station, with quintic coverage. Existing branch dominance remains active; wider candidate search may increase CPU cost and change branch interactions. This is not a guaranteed slope limiter, and walls are not generated. Run TerrainTransitionTests (4), WorldMountainSurfaceTests and world mountain terrain probe; compare slope, support and seams. Reject if geometry regresses.

### Contested branch correction
User reported TwoLegBlendDoesNotSnapAtItsMidpoint failed (0.2676100193 versus 0.15). This is a difference of one-sided slope estimates, not a height gap. Preserve the existing test unchanged. Suppress adaptive extension where nonlocal branch edge distances differ by <=6 m, smoothly restore it over 6–20 m. These are provisional tuning distances. Re-run the failing test first, then the surface suite and probe if successful. No claim of passing until local Unity verification.

User midpoint test passed, but probe aborted after 11 tiles in Coverage validation, partial peak slope 5.656. Clamp interpolated width to its contractual bounds and report all input values if validation fails again. This addresses suspected floating-point overshoot only; adaptive geometry is not accepted. Compare full probe before further tuning.

## Adaptive experiment rejected
Full user probe passed geometry but peak rise/run 7.766 versus stable 3.523. User approved rollback of adaptive transition. Restore WorldMountainSurface.cs from ccc9740; remove experimental TerrainTransition and its tests. Preserve TerrainSlopePolicy and natural wavelength calibration. Next: spatial slope diagnostics before changing route elevations or blending again.

## Editor slope diagnostics stage 1
Rollback verified by user: full geometry pass, peak 3.523. Editor-only probe reports top 20 sampled gradients with 4 m horizontal suppression of duplicates, logical coordinates, natural and final heights, gradient components, approximate nearest shoulder distance (1 m station sampling), nearest road station/height and element angle. Gizmos mark hotspots. No geometry changes. Nearest element angle does not establish same-hairpin topology; second-branch and wall eligibility diagnostics are deferred to stage 2. Run the existing probe and collect both logs. Diagnostic errors are reported separately from geometry acceptance.

## Editor hairpin diagnostics stage 2
Inspect immediate incoming/outgoing elements of each >=150 degree hairpin in the diagnostic region, up to 150 m each side at 1 m spacing. Compare opposing headings and facing shoulder sample points, report minimum sampled gap, edge height difference and preliminary policy candidate counts. This is a sampled diagnostic, not exact swept-footprint clearance or wall authorization; nonadjacent elements and other regions are not covered. No geometry changes. User stage 1 report confirmed 3.523 peak and approximately 40–44 m natural-to-road height mismatch at hotspots. Vertical alignment remains next design stage.

## Shared natural elevation source
Extracted the existing noise formula unchanged into NaturalMountainHeight(seed). WorldMountainSurface delegates NaturalHeight to it; no route dependency or index creation is needed for natural elevation queries. Existing public wavelength constant retained. Hairpin diagnostic user run found no pairs within preliminary filters (Infinity means no sampled candidate, not measured clearance). Next stage: constrained vertical profile, not yet integrated. Run NaturalMountainHeightTests, NaturalMountainSlopeTests and the existing mountain probe for numerical equivalence.
