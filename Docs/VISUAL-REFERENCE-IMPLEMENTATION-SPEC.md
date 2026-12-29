# Namma Yatra — Visual Reference Implementation Specification

Status: active visual target; not a claim that the current build matches the references.

## Source of truth
Use the two user-supplied Namma Yatra driving screenshots as the visual direction:
- Third-person rear chase view, rickshaw centered slightly below the horizon.
- Wet, winding Western Ghats road, dense tropical foliage, waterfalls/streams, valley depth, mist and warm sun shafts.
- Yellow/black Indian auto-rickshaw with readable silhouette, cabin, roof, lights, mirrors, wheels and rear details.
- Minimal premium HUD: brand and route progress at top, weather/time and pause, small side actions, steering at lower left, pedals at lower right, compact speed/fuel/gear cluster at bottom center.
- Avoid clutter and keep the road/vehicle as the visual hero.

## Camera and composition
- Default camera is a stable third-person chase camera, not a distant high-angle overview.
- Keep the complete rickshaw visible with enough road visible ahead to read corners and hazards.
- Use smooth follow, speed-aware look-ahead, modest FOV response and restrained corner lean.
- Camera must avoid terrain/guardrail clipping and remain stable on slopes.
- Cockpit view is a secondary selectable view; preserve the chase view as default.

## Environment and materials
- Prioritize terrain silhouette and road continuity before micro-detail.
- Road: believable asphalt roughness, lane/edge markings, shoulder transitions, guardrails and drainage details.
- Vegetation: layered canopy, understory, roadside ferns, rocks, moss and varied tree silhouettes; avoid repeated obvious clones.
- Waterfalls/streams: flowing-water appearance, wet rock transitions and restrained reflections.
- Lighting: warm directional sunlight through foliage, soft shadows, atmospheric distance haze and controlled exposure.
- Wet-road reflections must be performance-scaled; do not use expensive full-resolution planar reflections on low-tier devices.
- Use bundled terrain/HDRI/OSM data only where it actually loads and has valid coordinates; never present the temporary test track as the real route.

## Vehicle quality
- Maintain accurate three-wheel proportions and a recognizable Indian auto-rickshaw profile.
- Separate body panels, roof/canopy, windshield, cabin opening, seat, lamps, mirrors, bumpers, wheels, tyres, tread, suspension and drivetrain details.
- Materials should distinguish painted metal, rubber, glass, chrome and fabric/canopy.
- Wheel roll, front steering, suspension response, body lean and brake lamps should agree with vehicle motion.
- Do not deform rigid panels to force squash-and-stretch; use suspension compression and tyre response instead.

## HUD and interaction
- Keep controls large enough for touch and anchored to safe screen margins.
- Steering, accelerator, brake, reverse, handbrake, horn, lights, camera, reset and pause must remain independently operable.
- Speed, gear, fuel and route progress must reflect live gameplay state, not decorative values.
- Maintain keyboard support on desktop and touch support on mobile.
- HUD must scale cleanly at 16:9, ultrawide and mobile landscape aspect ratios.
- Keep contrast readable over bright foliage and dark road surfaces.

## Twelve animation principles adapted to a driving simulator
1. Squash/stretch: use only on suspension, tyres and soft elements; keep the vehicle chassis rigid.
2. Anticipation: brake-light onset, steering setup and pedestrian crossing pauses.
3. Staging: clear road/vehicle silhouette and uncluttered HUD.
4. Pose-to-pose: consistent authored states for steering, braking, suspension and UI transitions.
5. Follow-through/overlap: suspension settling, canopy/accessory response and foliage movement.
6. Slow-in/slow-out: filtered steering/throttle, camera easing and UI transitions.
7. Arcs: steering, camera orbit and pedestrian motion follow smooth arcs.
8. Secondary action: wheel rotation, foliage, rain, water and subtle vehicle vibration.
9. Timing: motion rates must match vehicle speed, road surface and input.
10. Exaggeration: restrained cinematic emphasis only; preserve believable scale.
11. Solid drawing: inspect proportions, mesh silhouette, normals, material separation and intersections.
12. Appeal: coherent Indian regional identity, premium lighting, readable composition and polished UI.

## WebGL performance gates
- Use adaptive quality tiers; avoid enabling expensive effects indiscriminately.
- Pool roadside props and particles; limit transparent overdraw and real-time reflection updates.
- Verify memory, draw calls, shader compatibility and frame pacing on desktop and mobile browsers.
- Never hide the loading overlay until Unity has successfully created the player/camera and rendered a valid frame.
- On failure, show a visible actionable error instead of a silent black canvas.

## Verification gates before calling the target achieved
- Unity editor scene review and Play Mode review.
- WebGL build validation and actual browser rendering test.
- Test chase/cockpit camera, all controls, pause/resume/reset, road collisions, route progress and fallback startup.
- Capture real gameplay screenshots at matching camera framing and compare against the two references.
- Do not claim visual parity based only on source inspection or CI success.

## Current known gap
The current bootstrap constructs a procedural prototype vehicle and includes a temporary physics test-road fallback. That is not equivalent to the two photorealistic reference images. The project has terrain, OSM roadside, HDRI and visual-effect systems, but their integrated appearance and runtime loading must be verified in the actual WebGL scene.