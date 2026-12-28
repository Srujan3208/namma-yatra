# Vehicle engineering and traffic specification

## Scope and fidelity target

Namma Yatra uses a representative modern Indian passenger auto-rickshaw as its player vehicle. It is not represented as a verified Bajaj, Piaggio, TVS or other exact OEM model. The project has not yet selected a model year, engine variant, homologation sheet or measured reference vehicle. Therefore the current geometry and physics values are **simulation design targets**, not claimed factory specifications. If an exact model is selected later, replace these targets with its published service manual, dimensional drawing and measured reference photos.

The objective is to make every visible assembly legible and mechanically plausible, and to make the major systems work in the simulation rather than adding disconnected decoration.

## Player rickshaw assemblies

### Tyres and wheels
- Three independently animated WheelCollider contact points: one steerable front wheel and two driven rear wheels.
- Rounded pneumatic tyre casing, sidewalls, raised tread blocks, alloy rim, hub, lug details and brake drum/disc visual.
- Wheel meshes follow WheelCollider world pose so steering, suspension travel and rotation are visible.
- Tyre friction is represented with separate longitudinal and lateral WheelCollider friction curves. These are tuning curves, not measured tyre test data.
- The current tread pattern is procedural visual geometry; it is not a tyre manufacturer's exact tread mould.

### Suspension, steering and chassis
- Front steering stem and fork legs are visible and move with the steerable wheel assembly.
- Rear axle arms and left/right shock absorber assemblies are modelled as visible components.
- WheelCollider spring/damper, suspension travel and sprung mass provide the physical suspension response.
- Chassis, floor, body shell, cabin pillars, roof, side window frames, bumper bars, side steps and passenger grab handles are separate inspectable parts.
- Rigidbody centre of mass is lowered to represent the low-mounted engine/chassis mass. Stability assistance remains a game-physics aid and is not a claim about a real vehicle's electronic stability system.

### Engine and driveline
- Visible air-cooled single-cylinder engine block with cooling fins, clutch/transmission casing, rear axle housing, exhaust header and silencer.
- Rear-wheel drive is simulated through two rear WheelColliders. The present prototype distributes drive torque evenly; it does not yet model a detailed mechanical differential, clutch friction plates, gear synchronizers, engine combustion cycle or thermal behaviour.
- The exhaust, engine and transmission visuals are separate parts, but do not yet produce physically simulated vibration, heat or exhaust gas.

### Cabin and controls
- Driver and passenger seating, footwell, instrument cluster, gear selector, handbrake lever, handlebar/grips, mirrors and windscreen framing.
- Headlamps and horn are functional. Brake/indicator lamp visual assemblies are present; complete electrical circuit behaviour and flashing turn-signal controls remain future implementation work.

## Surrounding traffic

The runtime traffic director builds representative passenger cars, motorcycles, goods trucks and buses along the imported route centreline. Vehicles:
- follow the route in both directions;
- use left-hand traffic lane offsets;
- have individual body dimensions and visible lamps/windows/wheels;
- vary their target speed;
- sense a nearby vehicle/player ahead and reduce speed to avoid closing too quickly;
- show brake-light state when slowing.

Traffic vehicle types are generic silhouettes, not exact local fleet makes or verified KSRTC/brand liveries. The route extract does not contain traffic-count or turning-movement observations, so vehicle count, spawn positions and speeds are game-design values. The first implementation uses lightweight kinematic actors to keep browser performance manageable; it is not yet a full multi-body traffic physics simulation. Junction priority, overtaking, bus stops, pedestrian crossings, horn etiquette and complex intersection negotiation need dedicated later passes.

## Verification required

The GitHub source changes are not proof of a working Unity runtime. Verify in Unity Editor:
1. Tyres rotate and steer with WheelCollider poses; raised tread does not visibly clip the tyre casing.
2. Front fork and rear shock assemblies remain aligned through full suspension travel.
3. Chassis, cabin and passenger geometry have no unintended overlap or missing collision.
4. Brake and reverse behaviour are stable; the rickshaw can traverse the route without artificial upright torque masking a bad centre of mass.
5. Traffic remains on the correct left-hand side, does not spawn inside the player, brakes for obstacles and does not become stuck at route ends.
6. Profile performance with the target WebGL browser/device; adjust traffic count, material instances and mesh detail based on measurements.

No claim of OEM accuracy, road-safety certification, complete traffic AI or runtime validation should be made until the corresponding reference data and Unity tests exist.
