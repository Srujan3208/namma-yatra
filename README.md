# Namma Yatra

A 3D Indian auto-rickshaw driving simulator inspired by the real road journey from **Someshwara (Agumbe foothills) → Agumbe → Sringeri Sharadamba Temple**, Karnataka.

## Project direction
- Engine: Unity 6 LTS
- Language: C#
- Primary release target: CrazyGames browser game (Unity WebGL)
- Secondary target: desktop/editor development
- Vehicle: Indian auto-rickshaw with third-person and cockpit camera modes
- World: road-first reconstruction using real-world road geometry and terrain references

## Geographic accuracy is a core requirement
The game route must follow the actual Someshwara–Agumbe–Sringeri road corridor. Do not invent a generic mountain road and label it real. The route research, source links, and reconstruction rules are in [Docs/REAL_WORLD_ROUTE.md](Docs/REAL_WORLD_ROUTE.md).

The intended workflow is:
1. Obtain and validate road centerline geometry from OpenStreetMap (ODbL) and compare it with official road references and ground-level drive footage.
2. Build the road from the measured centerline, preserving the real bends, junctions, gradients and settlement order.
3. Reconstruct terrain from elevation data; use reference imagery for vegetation, buildings, bridges and roadside details.
4. Clearly distinguish verified geographic features from artistic approximations.

## Repository structure
- `Assets/Scripts/Vehicle`: vehicle physics and controls
- `Assets/Scripts/Camera`: camera modes
- `Assets/Scripts/Route`: route checkpoints and progression
- `Docs`: geographic research and development notes

## CrazyGames compatibility
- Official CrazyGames SDK v3 bridge for Unity WebGL is in `Assets/Plugins/WebGL`.
- C# platform adapter exposes gameplay start/stop and optional midgame/rewarded ad requests.
- Release requirements and upload checklist: [Docs/CRAZYGAMES_RELEASE.md](Docs/CRAZYGAMES_RELEASE.md).
- Initial download target: ≤50 MB (≤20 MB for mobile homepage eligibility); total package ≤250 MB; ≤1500 files.

## Current status
CrazyGames platform integration code is committed, but a playable Unity scene, imported verified road geometry, 3D environment, tested WebGL build and CrazyGames Preview validation are not yet included. The project is not ready for submission yet.

## Data and attribution
OpenStreetMap data is © OpenStreetMap contributors and is available under the Open Database License (ODbL). Any OSM-derived map data included in a release must carry the required attribution and comply with ODbL.