# Stage F02 — AE86 chassis calibration

## Scope

Build the physical chassis from the existing calibrated visual prefab. Preserve the visual prefab and imported GLB. The native Unity Rigidbody and four WheelColliders account for terrain slope, suspension travel and slip. The former planar CRIMED model's static-load/axle-weight mathematics are carried over, but its two-axis flat-road suspension integrator and manually applied terrain gradient are not used in parallel with PhysX. Traction, drivetrain, input, audio, road contact profiles and driving validation are separate stages.

## Provisional tuning (not measured from the mesh or asserted as factory data)

- 950 kg total body mass, 53% front static load, 0.49 m CG height above the geometric contact plane; CG longitudinal offset = (front fraction - 0.5) * measured wheelbase.
- Independent linear springs: 1.70 Hz front, 1.65 Hz rear, damping ratio 0.75. Spring k = sprung mass * (2*pi*f)^2; damper c = 2*zeta*sprung mass*2*pi*f. The static load per wheel is its sprung mass * 9.81.
- 0.24 m suspension travel, spring target 0.30. Mount the wheel collider half a suspension travel above the visual pivot; the actual settled position is checked by the technical probe.
- Tyre radius from calibrated mesh, 18 kg provisional wheel rotational mass, four parking brakes applied initially; wheel/tire forces use Unity native friction curves until road grip tuning.
- Two primitive body colliders, no detailed mesh collisions. No visual mesh duplication. Rigidbody interpolation; substeps 5 below and 2 above 5 m/s. Confirm the performance and behaviour in future actual Web integration.

Do not infer mass, CG or stiffness from the geometry audit. Spring sag estimates are not a PhysX solver guarantee.

## Local validation

1. Preserve all local source import data and generated AE86.prefab. Pull the commit via GitHub Desktop, let Unity compile and exit Play mode.
2. Run **Nihongo Ride > Create AE86 physics chassis**. Expect AE86 CHASSIS CREATED and Assets/Vehicles/AE86/Prefabs/AE86-Physics.prefab. Existing physics prefab is never overwritten.
3. Run **Nihongo Ride > Open AE86 chassis test**. Save any changes to the current scene when prompted. This opens a separate technical scene (Assets/FirstRide/AE86ChassisTest.unity); no changes to the gameplay scene or build list.
4. Press Play and wait up to 8 simulation seconds. Expect AE86 CHASSIS TEST PASSED, or report the exact failure. It checks four ground contacts, vertical contact load, near-zero speed/rotation, upright body, wheel contact heights, root height and horizontal drift. It does not assert driving readiness or the final ride height on slopes.
5. Exit Play mode. Run 8 VehicleChassisTuningTests in EditMode (only this group).
6. Send local-reports/ae86-chassis-test.txt or the Console result, including the EditMode result. Commit the calibrated visual and chassis prefab with their .meta files and corresponding source GLB import/settings; do not add report outputs or change build settings for the technical diagnostic.

After this check: port and tune the drivetrain, speed-sensitive steering and braking; validate moving contacts on a flat route and inclines, then integrate the real road/atmosphere/menu. Stationary atmospheric visual acceptance remains a later mandatory Web milestone.
