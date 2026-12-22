# Progressive cruise braking — calibration candidate

Accepted terrain baseline: 7/7, 93.82 s. Flat entry 35.06 km/h; distances 7.164/9.874/12.604 m; lock fractions .692/.819/.880. Wet downhill lock fraction .875. All four wheels grounded.

Opt-in pedal shaping only: squared pedal, moving front/rear caps 650/340 Nm per wheel, scaled by longitudinal wetness factor, blended toward original holding torque below 5 km/h. No slip feedback, ABS or ESP. Values provisional. Existing driving and handling scenes retain original behavior.

Run CruiseBrakeTests (4) and existing terrain grip scene. Probe opts in to candidate. New gate: lock fraction <= .35 in each trial, comparable flat stopping distances ordered as before, maximum flat distances 10/12/15 m. Existing terrain gates retained. These are engineering targets, not measured vehicle specifications. Unity execution pending. Combined curves and dynamic wetness integration deferred until this candidate passes.
