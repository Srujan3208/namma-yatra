# Namma Yatra — 12 Principles of Animation Audit

Audit basis: source-code inspection of the Unity project on `unity6/crazygames-complete`.
This is an implementation audit, not a claim that the shipped game has passed a human visual review.
The 12 principles originated in character animation; a driving simulator should apply them selectively
to vehicle response, character motion, camera, traffic and environmental motion. Do not deform rigid
vehicle bodies just to force squash-and-stretch.

| # | Principle | Existing gap / evidence | Correction or acceptance rule | Status |
|---|---|---|---|---|
| 1 | Squash and Stretch | Rigid rickshaw body and procedural pedestrians; no broad deformation rig. | Preserve vehicle rigidity. Convey suspension compression, tyre deformation only if a suitable rig/mesh is supplied; do not fake it by scaling the whole vehicle. | Partial; visual rig work remains |
| 2 | Anticipation | Pedestrians could start crossing without a preparatory beat. | Added a short pre-crossing settle before crossing begins. | Implemented in pedestrian state machine |
| 3 | Staging | Camera framing and HUD establish the driving view, but final composition must be judged in-browser. | Keep road horizon, vehicle silhouette, route hazards and UI readable; avoid UI covering the road. | Source present; visual QA required |
| 4 | Straight Ahead / Pose to Pose | Runtime motion is procedural rather than authored animation clips. | Keep deterministic route states and gait phases; reserve authored pose animation for future character rigs. | Partial |
| 5 | Follow Through / Overlapping Action | Vehicle suspension physics exists; mirrors/body accessories are mostly rigid. | Let soft visual details lag only where a real pivot/rig exists; do not add fake oscillation to rigid parts. | Partial; accessory rig needed |
| 6 | Slow In / Slow Out | Rickshaw controls and traffic speed changes were too immediate; pedestrians had constant gait even when idle. | Added filtered throttle/steering, traffic acceleration/braking response, eased pedestrian approach/crossing and gait blending. | Implemented in code; tune in play test |
| 7 | Arcs | Pedestrian heading used direct interpolation and traffic did not animate wheels. | Exponential heading interpolation; traffic wheels now roll from travelled distance and front wheels steer with route curvature. | Implemented in code |
| 8 | Secondary Action | Weather, rain and leaves exist; pedestrian gait did not reflect motion state. | Gait now follows locomotion and settles while stopped; rain/leaf effects remain supporting actions. | Implemented in code |
| 9 | Timing | Traffic used instantaneous desired speed; gait ran at one fixed frequency. | Added speed response and gait rate coupled to movement. | Implemented in code |
| 10 | Exaggeration | Realistic simulator must avoid cartoon-like overstatement. | Keep motion subtle; use readable but restrained camera lean, lighting and environmental response. | Design constraint; visual QA required |
| 11 | Solid Drawing | Procedural meshes are block-built approximations; automated tests prove geometry exists, not that proportions/materials look authentic. | Require silhouette/proportion/material review against real Indian auto, regional traffic and Western Ghats references. | Not proven by source tests |
| 12 | Appeal | Procedural detail and regional route assets exist, but artistic coherence cannot be established from code alone. | Require consistent art direction, readable silhouettes, believable color/material hierarchy and polished menu/gameplay transitions. | Not proven by source tests |

## Root-cause fixes in this audit

- Pedestrian route stride contained `Random.value < .5f ? 1 : 1`, so both branches selected the same stride.
  It now selects a deliberate one- or two-sample stride.
- Pedestrian gait previously cycled continuously even during pauses and while the character was outside the active simulation radius.
  Gait amplitude now blends with actual movement and settles to an idle pose.
- Pedestrian crossing now has a brief anticipation beat and eased progress.
- Traffic's `wheelDistance` was accumulated but never used. Traffic wheels now animate from distance travelled,
  and front wheel steering responds to route curvature.
- Traffic speed now accelerates/decelerates instead of snapping immediately to the desired speed.
- Rickshaw throttle and steering now use fixed-step response filtering; service brakes remain immediate.

## Not claimed as complete

Principles 1, 3, 4, 5, 10, 11 and 12 still require visual/art/rig review or deliberate adaptation.
This source audit cannot certify realism, vehicle model accuracy, animation quality, WebGL performance or
browser playability. Those require a real browser run of the published WebGL build and human inspection.
