# Namma Yatra — route, vehicle and presentation engineering specification

**Engine:** Unity 6 (6000.6.12f1)  
**Primary release:** CrazyGames WebGL  
**Development branch:** `unity6/crazygames-complete`  
**Route:** Someshwara → Agumbe → Sringeri, Karnataka

## Accuracy policy

Do not label a feature “exact” unless it is supported by a traceable reference. OpenStreetMap tags are useful for route geometry and mapped roadside assets, but they do not provide the exact appearance, wording, dimensions, paint, mounting height or facing direction of every physical road sign. SRTM90m elevation samples at 500m spacing are interpolated and are not survey-grade. Any estimated geometry must be tagged as estimated in source and in QA reports.

## Route baseline already in repository

The current route GeoJSON records:
- Route distance: 36.2763 km.
- Elevation samples: 136–699 m.
- Elevation source: SRTM90m, sampled every 500m and interpolated.
- Someshwara–Agumbe: NH169A; OSM corridor tags include trunk, two lanes, asphalt and shoulders, but not all tags apply to every segment.
- Agumbe–Sringeri: SH27; mapped as primary, with width/lane/surface tags incomplete.
- OSM roadside extract: 117 features in its source corridor, including mapped landmarks, roads, forest, water, barriers, bridges, signs and drainage where tagged.

These are a route-data baseline, not proof that every curve, shoulder, signboard or landmark has been reconstructed at centimetre accuracy.

## Road reconstruction acceptance criteria

Build and validate the road as a continuous georeferenced corridor, not a generic repeated track:
1. Preserve source centreline order, route junctions and segment identity.
2. Use measured width where explicitly tagged; distinguish estimates and fallbacks in the generated report.
3. Model road camber, longitudinal grade, banking, cut/fill transitions and curve radius from measured reference data where available.
4. Apply asphalt variation, aggregate grain, repaired patches, cracks, edge breakup and drainage appropriate to each segment without random noise obscuring lane markings.
5. Keep shoulders, drains, retaining walls, guardrails, parapets and bridge decks on their mapped side and conform them to terrain.
6. Road markings must change by segment: centreline type, edge lines, stop/give-way markings, arrows and hazard hatching only where verified. Do not invent road markings.
7. Signboards need an inventory keyed by coordinates/OSM ID or survey ID, with face text, language, sign type, dimensions, colours, orientation, support structure and photographic source. Until the actual board is evidenced, mark it as “unverified placeholder”; do not claim an exact replica.
8. Every roadside landmark must be placed at its source location and use a model/texture matching photographic evidence, not just a floating label.

## Required route survey inventory

For each route segment, collect:
- GPS start/end and direction of travel.
- Road width and usable paved width.
- Lane count and centreline/edge marking.
- Curve radius, gradient and camber.
- Shoulder type/width and drainage.
- Barrier/retaining-wall type and extent.
- Bridge/culvert identity and dimensions.
- Every signboard: exact text (Kannada/English), sign category, colour, shape, dimensions, position, direction, height and photo.
- Shops, bus stops, fuel stations, viewpoints, settlements, temples, junctions and other named places.
- Surface condition, potholes, patches and local hazards.
- Photo/video evidence source and capture date.

## Vehicle engineering

The auto-rickshaw is a three-wheel, rear-drive vehicle. Keep the visual model and physics rig as separate, inspectable assemblies:
- Chassis and body shell with realistic proportions and panel thickness.
- Front steering assembly, handlebar, fork, front mudguard, steering linkage and front brake.
- Rear axle, differential/transmission housing, two rear wheels, suspension arms and shock absorbers.
- Tyre casing, tread, sidewalls, rims, hubs, lug nuts and brake hardware.
- Engine, cooling fins, intake, exhaust header/silencer, fuel tank and service access.
- Windscreen, roof/canopy, pillars, cabin, passenger bench, floorboard, steps, mirrors, lamps, indicators, reflectors, registration plates and door/side rails.
- Separate colliders and WheelColliders; visual meshes must not be used as one oversized physics collider.
- Suspension travel, spring/damper, tyre friction, load transfer, rollover tendency, braking, reverse and traction must be calibrated against reference vehicle measurements and tested telemetry.
- Do not silently use a generic mass, torque or dimensions as real-world specifications; mark uncalibrated values as prototype tuning.

## Traffic vehicle engineering

Each traffic class needs its own 3D model, wheelbase/track, mass range, collider layout, suspension, braking, steering response, acceleration and lane behaviour. Required classes include local two-wheelers, cars, buses, goods vehicles and other locally observed vehicles. Avoid cloning one generic mesh and changing its colour. Models must include class-specific bodywork, lamps, mirrors, wheels, windows, registration plates and visible mechanical details. Traffic AI must respect lane direction, speed limits, curves, following distance, overtaking restrictions and junction priority.

## Camera and control presentation

- Default: third-person chase camera, slightly elevated and centred, showing the complete rickshaw and enough road ahead to anticipate bends.
- Secondary: cockpit camera with dashboard/handlebar and road visibility; switchable during play.
- Camera motion: damped follow, obstacle collision avoidance, speed-dependent look-ahead and restrained FOV change; no distracting exaggerated shake or lean.
- Mobile: landscape-only with a clear orientation gate. Controls must remain inside safe areas and be sized for thumbs.
- Left side: steering input (prefer a responsive steering pad or wheel with visible neutral position).
- Right side: accelerator as the largest primary control; brake separate and easy to reach; reverse/handbrake secondary.
- Upper corners: speed, gear/direction, fuel and mission/navigation status; camera, lights, horn and pause as compact secondary actions.
- All touch controls need pointer-down/up/cancel handling, multi-touch testing, focus-loss reset and accessible contrast.
- Desktop keyboard mapping remains available for development and browser testing.

## Twelve rendering principles — implementation and QA

1. Procedural noise: controlled, scale-aware surface breakup.
2. Normal maps: correct tangent-space detail and mip behaviour.
3. Roughness maps: physically plausible asphalt, rubber, painted metal, glass, foliage and wet surfaces.
4. Ambient occlusion: contact shading with mobile performance limits.
5. HDRI sky: correctly exposed environment lighting and reflections.
6. Soft shadows: stable cascades, bias and distance tuned for the route.
7. Planar reflections: selective water/large reflective surfaces; avoid rendering every surface.
8. Subsurface scattering: foliage transmission approximation explicitly labelled as approximation where used.
9. Particles: rain, road spray, dust, mist and environmental particles with quality scaling.
10. Volumetric lighting: performance-scalable shafts/haze approximation where true volumetrics are too expensive.
11. Motion blur: restrained and optional; must not blur road hazards or UI.
12. Colour grading: consistent natural daylight, overcast, rain and dusk profiles; avoid oversaturation.

## Verification gates

A feature is complete only after:
- Unity compiles with no new errors or warnings attributable to the feature.
- EditMode/PlayMode tests cover the relevant behaviour.
- The WebGL build succeeds and is opened in a real browser.
- Mobile landscape and multi-touch behaviour are tested on a real device/browser.
- Visual comparison screenshots are reviewed at representative route locations.
- Performance and memory are measured on the target device class.
- Source evidence and estimated values are clearly recorded.

## Known evidence gaps to close

The current OSM extract and route data do not prove exact signboard artwork/text for every sign, every road marking, exact road width at every metre, surveyed camber/curve radius, exact roadside shop fronts, or a complete vehicle make/model specification. Capture or obtain reference photos/video and measurements for those details before claiming exact reconstruction. Preserve attribution for OpenStreetMap and other datasets/assets and check each asset licence before shipping.
