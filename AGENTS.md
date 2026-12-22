# Engineering rules

Unity URP only; Web is the sole active target. Desktop builds are deferred; no desktop-specific implementation, profiles, CI or testing until explicitly approved. Preserve original assets. Test only changed modules and directly affected dependencies; full regression/build for releases or explicit integration validation. Do not claim editor or browser verification without actual execution. Keep residential buildings distant; prioritize road surface, shoulders, walls, tunnels and near vegetation. No racing mechanics.

## Platform scope

Web only until stable browser release. Desktop is deferred, not a parallel workstream. Validate changed modules selectively; browser integration checks at milestones.

## Approved atmosphere
Dynamic Dawn is the only supported atmosphere. See [canonical specification](docs/dynamic-dawn.md). It supersedes any fixed lighting or full day-cycle proposals above.
