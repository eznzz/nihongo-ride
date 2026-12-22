# F03 — mountain road geometry reference
The first route is a technical 1,680 m finite serpentine with an 80 m level approach, not the finished climate/menu scene. It implements a new seeded centerline rather than importing a previous route. Shared station/offset coordinates and integer chunk boundaries preserve the architecture for future rolling generation and terrain attachments.

- Horizontal arc length in metres, sampled every 2 m, with 0.5 m midpoint integration in double precision. +z forward, +x right; grade is rise/run and positive curvature is a right turn.
- 21 independent 80 m chunks. Five columns: two 3.25 m paved lanes and two 1 m shoulders (8.5 m total). Separate asphalt and shoulder submeshes; upward winding; consistent position, normals, tangents and metre UVs at seams. Colliders reuse the render geometry. All finite-route chunks use the same local origin to keep seam coordinates bit-identical; each has its own bounds.
- Smooth seeded heading with a bounded curvature (absolute limit 0.025 1/m, minimum radius 40 m), grade ±8%, banking ±4%. Start and cell joins have zero heading, curvature and grade; crossfall follows signed curvature.
- This is not a full hairpin generator, terrain, turnout or roadside asset implementation. It intentionally stays forward-progressing. Endless window, floating origin, route projection and drive integration are separate next work; the finite global station array is not an unlimited streaming allocator. Asphalt is a temporary technical material, not visual acceptance.
- No changes to AE86 physics, weather or existing materials. DawnVehicleGrip uses the confirmed AtmosphereProfile.Wetness member.

## Verification on the Mac
1. Fetch/pull main, open Unity, wait for script compilation.
2. Open Window > General > Test Runner, EditMode. Run only MountainRoadTests (6 tests); report results.
3. Stop Play if needed, choose **Nihongo Ride > Open mountain road geometry test**. Press Play.
4. Send Console block starting MOUNTAIN ROAD GEOMETRY TEST PASSED or FAILED; if failed include details. Expected topology: 21 chunks, 4305 vertices, 6720 triangles. Test checks position, normal, UV seam, surface bounds and 240 downward raycasts at/on either side of chunk boundaries across both materials. It should not be judged for graphical quality.
5. Exit Play. Generated meshes are temporary; do not commit generated diagnostic scene or imported vehicle changes unless separately approved.

Independent numerical reproduction of the centerline equations in Python checked six seeds (-12, 0, 1, 2026, 2027, int.MaxValue) for radius, crossfall, grade, station spacing and forward progress. This is not C# compilation, NUnit, Unity MeshCollider or Web validation. The prior increased-gain vehicle terrain regression remains pending.

## Unity verification (user report, 22 December 2026)
MOUNTAIN ROAD GEOMETRY TEST PASSED: 1,680 m, 21 chunks, 4,305 vertices, 6,720 triangles. Max curvature 0.02400 1/m, grade 8.00%, crossfall 3.84%. Gap 0.000000 m, normal angle 0.00000°, UV gap 0.000000; minimum normal Y 0.99617; 240 collider rays, max height error 0.000655 m. EditMode group result not separately reported.
