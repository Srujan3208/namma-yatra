# Namma Yatra — Unreal Engine migration architecture

Status: migration scaffold only. This is not yet a packaged or playable Unreal build.

## Why migrate

The current Unity branch is a prototype with procedural/block-built assets and a Built-in Render Pipeline WebGL target. Lowering exposure cannot turn placeholder geometry into production-quality art. The primary gap is asset fidelity, lighting/material authoring, scene composition and animation—not a single brightness value.

## Engine target

- Unreal Engine 5.9 project scaffold.
- Chaos Vehicles for the three-wheel vehicle dynamics foundation.
- Enhanced Input for keyboard, gamepad and touch action mapping.
- UMG for menu, settings, map, pause, restart and driving HUD.
- Lumen and Virtual Shadow Maps for high-quality desktop rendering where supported.
- Separate scalable mobile profile: baked/static lighting or carefully budgeted dynamic lights, reduced foliage density, LODs/HLODs, texture streaming; do not assume Lumen/Nanite are available on every target.
- Blender source assets from the Unity repository are retained as editable sources; they must be audited, exported to FBX/glTF and re-materialed for Unreal. Existing Unity C# procedural geometry is not automatically converted into Unreal assets.

## Multi-target delivery

1. Windows native build — high-fidelity reference build, full desktop renderer, keyboard/controller.
2. Android native build — mobile renderer, touch controls, scalable quality tiers, thermal/performance profiling.
3. Browser build — Unreal 5.9 WebAssembly/WebGPU target is experimental. Epic's 5.9 release notes describe desktop/mobile rendering tiers, but state that the web platform currently supports code-based projects only. Treat this as an experimental compatibility target and test it on CrazyGames browsers before committing to it.
4. High-end browser fallback — Pixel Streaming runs a packaged Unreal app on a separate GPU host and streams frames/audio over WebRTC. It requires a persistent GPU server, WebRTC signalling/TURN/network configuration and ongoing compute costs. A Cloudflare Worker is not a GPU host and cannot render Unreal frames.

## Current deployment topology

- GitHub: source and CI.
- Cloudflare Worker: static browser entry point and lightweight web assets only.
- GPU host: not provisioned. Pixel Streaming cannot be published until a GPU host and networking are configured.
- Vercel: not used for this migration.
- Existing Unity branch remains intact as fallback; this branch is the Unreal migration workspace.

## Art direction and realism gates

- Reference a real Indian auto-rickshaw silhouette and measured proportions. Do not claim an OEM-specific model until a model/year is selected and reference data is available.
- Separate body panels, roof, chassis, cabin, passenger bench, windscreen, lamps, indicators, mirrors, wheels, tyres, hubs, front fork, rear suspension, engine casing, exhaust and dashboard as independently authored meshes.
- PBR materials: physically plausible base colour, metallic, roughness, normal and AO maps. No flat unlit body materials.
- Natural exposure: calibrated exposure; correct sky/light intensity; no clipped highlights, yellow wash or plastic materials; preserve foliage greens, road texture and dark vehicle detail.
- Realistic Western Ghats scene: terrain, road profile, drainage, retaining walls, guardrails, regional vegetation, mist/rain/wetness, signs and village/temple landmarks. Use licensed or original assets only.
- Camera: physically plausible chase camera with spring arm, damping, collision, subtle speed response and optional cockpit/bonnet/wide views.
- No cartoon outlines, toy proportions, exaggerated saturation or flat materials.

## Twelve animation principles — simulator adaptation

1. Squash and stretch: do not deform rigid vehicle body; use tyre/suspension compression and soft accessory rigs only.
2. Anticipation: subtle suspension/load transfer and brake-light/driver preparation before movement; pedestrian crossing anticipation.
3. Staging: keep rickshaw, road horizon, hazards and route readable; avoid HUD overlap.
4. Straight ahead / pose to pose: deterministic vehicle/traffic states plus authored character animation clips where rigs exist.
5. Follow-through / overlapping action: suspension, mirrors on real pivots, hanging accessories, foliage and clothing settle with physically plausible lag.
6. Slow in / slow out: throttle, braking, steering, camera and character transitions use tuned response curves.
7. Arcs: steering, wheel rotation, pedestrian gait and camera transitions follow smooth paths.
8. Secondary action: indicators, wipers, foliage, rain, dust, engine vibration and pedestrian gestures support primary driving.
9. Timing: engine RPM, wheel speed, gear shifts, suspension and animation rates are synchronized to physical movement.
10. Exaggeration: restrained and grounded; increase readability without cartoon behaviour.
11. Solid drawing: accurate three-dimensional forms, consistent scale, silhouette, perspective, topology and material thickness.
12. Appeal: coherent regional art direction, clean visual hierarchy, believable vehicle and world, polished transitions and responsive UI.

## Menu and required controls

The first menu must contain Play, Settings, Map and Restart Journey. Restart is disabled on the title screen and enabled in pause/gameplay context. Gameplay pause menu must include Resume, Restart Journey, Settings and Main Menu. Restart reloads the current gameplay level and resets journey state. Every button must have hover/focus/pressed/disabled states and keyboard/controller/touch navigation.

## Current scaffold

The Unreal project and C++ module establish a starter project, Chaos vehicle pawn API, game mode and player-controller restart/pause actions. They do not include a production vehicle skeletal mesh, wheel setup, input mapping assets, UMG widget assets, levels, landscape, foliage, audio, lighting bake or packaged builds yet.

## Required migration sequence

1. Open project in UE 5.9; generate project files; compile C++ module; resolve API/version mismatches.
2. Export and inspect Blender assets; create production rickshaw skeletal mesh, wheel bones, collision, LODs and PBR materials.
3. Build Chaos vehicle setup: wheel definitions, suspension, steering, differential/drive torque, brake, reverse and gear state; calibrate against measured reference.
4. Reconstruct Western Ghats level with terrain/road/landmarks/vegetation and lighting.
5. Build UMG main menu/settings/map/pause/restart and responsive HUD.
6. Implement all twelve principle adaptations with animation/physics review.
7. Add sound, traffic, pedestrians, weather and mission loop.
8. Validate Windows first, then Android, then experimental WebAssembly/WebGPU. Evaluate Pixel Streaming only if native browser WebAssembly cannot meet the visual target and GPU hosting is available.
9. Publish only builds that pass target-device and browser tests.

## Validation truth

No Unreal Engine 5.9 installation or packaged build runner is configured in this environment. No Unreal compile, cook, package, WebAssembly build, Android build, Windows build or browser runtime test is claimed by this scaffold commit.
