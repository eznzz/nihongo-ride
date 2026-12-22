# AE86 handling calibration — isolated diagnostic

Prerequisite: approved chassis and straight moving test. The developer's local straight test reported **PASSED**, 25.03 km/h peak, 0.03 km/h final, 25.36 m forward distance, 0.007 m lateral drift, four grounded wheels. That run does not establish turning or shifting behavior.

In Unity 6000.7.1f1, exit Play mode, pull main, open the project, choose **Nihongo Ride > Open AE86 handling test**, then press Play. Do not supply keyboard input. Allow up to 60 simulation seconds. Read the complete AE86 HANDLING TEST PASSED/FAILED Console message, including telemetry.

The builder creates a separate local scene in Assets/FirstRide/AE86HandlingTest.unity using the existing AE86-Physics prefab. It does not modify the prefab, chassis, powertrain, moving test, graphics, or build scene list. The flat surface and camera are diagnostic only. This is not the Dynamic Dawn visual acceptance scene.

## Provisional acceptance criteria

- Four grounded wheels at start; stationary parking brake released successfully.
- Accelerate straight at 70% command to at least 55 km/h within 30 s, with an engaged upshift (gear >= 2 and clutch > 0.85 for at least 0.4 s); no downshifts during acceleration. Straight drift <= 1 m and heading error <= 5 degrees.
- Slow to approximately 25 km/h, then command left steering for 2.4 s, straighten for 1.5 s, and command right steering for 2.4 s. Net yaw of at least 10 degrees in the corresponding direction; both front wheels steer in the expected direction; turning speed between 15 and 32 km/h.
- At least three wheels remain grounded during motion. Body tilt <= 20 degrees, heading-to-planar-velocity angle <= 25 degrees above 10 km/h, front motor torque and rear steering effectively zero.
- Service brake to <= 0.5 km/h for 0.6 s; hold parking brake for one second with four grounded wheels, <= 0.15 m movement and zero drive torque.

These are initial engineering gates for a relaxed cruise, not measured vehicle specifications or validation of real-car dynamics. Do not adjust thresholds just to pass; inspect failed phase, shift events, wheel slip, torque and contact telemetry first. Multi-substep WheelHit.force is intentionally not an acceptance criterion.

The new scene and probe require local editor execution; no Unity execution or browser result is claimed here. After passing, proceed to grade/camber and variable-wetness traction tests before atmosphere/road integration.

## Reported local execution — 2026-12-22

User's Unity Console reported **AE86 HANDLING TEST PASSED** at 25.96 simulation seconds. Peak/final speed 55.11/0.00 km/h, gear 3, 2 upshifts and no acceleration downshifts, 0.006 m straight drift, left/right yaw -48.16/+48.33 degrees, turning speed 23.88–25.35 km/h, 4/4 grounded wheels, max tilt 0.91 degrees, max heading/velocity angle 1.81 degrees, parking held with 0.000 m drift. Early samples show launch slip up to 0.825; a full-brake sample shows rear forward slip -0.971. These observations motivate separate wet-road traction and brake-lock diagnostics, not a change to the accepted dry baseline.
