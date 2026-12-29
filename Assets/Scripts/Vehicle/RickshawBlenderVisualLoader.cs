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
            "Front windscreen", "Front dashboard", "Driver seat", "Rear passenger bench"
        };

        public static bool Apply(Transform vehicleRoot)
        {
            if (!vehicleRoot) return false;
            GameObject model = Resources.Load<GameObject>("Generated/Blender/NammaYatra_Rickshaw_Body");
            if (!model)
            {
                Debug.LogWarning("[Namma Yatra Blender] Production rickshaw FBX is not in Resources yet; procedural fallback remains active.");
                return false;
            }

            foreach (string partName in ReplacedPrototypeParts)
            {
                Transform part = vehicleRoot.Find(partName);
                if (!part) continue;
                foreach (Renderer renderer in part.GetComponentsInChildren<Renderer>(true))
                    renderer.enabled = false;
            }

            GameObject instance = Object.Instantiate(model, vehicleRoot, false);
            instance.name = "Blender production rickshaw body shell";
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            Debug.Log("[Namma Yatra Blender] Loaded detailed black-and-yellow Blender rickshaw body; Unity wheel physics remains authoritative.");
            return true;
        }
    }
}