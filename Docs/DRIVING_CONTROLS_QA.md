# Basic driving prototype controls and QA

## Keyboard
| Action | Input |
|---|---|
| Accelerate | W / Up Arrow |
| Reverse | S / Down Arrow |
| Steer left / right | A / D or Arrow keys |
| Service brake | Space |
| Rear handbrake | Left or Right Shift |
| Horn | Hold H |
| Headlights | L |
| Chase / cockpit camera | C |
| Reset vehicle | R |
| Pause / resume | Escape |

## Touch
The runtime HUD provides independent press-and-hold controls for left, right, drive, reverse, service brake, rear handbrake and horn. Lights, camera, reset and pause are tap controls. Multiple touch buttons can be held together; steering and throttle directions are combined independently.

## Vehicle systems
- Single steerable front wheel and two powered rear wheels.
- Rear-wheel drive, forward/reverse speed limits and direction-change braking.
- Service brake acts on all wheels; handbrake applies stronger braking to both rear wheels.
- Speed-dependent steering reduction, upright recovery torque, angular damping and lateral velocity damping.
- Wheel mesh transforms are synchronized from WheelCollider poses.
- Headlamp toggle, temporary generated horn tone, speed display, chase/cockpit camera and reset.

## Temporary test environment
The runtime creates a short curved test road and basic geometric rickshaw so controls can be exercised before detailed modelling. This is a physics test blockout only. It is not the Someshwara–Agumbe–Sringeri road and must not be presented as an accurate reconstruction.

## QA checklist
1. Enter Play mode and confirm the vehicle rests on the road without falling through it.
2. Hold W, then release; confirm forward acceleration and coasting.
3. Hold S from rest; confirm reverse motion. While moving forward, hold S and verify the vehicle brakes before reversing.
4. Hold A and D separately; verify steering changes direction and returns to centre on release.
5. Hold Space; verify all-wheel service braking. Hold Shift; verify rear handbrake braking.
6. Hold H; verify horn audio starts and stops on release.
7. Tap L; verify both headlamps toggle. Tap C; verify chase/cockpit view changes. Tap R; verify the vehicle returns upright to the start. Tap Escape; verify pause overlay and resume.
8. Repeat driving controls using simultaneous touch presses on a touch device or browser emulator.
9. Check Console for missing references, missing fonts, wheel setup or physics errors.

## Test execution record

| Phase 2 GeoJSON route asset parses as valid 3D FeatureCollection | Static JSON validation only | Two connected route legs, 935 coordinate triplets |
| Runtime road ribbon and MeshCollider | NOT RUN | Unity Play Mode inspection; inspect bends, mesh winding and collision |
| Vehicle spawn aligns with real route elevation and heading | Static source inspection only | Play Mode: vehicle rests on road at Someshwara start |
| Procedural asphalt albedo/normal/roughness/AO generation | Static source inspection only | Play Mode: inspect material channels, tiling and shader support |
| Procedural sky, soft shadows and mist particles | Static source inspection only | Play Mode: inspect lighting, particle visibility and GPU cost |
| Route width, guardrails, terrain and roadside accuracy | NOT COMPLETE | Compare with Street View/ground imagery and higher-resolution DEM |

| Test | Status | Evidence required |
|---|---|---|
| Repository/source structure and startup wiring | Static inspection only | Source checks; not a Unity compile |
| Unity Editor compilation | NOT RUN | Unity 6000.6.12f1 Console with zero compile errors |
| Vehicle settles on the road | NOT RUN | Play Mode observation; no falling, bouncing or sinking |
| Forward/reverse and direction-change braking | NOT RUN | Play Mode observation and speed HUD |
| Steering left/right and return-to-centre | NOT RUN | Play Mode observation |
| Service brake and handbrake | NOT RUN | Play Mode observation |
| Horn press/release | NOT RUN | Audible Play Mode check |
| Headlights, camera, reset and pause/resume | NOT RUN | Play Mode observation |
| Simultaneous multi-touch controls | NOT RUN | Touch device or browser device emulation |
| WebGL build and browser test | NOT RUN | Successful WebGL build and browser session |

## Verification boundary
The code-level fixes above are committed only after static source inspection. This environment does not contain the Unity Editor or Unity WebGL build toolchain, so it cannot honestly report an Editor compile or physics test as passed. Do not mark those tests passed until run in Unity 6000.6.12f1.
