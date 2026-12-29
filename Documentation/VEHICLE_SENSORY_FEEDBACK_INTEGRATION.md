# Vehicle sensory feedback integration

`VehicleSensoryFeedback` is an optional presentation layer for a physically simulated vehicle. It reads Rigidbody velocity, WheelCollider ground contact and collision impulses. It does not fake suspension travel or replace the vehicle's spring/damper setup.

## Unity scene wiring

1. Add the component to the auto-rickshaw root that owns the vehicle Rigidbody.
2. Assign the vehicle Rigidbody explicitly.
3. Assign every real WheelCollider (front and both rear wheels) to Wheels. Do not assign visual wheel meshes.
4. Assign the active gameplay camera. If the camera rig has a dedicated rest-pose transform, assign it to Camera Rest Pose.
5. Optionally assign a looping wind AudioSource and short impact AudioSource/clips.
6. Keep the camera follow rig's own collision avoidance and damping. Do not parent the camera under a rotating wheel/suspension component.
7. Tune the speed/FOV and feedback fields against measured gameplay telemetry. The defaults are presentation starting points, not measured vehicle specifications.

## Intended player sensation

- Speed: FOV increases gradually with speed, capped by Maximum FOV Increase; a wind layer can rise with speed.
- Uneven road: WheelCollider compression contributes a small camera displacement/tilt. Actual chassis movement must come from suspension spring/damper and tyre contact.
- Hazard impact: collision impulse above Impact Threshold produces a brief camera response and optional impact sound.
- Braking/acceleration: longitudinal acceleration contributes restrained camera pitch; lateral acceleration contributes restrained roll.

## Important limitations

- The component must be wired into the actual vehicle prefab/scene before it has any effect. It is not automatically injected into an unknown vehicle rig.
- Camera feedback is visual, not physical haptics. Browser vibration support is inconsistent; do not promise phone vibration in the CrazyGames WebGL build.
- The component does not implement tyre friction, suspension forces, anti-roll behaviour, chassis load transfer, damage or vehicle stability. Those belong in the vehicle physics controller and must be calibrated/tested separately.
- The wheel compression estimate is a visual signal only; inspect and tune it against the specific WheelCollider geometry.
- Verify on desktop and real mobile browsers. Do not enable strong shake that hides hazards, markings or HUD text.

## Verification checklist

- [ ] No camera drift while stationary on level ground.
- [ ] FOV returns smoothly to base when slowing down.
- [ ] Suspension feedback follows wheel compression over a controlled bump.
- [ ] A controlled collision produces one restrained impact response.
- [ ] Camera does not clip through road/guardrails.
- [ ] HUD remains legible at maximum speed.
- [ ] 30/60 FPS and low-tier devices remain comfortable.
