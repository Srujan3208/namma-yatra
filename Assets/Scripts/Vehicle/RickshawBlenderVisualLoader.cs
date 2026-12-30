using UnityEngine;

namespace NammaYatra.Vehicle
{
    /// <summary>
    /// Loads the authored Blender body shell while leaving the Unity WheelCollider rig
    /// and animated wheel assemblies in control of the vehicle.
    /// </summary>
    public static class RickshawBlenderVisualLoader
    {
        private static readonly string[] ReplacedPrototypeParts =
        {
            "Lower chassis", "Rear cabin wall", "Left cabin side", "Right cabin side",
            "Left windscreen pillar", "Right windscreen pillar", "Roof",
            "Front windscreen", "Front dashboard", "Driver seat", "Rear passenger bench",
            "Left yellow cabin waist stripe", "Right yellow cabin waist stripe",
            "Rear yellow cabin waist stripe", "Front yellow fascia"
        };

        public static bool Apply(Transform vehicleRoot)
        {
            if (!vehicleRoot) return false;
            GameObject model = Resources.Load<GameObject>("Generated/Blender/NammaYatra_Rickshaw_Body");
            if (!model)
            {
                Debug.LogWarning("[Namma Yatra Blender] OBJ model not found at Resources/Generated/Blender/NammaYatra_Rickshaw_Body. Confirm the OBJ is imported under Assets/Resources; procedural fallback remains active.");
                return false;
            }

            // Instantiate and validate the imported mesh before hiding any fallback geometry.
            // If the OBJ importer returns an empty or mis-scaled model, the procedural body
            // must remain visible rather than leaving the vehicle with missing body panels.
            GameObject instance = Object.Instantiate(model, vehicleRoot, false);
            instance.name = "Blender production rickshaw body shell";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;

            MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>(true);
            MeshFilter[] meshes = instance.GetComponentsInChildren<MeshFilter>(true);
            if (meshes.Length == 0 || renderers.Length == 0)
            {
                Object.Destroy(instance);
                Debug.LogError("[Namma Yatra Blender] Imported OBJ contains no renderable mesh; procedural body remains visible.");
                return false;
            }

            Bounds combined = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) combined.Encapsulate(renderers[i].bounds);
            Vector3 size = combined.size;
            if (size.x < .5f || size.x > 3.8f || size.y < .5f || size.y > 3.5f ||
                size.z < .5f || size.z > 4.5f)
            {
                Object.Destroy(instance);
                Debug.LogError("[Namma Yatra Blender] Imported OBJ dimensions are outside the expected rickshaw envelope (including mirrors): " + size);
                return false;
            }

            foreach (string partName in ReplacedPrototypeParts)
            {
                Transform part = vehicleRoot.Find(partName);
                if (!part) continue;
                foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
                    renderer.enabled = false;
            }

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
                renderer.gameObject.layer = vehicleRoot.gameObject.layer;
            }

            Debug.Log("[Namma Yatra Blender] Integrated OBJ body shell. Meshes: " + meshes.Length +
                "; renderers: " + renderers.Length + "; imported bounds: " + size +
                ". Unity WheelCollider rig remains authoritative.");
            return true;
        }
    }
}