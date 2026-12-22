# Adaptive cruise calibration

Progressive braking accepted from local report: 7/7, 94.36 s, zero detected lock above 10 km/h, flat stops 9.173/10.742/13.145 m. Wet downhill cruise overshoot 28.98 vs 25 km/h.

AdaptiveCruise is a pure longitudinal controller. Grade feedforward, proportional speed correction and inverse squared brake pedal mapping. Nominal acceleration gains are provisional; no integral action, no automatic steering. TargetKph limits requested speed to 55 km/h and uses 1.8 m/s² lateral comfort scaled by wet grip, with 1.2 m/s² nominal approach deceleration. Curvature preview is a pure calculation, not yet connected to a road.

Run AdaptiveCruiseTests (6), then existing terrain grip test. Only diagnostic cruise command and cruise acceptance changed; existing braking gates retained. Cruise tolerance now target ±2 km/h during 2.5 s cruise. All other accepted modules unchanged. Actual Unity execution pending. Combined curvature and changing wetness tests next.
