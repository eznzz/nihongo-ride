# Broad mountain relief correction

Provisional candidate R1536 W0.75. Four unique 40 km validation logs have zero sampled violations; seed 2026 40 km report remains outstanding.

A compact radial C2 kernel (1-r²/R²)^3 inside R, zero outside, supplies broad terrain control corrections. Initial radius 256 m is experimental. A single control has peak gradient 96/(25 sqrt(5)) times absolute correction divided by radius. This is not a bound for the combined terrain.

Next: deterministic spatial control placement and normalized overlapping corrections, measure actual residuals and combined slopes, preserve shared world-space seams and road support. No road or terrain runtime integration yet. No additional retaining walls authorized. Target residual <=25 m is aspirational, not guaranteed.
