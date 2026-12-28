# Unity project and prototype setup

## Project baseline
- Unity 6.7 LTS, editor version 6000.6.12f1.
- WebGL Build Support is required for CrazyGames export.
- UGUI is included through com.unity.ugui.
- The startup scene is Assets/Scenes/NammaYatraPrototype.unity and is listed in ProjectSettings/EditorBuildSettings.asset.

## Run the basic prototype
1. Open the repository root in Unity Hub with the pinned editor version.
2. Open Assets/Scenes/NammaYatraPrototype.unity.
3. Press Play. PrototypeGameBootstrap auto-creates the temporary test road, geometric rickshaw, physics, camera, lights and HUD.
4. Review Console messages prefixed [Namma Yatra QA]. These confirm references and control widgets are wired; they do not replace actual driving tests.

## Vehicle implementation
- RickshawVehicleController: front steering WheelCollider, two driven rear WheelColliders, direction change braking, speed limits, service brake, rear handbrake, upright recovery, angular damping, lateral damping, wheel visual sync, horn and headlamps.
- RickshawInput: combines keyboard and touch input.
- DriveTouchButton: pointer down/up controls, including simultaneous multi-touch.
- VehicleCameraRig: smooth chase and cockpit view, with basic camera collision avoidance.

## Controls
See DRIVING_CONTROLS_QA.md for keyboard and touch controls.

If Unity reports that UnityEngine.Input is disabled, open **Edit → Project Settings → Player → Other Settings → Active Input Handling**, select **Both** or **Input Manager (Old)**, and restart the Editor.

## Temporary road
PrototypeTrackBuilder generates a short curved road for vehicle handling checks. It is intentionally separate from the real route. Do not reuse its points as the Someshwara–Agumbe–Sringeri route.

## Real route data
GeoJsonRoadBuilder accepts a WGS84 GeoJSON FeatureCollection containing a LineString with [longitude, latitude, elevationMetres] coordinates. It does not fabricate road points. Use measured elevation with a known vertical datum. The importer currently builds a simple road ribbon; proper terrain intersection, road width variation, shoulders, cut/fill and junctions are later environment work.

## Verification
No Unity Editor or WebGL toolchain was available to this coding session. The project has not yet been compiled or played in Unity. Run the checklist in DRIVING_CONTROLS_QA.md before treating the controls as verified.
