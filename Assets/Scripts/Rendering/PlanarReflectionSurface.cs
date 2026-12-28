using UnityEngine;

namespace NammaYatra.Rendering
{
    /// <summary>
    /// Optional planar reflection for authored water/puddle surfaces only.
    /// Attach to a planar mesh whose shader samples _PlanarReflectionTex.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class PlanarReflectionSurface : MonoBehaviour
    {
        [SerializeField, Range(.15f, .75f)] private float resolutionScale = .35f;
        [SerializeField] private LayerMask reflectionMask = -1;
        [SerializeField] private float clipPlaneOffset = .08f;
        private Camera reflectionCamera;
        private RenderTexture reflectionTexture;
        private static bool rendering;

        private void OnWillRenderObject()
        {
            if (rendering || !enabled || !Camera.current) return;
            Camera source = Camera.current;
            if (source.cameraType == CameraType.Reflection || source.cameraType == CameraType.Preview) return;
            EnsureCamera(source);
            Vector3 normal = transform.up.normalized;
            Vector3 position = transform.position;
            Vector4 plane = new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(normal, position) - clipPlaneOffset);
            Matrix4x4 reflection = Matrix4x4.identity;
            CalculateReflectionMatrix(ref reflection, plane);
            Vector3 oldPosition = source.transform.position;
            Vector3 reflectedPosition = reflection.MultiplyPoint(oldPosition);
            reflectionCamera.CopyFrom(source);
            reflectionCamera.transform.position = reflectedPosition;
            reflectionCamera.worldToCameraMatrix = source.worldToCameraMatrix * reflection;
            Vector4 clip = CameraSpacePlane(reflectionCamera, position, normal, 1f);
            reflectionCamera.projectionMatrix = source.CalculateObliqueMatrix(clip);
            reflectionCamera.cullingMask = reflectionMask.value;
            reflectionCamera.targetTexture = reflectionTexture;
            reflectionCamera.enabled = false;
            rendering = true;
            GL.invertCulling = true;
            reflectionCamera.Render();
            GL.invertCulling = false;
            rendering = false;
            var block = new MaterialPropertyBlock();
            Renderer renderer = GetComponent<Renderer>();
            renderer.GetPropertyBlock(block);
            block.SetTexture("_PlanarReflectionTex", reflectionTexture);
            renderer.SetPropertyBlock(block);
        }

        private void EnsureCamera(Camera source)
        {
            int width = Mathf.Max(128, Mathf.RoundToInt(source.pixelWidth * resolutionScale));
            int height = Mathf.Max(128, Mathf.RoundToInt(source.pixelHeight * resolutionScale));
            if (!reflectionTexture || reflectionTexture.width != width || reflectionTexture.height != height)
            {
                if (reflectionTexture) { reflectionTexture.Release(); DestroyImmediate(reflectionTexture); }
                reflectionTexture = new RenderTexture(width, height, 16, RenderTextureFormat.Default)
                    { name = "NammaYatra planar reflection", hideFlags = HideFlags.HideAndDontSave };
            }
            if (!reflectionCamera)
            {
                var go = new GameObject("NammaYatra planar reflection camera")
                    { hideFlags = HideFlags.HideAndDontSave };
                reflectionCamera = go.AddComponent<Camera>();
                reflectionCamera.enabled = false;
            }
        }

        private void OnDisable()
        {
            if (reflectionTexture) { reflectionTexture.Release(); DestroyImmediate(reflectionTexture); }
            if (reflectionCamera) DestroyImmediate(reflectionCamera.gameObject);
        }

        private static Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float side)
        {
            Vector3 offset = pos + normal * .08f * side;
            Vector3 cameraPos = cam.worldToCameraMatrix.MultiplyPoint(offset);
            Vector3 cameraNormal = cam.worldToCameraMatrix.MultiplyVector(normal) * side;
            return new Vector4(cameraNormal.x, cameraNormal.y, cameraNormal.z, -Vector3.Dot(cameraPos, cameraNormal));
        }

        private static void CalculateReflectionMatrix(ref Matrix4x4 m, Vector4 p)
        {
            m.m00=1-2*p.x*p.x; m.m01=-2*p.x*p.y; m.m02=-2*p.x*p.z; m.m03=-2*p.w*p.x;
            m.m10=-2*p.y*p.x; m.m11=1-2*p.y*p.y; m.m12=-2*p.y*p.z; m.m13=-2*p.w*p.y;
            m.m20=-2*p.z*p.x; m.m21=-2*p.z*p.y; m.m22=1-2*p.z*p.z; m.m23=-2*p.w*p.z;
            m.m30=0; m.m31=0; m.m32=0; m.m33=1;
        }
    }
}
