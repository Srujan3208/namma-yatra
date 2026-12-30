# How this game is built

1. Reference first: match camera height, lens and framing to the reference picture, then compare renders side by side.
2. Real dimensions: model in metres. Silhouette first, then panels, then small parts (lamps, mirrors, lettering).
3. Blender scripts are the source of truth: `Blender/build_vehicles.py` regenerates the vehicle OBJ files.
4. Materials: base colour, roughness, normal and occlusion per surface; restore gloss after OBJ import.
5. One slice at a time: finish 1 km of the ghat, then repeat along the OSM route.
6. Budgets: the rickshaw is detailed; distant objects need lower-detail versions (LOD) before the route grows.
7. Every change is checked in Unity (6000.6) with a screenshot and frame rate.
