# Unity setup and first playable vehicle slice

## Project baseline
- Unity 6 LTS, 3D (Built-in or URP) project.
- Add this repository's `Assets` and `Packages/manifest.json` to the project.
- The scripts use Unity 6 Rigidbody `linearVelocity`. They have not yet been compiled in the Unity Editor.

## Auto-rickshaw prefab
1. Create the vehicle root with a Rigidbody and a non-trigger body collider.
2. Add three WheelColliders: one steerable front wheel and two rear wheels. Position each WheelCollider at the real wheel centre and tune radius/suspension to the selected vehicle reference.
3. Add `AutoRickshawController` and assign the three colliders and three wheel mesh transforms.
4. Start with a conservative Rigidbody mass (roughly 650–800 kg including payload), low centre of mass, and restrained suspension. Tune against a real vehicle reference; these are not final validated values.
5. Add `KeyboardDriveInput` for desktop testing. It reads Unity's legacy Horizontal/Vertical axes and Space brake; set Active Input Handling to Input Manager (Old) or Both if using this adapter.
6. For touch UI, add `DriveTouchInput` to the vehicle. Add `DriveTouchButton` separately to each UI button, assign the shared input, and choose its control action.

## Camera
- Add `VehicleFollowCamera` to the chase camera and assign the vehicle Rigidbody.
- Set its local offset to suit the actual vehicle dimensions.
- For cockpit view, place a separate camera at the driver's eye position and use `CameraModeSwitcher` to switch cameras.

## Road data (important)
`GeoJsonRoadBuilder` creates a road ribbon from an actual GeoJSON FeatureCollection containing a LineString. It does not create a route from guessed coordinates.
- Supply coordinates as `[longitude, latitude, elevationMetres]` in WGS84. The third value must be real elevation data; 2D input creates a flat road.
- Set originLongitude and originLatitude to a point close to the route.
- Elevation must use the same vertical datum as the terrain data.
- The builder uses a local equirectangular conversion for this compact regional route, not global-scale mapping.
- Check source geometry, coordinate order, elevation datum, road width and mesh orientation before accepting the result. OSM geometry needs ODbL attribution and compliance; see REAL_WORLD_ROUTE.md.
- Export the connected route as one LineString. Do not add invented hairpin coordinates, road edges, buildings or bridges; the source trace and terrain data are still required.

## Verification status
C# source is committed, but no Unity Editor compile, physics playtest, GIS import, scene authoring, or WebGL build has been run. This is a code foundation, not a finished game.
