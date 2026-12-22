# AE86 powertrain core

Ported from archive commit 352de3d7e8c1e16363589100b83481f1387d9339, src/physics/Drivetrain.ts and src/vehicle/PowertrainCatalog.ts. Preserves AE86 torque curve, ratios, final drive, inertia, clutch coupling, engine drag, idle control, shift interruption and cooldown. Fixed stock power scale. Provisional relaxed automatic shift thresholds 3500/1400 rpm. Open differential baseline replaces archived LSD correction until moving traction validation. No reverse, steering, brakes, input or WheelCollider integration yet. No changes to calibrated chassis or substeps.

Run only AE86PowertrainTests (6 EditMode tests). Next integrate rear wheel torques with native physics, then moving validation. Static chassis A/B/A report confirmed 950 kg, single-step load 9319.503 N, front fraction .53 and production equilibrium repeatability. Do not rescale suspension based on multi-substep WheelHit.force. Earlier eight chassis tuning tests remain unconfirmed.
