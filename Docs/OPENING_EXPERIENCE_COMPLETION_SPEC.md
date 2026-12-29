# Namma Yatra — opening experience and front-end completion specification

## Status at audit (2026-12-29)

This is a required production-facing workstream, not an optional polish item. The current Unity branch contains vehicle, route, terrain, rendering-effect and CrazyGames bridge source work. The checked-in `Assets/Scenes/NammaYatraPrototype.unity` currently has an empty `SceneRoots` array, so this scene file does not prove that a playable menu or runtime composition is wired. The opening flow must not be marked complete until the scene is populated, all screens are connected, and Play Mode/browser evidence exists.

## Experience direction

The first 10–15 seconds should communicate a premium, grounded Karnataka road-trip simulator. Avoid a generic flat Unity menu, neon arcade clutter or a static loading screen. Use a real-time 3D scene as the background: the auto-rickshaw in a scenic Western Ghats roadside location, layered rainforest depth, a visible winding road, soft atmospheric mist, warm late-afternoon lighting and restrained environmental motion. The title and controls must remain crisp and readable over the scene.

The 12 rendering principles apply to the 3D scene behind the interface, subject to WebGL/mobile budgets:
1. Procedural surface noise — road and environment material breakup.
2. Normal maps — road, concrete, vehicle and foliage detail.
3. Roughness/smoothness maps — differentiated asphalt, paint, metal, glass and wet surfaces.
4. Ambient occlusion — contact grounding without crushing dark foliage.
5. HDRI sky — calibrated with the directional sun and scene exposure.
6. Soft shadows — stable vehicle/foliage shadows with scalable quality.
7. Planar reflections — selective water/puddle use, throttled on WebGL.
8. Subsurface-scattering approximation — foliage transmission/backlighting.
9. Particles — restrained mist, dust, rain/spray as weather requires.
10. Volumetric-light approximation — forest shafts with low overdraw.
11. Motion blur — disabled or very subtle in menus; never blur text or UI.
12. Colour grading — coherent cinematic palette, preserve road/vehicle material readability.

## Screen flow

### 1. Boot and loading
- Show branded logo/title, short progress feedback and a non-blocking asset-loading state.
- Preload only menu-critical assets first; defer distant route/traffic assets.
- Handle WebGL context loss, failed asset load and retry.
- Respect CrazyGames pause/audio lifecycle and avoid autoplay audio before user interaction.

### 2. Main menu
- Primary actions: **Continue**, **Drive**, **Route**, **Garage**, **Settings**.
- Continue appears only when a valid saved session exists.
- Show current selected route, weather/time preset and vehicle in a compact status strip.
- Include a clear exit/back behaviour for nested screens; avoid accidental game start.
- Keyboard, mouse, touch and gamepad focus must be navigable.

### 3. Route / map selection
- Present a readable route map for Someshwara → Agumbe → Sringeri with route direction and named stops.
- Provide route preview camera shots and distance/elevation summary; mark estimated data as estimates.
- Allow selecting unlocked route segments/checkpoints, but do not imply alternate roads exist until their geometry is implemented.
- Show terrain/road conditions and optional weather/time selection only when those options affect gameplay.
- Start driving from the selected valid spawn/checkpoint; prevent spawning outside the road collider.

### 4. Garage / vehicle selection
- Rotate and inspect the auto-rickshaw in a 3D turntable view.
- Display only vehicles/skins actually implemented and unlocked.
- Provide paint/trim choices only if they persist and render correctly in gameplay.
- Keep the selected vehicle consistent between garage, menu preview and gameplay.

### 5. Settings
- Graphics: Low / Medium / High plus resolution/render scale where supported.
- Audio: master, engine, environment, UI; obey CrazyGames platform mute state.
- Controls: steering sensitivity, button layout, invert options only where implemented.
- Camera: chase/cockpit, camera sensitivity and shake toggle.
- Gameplay: transmission/assist options only where supported.
- Accessibility: UI scale, high-contrast option, reduced motion and readable text.
- Persist preferences safely; include Restore Defaults and clear feedback.
- On mobile, explain landscape orientation and show an accessible rotate-device gate in portrait.

### 6. Pre-drive briefing
- Show selected vehicle, start point, destination, route distance and control hints.
- A single prominent **Start Driving** action enters gameplay.
- Ensure touch controls are visible and large enough on the first frame of gameplay.

### 7. Pause and results
- Pause: Resume, Restart checkpoint, Map, Settings, Main Menu.
- Pause must stop vehicle forces, horn/audio and gameplay timers; focus loss must safely pause.
- Results/checkpoint summary: distance, time, safe-driving events and next checkpoint; do not invent scoring systems that have no gameplay implementation.

## Visual and interaction acceptance criteria
- Consistent typography, spacing, icon language, panel treatment and focus/pressed/disabled states.
- Use real 3D scene capture/rendering rather than a generic stock background.
- UI has contrast against bright sky and dark foliage; no title or action overlaps the rickshaw.
- Animations use purposeful easing, short durations and reduced-motion alternatives.
- Touch targets are at least 44 CSS px where practical; simultaneous multi-touch driving remains supported.
- Orientation gate blocks gameplay in portrait and resumes correctly in landscape without losing selected route/settings.
- No menu control is decorative: every visible action works, and unavailable options are clearly disabled or omitted.
- Loading and transitions do not freeze the browser main thread for long tasks.

## Engineering implementation sequence
1. Create a dedicated menu scene and explicit scene-flow/state controller.
2. Build menu UI prefabs and reusable navigation/focus system.
3. Add the 3D menu showcase camera, vehicle presentation rig and environment composition.
4. Implement route map/selection from the existing route data, with truthful route metadata.
5. Implement garage selection and persistence for supported customizations.
6. Implement settings persistence and live application to quality/audio/camera/input systems.
7. Wire pre-drive briefing, gameplay entry, pause, restart and results.
8. Add automated Play Mode tests for navigation, persistence, scene transitions, orientation gate and pause safety.
9. Run Unity Play Mode, then a real WebGL build and browser/device QA. Capture screenshots/video of every screen at desktop and mobile landscape sizes.

## Release gate
The opening experience is not complete until all screens are connected to real state, the Unity scene is no longer empty, Play Mode tests pass, WebGL build succeeds, and manual browser/device checks confirm landscape, touch, audio lifecycle, menu navigation and loading. The CrazyGames upload package must be generated from that verified WebGL build, not from source files or the old HTML prototype.
