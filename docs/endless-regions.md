# Indexed endless route — first mathematical integration, 2026-12-22

User confirmed the variable turnout verification succeeded. Web-first, URP. No full visual or actual endless driving acceptance yet.

## Why spatial bands
A random-walk route would require unbounded historical occupancy or could trap itself. This prototype instead gives independent indexed regions disjoint world-space bands, with a single straight portal between consecutive bands. At 1,280 m of horizontal station distance per region and 880 m of forward world Z extent, global station -> region is O(1). World Z -> candidate regions is O(1) even after a reversal or hairpin. Global travel is ultimately advancing in one axis; no global loop or free-roaming branching is intended. Fixed band lengths and common portals are provisional constraints; target visual variety needs later assessment.

- Seed/index determines portal X offset (up to ±22 m), portal elevation (85–115 m), route type, splits, radii, curvature transitions and signs. Stable 64-bit mixing is independent of generation order.
- Winding family uses three bends and variable opposing diagonal straights, including up to 158-degree middle turns. Switchback family has two full 180-degree turns, a backward straight, and a lateral return joined beyond the earlier hairpin. A bounded candidate sequence, then a deterministic winding fallback, prevents indefinite retry. If even fallback fails, fail explicitly instead of crossing.
- Solve actual integrated bend displacement plus straight lengths to hit exactly the next portal and exact 1,280 m arc-length span. First and last straight at least 80 m. Curvature and heading match at portals. Each internal point of the reserved corridor beyond the straight portal zone stays well within its own 880 m band (16 m guard, conservative one-metre sampling). Thus nonadjacent regions cannot cross or stack; adjacent ones only join through the shared portal.
- Each candidate also passes the existing sampled swept-quad checker using a conservative 10.25 m half-width reserve, including room for up to 6 m turnouts. The buffer remains provisional and the sampled local check is not a formal exact continuous collision proof. Actual layout and infrastructure footprints remain to be integrated into this indexed route.
- Seeded bounded elevations with quintic/sin^4 shape use identical portal height and zero first/second derivatives. First 80 m of region zero is flat. Analytic derivative bound 7.5%; crossfall remains within the existing limit.
- Region cache defaults to 4 entries, deterministic LRU. Each region retains only its local 0.25 m centerline sample cache and 16 cached conservative chunk descriptors. At 1,280 m, raw X/Z double arrays are approximately 82 KB per region, about 330 KB for four before object/metadata overhead. Peak generation temporary allocations, GC, actual Unity heap, WebAssembly memory and VRAM are not measured. No route history list or historical spatial hash is accumulated.
- EndlessChunkWindow queries only bands near vehicle/camera and uses 180/260 m spatial hysteresis with provisional 32 active long-ID chunk ceiling. Candidate descriptors are cached in their region, not recomputed each update. This selects IDs, not Unity objects; actual mesh/collider pooling and geometry generation are still the finite diagnostic stream.
- Existing RouteStationTracker can sample across region portals. Unit test covers forward/return and high-water behavior; runtime vehicle component and terrain streamer still need the indexed route integrated. Synchronous region generation must be prefetched/sliced off the render path for Web.

## Independent model
A JS numerical recreation of the horizontal solver, 1 m band/reserved quad tests and stable seed sequence on 40 consecutive regions of seed 2026 (51.2 km of route) produced 17 switchback and 23 winding regions, no fallback and each accepted on the first attempt. This is not a C# execution, a full proof for all seeds, an FPS/heap benchmark, or visual acceptance.

## Unity verification
1. Fetch/pull main, open the existing project, let compilation complete.
2. Run EndlessSerpentineTests (7 EditMode). Directly affected regressions: SerpentineRouteTests (6), RoadFootprintClearanceTests (5), and RouteRetreatTests (6).
3. Run EndlessRoadEnduranceTests, three parameters 10/100/1000 km. Start with 10 km. All accepted regions are validated in the real core; then a 1 km rollback/forward sample run checks spatial selection and immutable high-water. Long tests are CPU workloads, may take time in Editor. Test Runner Output should include ENDLESS ROAD ... KM PASSED with generated/evicted, cached and spatial ID counts. Expected max 4 cached regions and max 32 selected road chunk IDs. These tests are not actual vehicle travel and do not generate scenery or Unity meshes.
4. Proceed to shared world-space mountain terrain, deterministic indexed turnout/prop layout, chunk mesh streaming, floating origin and frame-budgeted Web generation after these pass. Never confuse the finite geometry diagnostics with the final main-menu visual acceptance build.

User subsequently replied “passed” to the indexed route checkpoint. Detailed individual endurance logs are not supplied. No desktop work or third-party assets imported.

