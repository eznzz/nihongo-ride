# AE86 grade, crossfall and asphalt wetness calibration

Prerequisite: the user-reported passing AE86 handling test (55.11 km/h, two upshifts, four contacts in motion). This is an isolated technical diagnostic, not visual acceptance or a Web build.

## Run locally

1. Exit Play mode, pull main, allow Unity to compile.
2. In Test Runner > EditMode, run the four AsphaltGripTests. These test a pure mathematical mapping, not native tyre physics.
3. Choose Nihongo Ride > Open AE86 terrain grip test. Press Play; allow up to 180 simulation seconds. Seven progress messages and one final AE86 TERRAIN GRIP TEST PASSED/FAILED report appear in Console. Send the full final report.

The scene builder uses the existing local AE86-Physics prefab without modifying it. Every trial instantiates a fresh vehicle, changes the orientation of a flat road, and opts in to VehicleAsphaltGrip. The prior chassis, drivetrain, handling test, build scene list and Dynamic Dawn settings remain unchanged.

## Physical grip model (provisional)

Unity WheelCollider computes tyre friction separately from the standard collider PhysicsMaterial. Therefore the isolated grip adapter varies longitudinal and lateral WheelFrictionCurve.stiffness, preserving all other curve parameters and the original dry baseline. See [Unity WheelCollider.GetGroundHit](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/WheelCollider.GetGroundHit.html).

For continuous wetness w in [0,1], longitudinal factor = 1 - 0.35w, lateral factor = 1 - 0.30w. Thus dry = 1/1, damp = 0.825/0.85, wet = 0.65/0.70. These are engineering test values, not real measured friction coefficients. No abrupt weather states are added. The probe verifies curve round-trip (dry/wet/damp/dry/requested) against the original curves, without compounded scaling. The adapter is not yet attached to the driving prefab, and global Dynamic Dawn wetness remains visual-only until calibration is accepted. No aquaplaning or ABS is added.

## Seven independent cases

| Case | Grade | Crossfall | Wetness | Target |
| --- | ---: | ---: | ---: | ---: |
| Flat dry | 0% | 0% | 0.0 | 35 km/h |
| Flat damp | 0% | 0% | 0.5 | 35 km/h |
| Flat wet | 0% | 0% | 1.0 | 35 km/h |
| Uphill dry | +8% | 0% | 0.0 | 25 km/h |
| Downhill wet | -8% | 0% | 1.0 | 25 km/h |
| Right-high camber damp | 0% | +4% | 0.5 | 25 km/h |
| Left-high camber damp | 0% | -4% | 0.5 | 25 km/h |

All trials settle parked for two seconds; use the normal drive controller to accelerate on the road to target within 22 s; grade/crossfall trials then cruise for 2.5 seconds using bounded throttle or brake. Apply full service brake, stop, and confirm the parking brake holds on the same road. No user driving is required. The road is a simple diagnostic plane, not a road-generation asset.

Gates: expected contact surface/normal; >=3 wheels grounded during movement (4 before departure and at park); <=3.5 m lateral drift, <=12 deg heading deviation, <=18 deg body tilt relative to the road, <=0.6 m rollback from maximum forward progress, cruise speed 18–32 km/h during terrain trials, stop <=0.5 km/h for 0.6 s, parking drift <=0.20 m over 1.25 s. The three flat braking comparisons require entry speeds within 0.7 km/h and distances in increasing dry/damp/wet order, each increasing by at least 0.10 m. These comparative distances validate behavior in the proxy, not road safety or real car braking distances.

The report also includes peak absolute launch and brake slip, an observed wheel-speed lock fraction above 10 km/h (any contacted wheel rolling speed under 25% of vehicle speed), and actual stopping distances. Brake lock is diagnostic, not yet a pass criterion; the existing full-brake test showed a near-locked rear-wheel slip sample. Do not equate reported WheelHit.force with actual total normal force under native multi-substep physics.

Local Unity execution is pending. After calibration, separately validate combined grade/curvature and gradual wetness changes before connecting the grip adapter to atmosphere.
