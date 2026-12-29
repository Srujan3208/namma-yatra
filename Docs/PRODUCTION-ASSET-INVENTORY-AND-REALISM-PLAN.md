# Namma Yatra — production asset and implementation inventory

Audit branch: unity6/crazygames-complete
Unity baseline: 6000.6.12f1
Target: desktop/mobile WebGL on CrazyGames
Visual source of truth: the two user-provided Namma Yatra driving references.

## Audit finding

The repository currently contains a compact runtime prototype, not a complete realistic 3D game asset library. The Unity scene contains a single runtime bootstrap object. The bootstrap's serialized configuration enables the temporary test-road fallback. The repository tree contains only a small set of source, resource and plugin files; no production vehicle model pack, high-detail vegetation pack, road/bridge modular kit, detailed landmark/temple kit, or production sound library is present in the audited tree.

This is the primary production-content gap. More C# alone cannot produce reference-level realism without suitable meshes, textures, materials, sound and scene composition.

## Existing foundations

- Unity 6 project and Built-in Render Pipeline WebGL baseline.
- Runtime bootstrap and procedural prototype vehicle.
- Rickshaw vehicle physics/controller, traffic and pedestrian directors.
- Vehicle camera rig and touch/keyboard control systems.
- OSM-derived route centreline for Someshwara → Agumbe → Sringeri.
- Copernicus GLO-30 terrain generation pipeline and runtime terrain loader.
- Road mesh/shoulder/marking builder with provisional widths and OSM feature matching.
- Weather, particles, HDRI and screen-space visual effects.
- Passenger journey/economy loop and opening experience.
- Static validation, Play Mode and WebGL GitHub Actions workflows.

## Required production asset inventory

| Package / asset family | Required content | Licensing and integration gate |
|---|---|---|
| Indian auto-rickshaw | Exterior body, cabin, roof/canopy, chassis, wheels, suspension, mirrors, lamps, seats, steering, dashboard; LODs and colliders | Must be original, commissioned, or explicitly licensed for game redistribution. Verify Indian three-wheel proportions and rear-view silhouette. |
| Road surface | Asphalt albedo/normal/roughness/AO, cracks, patches, wetness variants, edge lines, road debris | Prefer CC0 or compatible commercial game-use textures; record author, licence and source. |
| Roadside modular kit | Guardrails, concrete parapets, retaining walls, drains, culverts, milestones, signboards, poles, reflectors, barriers | Reconstruct using measured/OSM-supported geometry; do not copy Google imagery or Street View assets. |
| Western Ghats vegetation | Multiple canopy trees, understory trees, palms, ferns, shrubs, grasses, vines, moss, fallen leaves | Check licence, species plausibility, LODs, wind shader and WebGL overdraw. |
| Terrain and geology | DEM tiles, rock cliffs, soil/rock/grass layers, slope masks, erosion/rock meshes | Retain source provenance, resolution, coordinate reference and uncertainty. |
| Water and weather | Stream/waterfall meshes, foam, wet rocks, rain, mist, puddles and low-cost reflections | Mobile/WebGL fallback required; no costly always-on planar reflections. |
| Buildings and landmarks | Agumbe/Someshwara context buildings, village details, temple approach and Sringeri landmark | Do not misrepresent exact buildings; use licensed/original models and verify placement from lawful references. |
| Traffic and pedestrians | Regionally appropriate vehicles, clothing, rigs, animation clips, collision proxies | Human models and animations must have redistribution rights and proper rig/scale. |
| Audio | Engine loop, idle/rev/load, tyre/road, horn, brakes, rain, forest ambience, birds, water, UI | Record or license; document every source and ensure loop points and mix. |
| UI | Responsive HUD, route map, gear, speed, fuel, weather/time, pause/settings, mobile controls | Original UI assets; safe areas and input hit targets tested on mobile landscape. |

## Asset acquisition rules

1. Student status does not automatically grant all Asset Store products or third-party software. Use only assets whose current account entitlement and licence permit the intended use.
2. Do not automate downloads from private Unity Asset Store entitlements or use another user's credentials.
3. Do not commit access tokens, licence files, account credentials or unlicensed asset archives.
4. Every third-party asset must have a manifest entry with exact package name, publisher, URL, version, licence, attribution, intended use, file size, and redistribution permission.
5. Large source assets can live in Git LFS or release artifacts; keep generated WebGL build outputs separate from editable source assets.
6. Do not use Google Street View imagery, tiles, or extracted geometry as game assets. Use it only within Google's permitted viewing context for visual orientation. Prefer OSM/official open geodata and original modelling for the actual game.

## Geographic reconstruction plan

- Preserve the OSM route centreline and Copernicus terrain foundation.
- Segment the route into surveyed-by-reference visual zones: Someshwara approach, lower ghat, dense forest bends, Agumbe crest/village, Agumbe–Sringeri rural corridor, river/bridge approaches, Sringeri arrival.
- For each zone, record coordinate bounds, source date, terrain elevation source, road width evidence, road furniture evidence, landmark confidence and required custom assets.
- Use official/open DEM and OSM data where licence-compatible. Road width inferred from highway class remains an estimate, not a measured fact.
- Build road cross-sections, shoulders, drainage, retaining walls and guardrails with per-segment profiles; validate against lawful ground-level photographs and independent measurements.
- Add a visible in-game OpenStreetMap attribution where required.

## Camera, art direction and twelve animation principles

- Chase camera is default, matching the reference: rear three-quarter/near-centred rickshaw, horizon and road bend visible, no excessive distance or FOV distortion.
- Cockpit camera is selectable and uses a separate interior framing.
- Camera collision, slope alignment, damping and look-ahead must be tested through tight bends and guardrail sections.
- Principle mapping: squash/stretch on tyres/suspension/soft parts only; anticipation in braking/crossings; staging in silhouette and HUD; pose-to-pose for vehicle/UI states; follow-through in suspension/accessories; slow-in/out in steering/camera/UI; arcs in steering/camera; secondary action in foliage/weather/wheels; timing tied to speed and surface; restrained exaggeration; solid mesh proportions/normals/material boundaries; appeal through coherent regional art direction.
- Principles are not certified complete until real in-game captures and human visual QA are reviewed.

## Performance and quality plan

The requested 1–2 GB source footprint is acceptable as a development repository target, but a 1–2 GB WebGL download is not a sensible default for browser users. Keep high-quality source assets, then create platform-specific compressed texture/mesh/audio variants, LODs, streaming/scene chunks and optional quality packs. Set a practical WebGL download budget after measuring target devices and CrazyGames requirements.

- Desktop High: higher texture resolution, richer vegetation, soft shadows, ambient occlusion and restrained wet-road effects.
- Desktop Medium: lower shadow/reflection cost and fewer foliage instances.
- Mobile WebGL: reduced texture sizes, instanced vegetation, limited transparency, low-cost water, no expensive reflection camera and simplified post effects.
- Measure first-load bytes, peak memory, shader compile time, frame time, draw calls and GPU overdraw.

## Ordered implementation gates

1. **Asset foundation:** acquire and legally record vehicle, vegetation, road, environment and audio packages; validate import and licence.
2. **Vehicle replacement:** replace primitive prototype with detailed rickshaw model; set scale, pivots, colliders, wheel bones, materials, LODs and animation hooks.
3. **Road and terrain:** validate terrain coverage and route alignment; replace test-road fallback with full route; add realistic cross-sections and roadside kit.
4. **World dressing:** vegetation distribution, rocks, waterfalls, bridges, signs, village and temple approach.
5. **Lighting and camera:** compose reference-matched chase view, sky, exposure, fog, shadows and wet materials.
6. **HUD and audio:** implement final responsive interface and coherent vehicle/environment sound.
7. **Animation principles:** inspect all twelve in motion; fix timing, overlap, staging and appeal.
8. **Validation:** Unity editor, Play Mode, desktop WebGL and mobile WebGL; controls, scene/camera visibility, loading, memory and performance.
9. **Release:** create preview only after browser rendering is confirmed. Never claim completion based solely on a successful build.

## Current stop conditions

- Do not claim photorealistic parity until the real model packs are imported and the scene is reviewed.
- Do not use the temporary physics test road as the final playable route.
- Do not ship a black screen; WebGL preview must show a rendered frame and provide actionable diagnostics on failure.
- Do not deploy production without explicit approval.
