# F03 — Near mountain terrain
Technical geometry and collision only. Each shoulder joins a strip generated from the same road stations. The current artistic assumption is uphill/inland right, downhill/coastal left (for forward travel in the reference route). No finished terrain material, vegetation, guardrails, retaining walls, tunnels, distant mountains, sea or buildings yet.

- 48 m total corridor including the 8.5 m road; terrain runs from offset 4.25 m to 24 m on each side.
- 21 independent 80 m chunks, 2 m longitudinal samples, 9 lateral columns per side with denser spacing near the road. Terrain: 15,498 vertices / 26,880 triangles; including road: 19,803 vertices / 33,600 triangles.
- Ground meets the exact shoulder crossfall, position and mesh normal; the hillside height correction starts with zero derivative and grows smoothly. Seeded slope variation along distance. Mesh and collider share the same vertices, with no terrain triangles spanning the road.
- Offset width bounded so 1 - |curvature|*24 >= 0.4, avoiding local folds. A distant landscape must use a separate heightfield or mesh, not an unbounded extension of the road strip. Collider meshes exist for all chunks in this finite diagnostic; the future Web streaming window must bound active colliders and geometry.
- No changes to the accepted road algorithm, AE86 prefab, controls, weather or original assets. Temporary materials and diagnostic camera only.

## Technical verification
Independent JS reproduction of the coordinates and projected triangle tests across six seeds found minimum projected triangle area 0.6443 m², minimum forward progress 0.6514 m per row, minimum offset Jacobian 0.4133; no inverted projected triangles. Relative hillside rise 3.29–14.76 m on right, drop 2.52–8.70 m on left (before bank). This does not certify Unity compilation or collider results.

### Mac test
1. Fetch/pull main and let Unity compile.
2. Test Runner > EditMode > MountainTerrainTests (5 tests).
3. Nihongo Ride > Open mountain terrain test; press Play.
4. Send the MOUNTAIN TERRAIN TEST PASSED/FAILED Console report. Expected 21 chunks, 15,498 terrain vertices, 26,880 terrain triangles, 410 collider rays; road/terrain and chunk gaps <= 0.001 m. Technical test only, not visual acceptance.
5. Exit Play; do not commit generated diagnostic scene or imported vehicle changes.

## Unity result (user report, 22 December 2026)
MOUNTAIN TERRAIN TEST PASSED. 48 m corridor, 1,680 m, 21 chunks, 15,498 terrain vertices and 26,880 triangles. Minimum projected triangle area 0.64623 m², minimum normal Y 0.74564, minimum Jacobian 0.42388. Road-to-terrain and chunk position/normal/UV differences zero. All 410 collider rays hit, maximum height error 0.000006 m. EditMode group result not separately reported.

Next: [turnout integration](mountain-turnout.md), farther heightfield and landscape/structure placement.
