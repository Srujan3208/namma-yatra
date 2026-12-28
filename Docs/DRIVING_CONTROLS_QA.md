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

## Verification boundary
Static source and repository wiring can be inspected here. A real Unity Play Mode physics test and WebGL browser test require the Unity Editor/WebGL toolchain; do not mark those tests passed until run there.
