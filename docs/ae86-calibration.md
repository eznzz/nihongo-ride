# AE86 visual rig: geometry calibration

This stage prepares the reusable vehicle hierarchy, not the physical vehicle. The original GLB and technical scene stay intact. Future imports can have their own mapping and measured profile while using the common CalibratedVehicle component.

## Local procedure (Unity 6000.7.1f1)

1. Preserve the locally imported GLB, glTFast package settings and their .meta files. Fetch/Pull the calibration commit via GitHub Desktop. There are no changes to the existing scene or package manifest in this commit.
2. Open the existing technical scene. Exit Play mode. Select the original AE86 scene root (1983_toyota_sprinter_trueno_gt-apex_ae86, not a child). The audited world transform must remain rotation X -90 degrees, scale 1.
3. Choose **Nihongo Ride > Create calibrated AE86 prefab**. The tool builds an isolated copy and checks its geometry before saving. It does not insert or replace an object in the gameplay scene.
4. Expect **AE86 CALIBRATION PASSED** in Console and the new asset Assets/Vehicles/AE86/Prefabs/AE86.prefab. An existing prefab will never be overwritten by this command.
5. In Window > General > Test Runner, EditMode, expand NihongoRide.Core.Tests and run only VehicleGeometryCalibrationTests (7 tests). Report compilation errors or failures rather than continuing.
6. Send local-reports/vehicle-calibration.txt (at repository root), or the exact error shown by the builder. Do not remove the original hierarchy instance yet. Once confirmed, commit source import and prefab changes (including the corresponding .meta files) via GitHub Desktop.

## Measured target

Based on vehicle-audit.txt from the imported scene, not manufacturer specifications:

| Quantity | Metres |
| --- | ---: |
| Visual overall length | 4.2276 |
| Visual overall width | 1.8300 |
| Visual overall height | 1.3678 |
| Wheelbase | 2.4094 |
| Front / rear track (each) | 1.3760 |
| Tyre visual radius | 0.3165 |
| Tyre visual width | 0.2130 |

The source vehicle points to world -X after its original X rotation of -90 degrees. An additional world yaw of +90 degrees maps the nose to +Z and source -Z to vehicle left. Use +X right, +Y up, +Z forward. FL uses Cylinder_27, FR Cylinder.002_9, RL Cylinder.001_10, RR Cylinder.003_0. The root is the midpoint between axles on the tyre contact plane, not the centre of mass.

```
AE86  (CalibratedVehicle)
  Body (copy of imported geometry, minus wheel groups)
  Wheels
    FrontLeft
      Spin (tyre, hub, disc)
      Two brake groups
    FrontRight
      Spin (tyre, hub, disc)
      Two brake groups
    RearLeft
      Spin (tyre, hub, disc)
      Two brake groups
    RearRight
      Spin (tyre, hub, disc)
      Two brake groups
```

All pivots in vehicle axes. The steering pivots turn about local Y and the spin pivots about local X. The front wheels will steer; rear pivots remain unsteered in ordinary runtime use. Calipers do not spin. Imported renderer transforms and persistent mesh/material references are preserved and checked.

Geometry tests and the local tool check dimensions, axle ordering, contact height and mesh preservation. This is not a physics calibration: Rigidbody, colliders, suspension, traction, steering response, mass distribution, centre of mass, audio and Web performance still require physical/visual integration and verification. The measured radius is the tyre's visual radius, not dynamically loaded rolling radius. No desktop work. No full Web rebuild required for this isolated stage.
