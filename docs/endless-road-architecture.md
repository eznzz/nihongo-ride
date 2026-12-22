# Approved endless mountain road architecture — 2026-12-22
Keep Unity URP Web-first and the existing station/offset mathematical foundation. The supplied Severny Les -34 architecture audit is a conceptual reference only; no third-party code or assets are imported. Comparative FPS superiority is unproven.

## Implementation order
1. Validate existing parked AE86 turnout fixture.
2. Extend the finite centerline into seeded straight, transition and curve elements with accumulated heading, continuous curvature, grade and crossfall. Support hairpins; retain the accepted reference route as regression fixture.
3. Generate variable-width, variable-length turnouts only on straight intervals including tapers; validate terrain and clearance.
4. Implement deterministic rolling road and terrain windows, bounded buffers and spatial overlap checks. Narrow or replace offset terrain strips where curvature would fold them; handle nearby nonadjacent road sections.
5. Pool chunks, distribute generation over frames, separate render and collider residency, implement floating origin and route projection. Preserve seams and vehicle state.
6. Run 10/100/1000 km endurance diagnostics, including deterministic regeneration, bounded memory, seam and collision checks. Long-distance accelerated generator diagnostics do not substitute for real browser driving.
7. Profile Web build on reference Mac: frame-time percentiles, generation and collider spikes, memory, draw calls, startup. Tune adaptive sampling and window sizes from measurements; initial 80 m chunks, 10 ahead and 3 behind are provisional.
8. Add instanced vegetation, shared materials/atlases, infrastructure and visual detail. Retain mandatory static live-world menu visual acceptance before driving acceptance.

Use targeted tests for changed modules and direct dependencies. Full integration and Web checks at milestones. Desktop deferred. No claim of comparative performance until measured under comparable conditions.

## Spatial terrain continuity at hairpins (user requirement)
Generate a shared world-space mountain landscape, not only a route-distance strip. Use spatial tile residency around the vehicle and camera, including visible previously traversed and nonadjacent future road sections. Near-road strips must blend into the shared terrain with continuous support beneath road and shoulders; use cut/fill and retaining walls where appropriate. A heightfield cannot represent stacked roads at the same horizontal position: reject such candidates unless explicit engineered bridge/tunnel geometry is supported. Preserve visible terrain and road coverage through 180-degree turns and camera rotation; prefetch before revealing new tiles, avoid exposed mesh edges, floating roads, sky gaps, holes and abrupt LOD transitions. Far ridges and fog complement rather than replace terrain coverage. Validate spatial overlap, support, seams and visibility at both sides of hairpins before visual acceptance. Use bounded spatial residency and profile on Web; exact distances and tile sizes remain provisional. Specification only; implementation pending.
