# Namma Yatra — Phases 3, 4 and 5 implementation record

This branch carries the Someshwara → Agumbe → Sringeri Sharadamba Temple route and the twelve visual principles required for the rendering direction:

1. Procedural noise
2. Normal maps
3. Roughness map
4. Ambient occlusion
5. HDRI sky
6. Soft shadows
7. Planar reflection
8. Subsurface-scattering approximation
9. Particles
10. Volumetric-light approximation
11. Motion blur
12. Color grade

## Phase 3 — terrain, route and roadside detail
Existing implementation retained: OSM-derived route centreline, variable road-width estimates, road/shoulder colliders, Copernicus DEM terrain, slope-aware terrain layers, mapped bridge/water/woodland/landmark features, evidence-backed roadside vignettes and documented uncertainty. Existing twelve-effect rendering implementation remains integrated. Numeric road widths, exact drainage and photo-anchor positions are not asserted where source data does not support them.

## Phase 4 — living world
Added `WesternGhatsWorldDirector`: four-state weather transitions (humid cloud, ghat drizzle, monsoon rain, clearing), local rain particle volume following the player, wind-borne leaf/pollen particles, weather-driven fog and directional-light response, and generated low-level ambience/rain audio beds. These are procedural runtime systems; they are not a meteorological forecast or recordings of a specific location. Existing route traffic remains active with left-hand lane offsets, speed variation and obstacle braking.

## Phase 5 — passenger journey and economy
Added `PassengerJourneyDirector`: pickup/destination contract loop, variable passenger count, fare accumulation, completed-trip counter, distance tracking, fuel consumption and low-fuel behaviour with an on-screen journey HUD. Contract waypoints are relative to the player's current route direction; they are gameplay objectives, not surveyed bus stands or named real-world taxi ranks. Fuel economy and fare values are game-balance parameters, not OEM or regulated commercial rates.

## Verification boundary
Source changes are committed to the development branch. Static validation must run on the new commit. Unity Play Mode and WebGL build require a valid Unity activation configuration in GitHub Actions. Manual route playthrough, visual inspection, audio mix and performance profiling remain required before claiming release-ready completion.
