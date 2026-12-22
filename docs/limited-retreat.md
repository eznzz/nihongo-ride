# 1 km limited retreat and spatial residency — first integration
Approved 2026-12-22. Unity URP / Web only. Diagnostic, not final visual acceptance.

- RouteRetreat stores only a session's high-water mark, last valid station, limit and pending respawn. A 1000 m retreat is measured along the connected route, not time or straight-line distance. The default 8 m inset avoids triggering endlessly at the boundary. Repeated U-turns cannot push the boundary backwards.
- RouteStationTracker projects onto a small neighborhood of the previous station (0.5 m chords; allowed displacement up to 8 m/tick; maximum lateral offset 5.5 m); it does not globally choose the nearest road. A lost track parks the car instead of silently shifting progress. The correct known station is required after spawning. Roadside turnout exit, offroad recovery, wider turnout tolerances and arbitrary world-space rebasing still need integration.
- RoadRetreatRuntime latches the crossing and stops drive, clears commands and powertrain, zeros rigidbody motion, checks a caller-supplied loaded and clear pose, hard-places the car facing the route's positive tangent, cuts the camera, and holds parking until four contacts and stable body motion for 0.2 s. Native WheelCollider internals are not forcibly reset; the parking hold lets them settle. It resumes the prior driving and keyboard modes; on unresolved support/tracking it stops. Does not recreate the ride session, atmosphere, seed or progress. Production pose provider must validate the actual active vehicle envelope and synchronize its camera rig.
- RoadResidency selects conservative spatial bounds around vehicle and camera, uses 180 m load/260 m unload hysteresis, 32 provisional road chunks maximum. Overflow is explicit, never a silent truncation. It retains no historical geometry by itself. SerpentineRoadStream is a finite fixture with actual road mesh/collider creation and disposal, at most two new chunks per Prepare call. This is not a production pool or spatial index; it does not stream terrain yet.
- MountainRetreatProbe uses a finite straight + 180-degree bend + straight, advances from station 1150 to 2250 via scripted placements, retreats to the 1250 m limit, verifies the hard respawn and repeats the breach twice. It uses the actual local AE86 chassis, checks loaded road rays and a conservative AE86-specific diagnostic clearance box, verifies zero body speed and positive heading at the cut, waits for wheel contacts, and reports chunk activity. This is accelerated scripted movement, not vehicle handling, manual travel, or a browser FPS benchmark.

## Independent approximate workload model
100 km forward at 5 m steps, 1 km backward, 1 km forward, 80 m chunk lengths, 4.35 m conservative half-width padding, up to 5 parallel nearby legs at 35 m spacing. Candidate discovery limited to a local interval independently for each synthetic leg. Vehicle/camera same point in this workload model. JS calculation of the same rectangle and hysteresis rule yielded:
| Nearby parallel legs | Peak selected chunks | Newly selected over run |
| --- | ---: | ---: |
| 1 | 7 | 1276 |
| 3 | 21 | 3828 |
| 5 | 32 | 6377 |

The earlier centre-point-only estimate of 6/18/30 was optimistic; bounding rectangles conservatively include nearby road edges. 1000 m history corresponds to at most 14 intersecting 80 m station chunks, but they are not all kept rendered. These counts do not measure actual Unity heap, WebAssembly memory, VRAM, collider cooking or FPS; scenery, terrain and camera separation can increase workload. A 32-road-chunk cap is a diagnostic configuration, not a proven production limit. Test cases mirror the model. The user replied “passed” to the previous retreat checkpoint; individual logs and actual browser measurements were not supplied.

## Local verification
1. Fetch/pull main, open the existing Unity project, wait for compilation.
2. Window > General > Test Runner > EditMode. Run RouteRetreatTests (6), RoadResidencyTests (6: three ordinary and three workload cases). Also run RoadClearanceTests (5) if its result has not already been confirmed.
3. Nihongo Ride > Open mountain retreat test. Press Play; allow up to 45 simulation seconds. Expected Console marker MOUNTAIN RETREAT TEST PASSED, 3 cuts and 3 resumes, high-water about 2250 m, boundary about 1250 m, peak live road chunks no greater than 32. Report the full log. No Unity execution is claimed until this succeeds locally.
4. The calibrated AE86DriveController torque equations are unchanged; regression of handling is required at the next integration milestone.

## Next
Variable straight-only turnout implementation is now tracked separately in [variable turnouts](variable-turnouts.md). Robust nonoverlapping endless progression/occupancy, spatial mountain tiles (smooth support through hairpins), pooling, render/collider residency separation, floating origin, full ride lifecycle and endurance/Web profiling remain open. No geometry from Crimed Slide or third-party game is imported.

