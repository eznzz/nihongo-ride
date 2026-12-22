# Nihongo Ride — Unity URP

Web-first endless Japanese mountain pass driving experience. Unity 6 LTS / URP / C#. Original assets are retained under assets/ (outside the Unity project). Previous Three.js implementation is preserved in branch archive/threejs. No JavaScript game runtime remains on main.

Status: migration scaffold, not yet a playable Unity project. Open Unity Hub and create a Universal 3D project in UnityProject using a supported Unity 6 LTS editor; retain the scripts and configure URP and Web Build Support. Pin the exact editor and package versions after successful import.

## Platform scope

Web only until stable browser release. Desktop is deferred, not a parallel workstream. Validate changed modules selectively; browser integration checks at milestones.

## Approved atmosphere
Dynamic Dawn is the only supported atmosphere. See [canonical specification](docs/dynamic-dawn.md). It supersedes any fixed lighting or full day-cycle proposals above.
