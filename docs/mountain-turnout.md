# F03 — roadside parking turnout
One integrated paved turnout on the left (coastal) side of the first 80 m level approach, facing forward in the future left-traffic route. This is a technical placement and physics test, not the visual acceptance menu.

- Width increases smoothly from station 8 to 24 m, remains 3.2 m wider from 24 to 56 m and returns to baseline by station 72 m.
- Existing lanes stay 6.5 m total; left outer paved edge moves from offset -3.25 to -6.45 m, left shoulder from -4.25 to -7.45 m. Total maximum road/shoulder width is 11.7 m. No separate overlapping platform, extra degenerate faces or imported road template.
- Near-terrain left strip compresses locally to meet the moved shoulder. Outside terrain offset remains -24 m; future outer landscape must sample its actual resulting height. Existing baseline mesh calls default to no turnout, while new test explicitly opts in.
- Park point station 40 m, offset -4.85 m, facing forward. Measured AE86 visual width 1.83 m, length 4.2276 m, calculated side margins 0.685 m each. The actual renderer bounds will be measured in Play. Preserves visual and physics prefabs, disables drive if present, parks through the calibrated chassis; no controls, ignition, weather or final UI yet.
- Only first two chunks (160 m) are generated for this diagnostic. Checks actual geometry, road/terrain join, seam at 80 m, projected triangle winding, 187 raycasts before spawning car, and four grounded wheels on turnout with body clearance, renderer margins, stable one-second parking hold and no motor torque.

## Validation
Independent numerical check using float32 station widths: zero sampled join X gap, minimum projected triangle area 0.62848 m² on the level first chunk; max taper gradient 0.30; predicted 187 rays, 0.685 m margins. Unity compile, mesh collider and chassis runtime test pending.

1. Fetch/pull main, let Unity compile.
2. Run only MountainTurnoutTests (5 EditMode tests); the existing MountainRoadTests/MountainTerrainTests are directly affected dependency checks if time permits.
3. Nihongo Ride > Open mountain turnout test. This requires local Assets/Vehicles/AE86/Prefabs/AE86-Physics.prefab, not a committed replacement.
4. Press Play; wait up to 8 simulation seconds. Send complete MOUNTAIN TURNOUT TEST PASSED/FAILED Console report. Expected 187 geometric raycasts, four grounded wheels, parking hold >= 1 s, actual visual lateral margins > 0.35 m.
5. Exit Play. Geometry and parked car generated temporarily; do not commit generated test scene or source model changes just for this diagnostic.

Next: route projection/driving integration and wider mountain landscape, roadside details, atmosphere/materials, then Web visual acceptance. No claim of browser performance.

## Approved generation direction
The initial 3.2 m turnout is a fixed calibration fixture, not a universal template. Production turnouts must vary in width, length and taper geometry, with irregular spacing and terrain-dependent placement. Place only on straight road intervals, including both tapers; reject curved intervals and unsuitable terrain. Preserve travel-lane width, continuous shoulder/terrain joins and safe vehicle clearance. Provisional design ranges: additional paved width 2.8–6 m, full-width length 12–50 m; asymmetric smooth tapers allowed. These are artistic parameters, not Japanese engineering standards. The initial menu turnout remains on the left. Implement seeded variable profiles and targeted geometry tests after the fixed fixture is validated.
