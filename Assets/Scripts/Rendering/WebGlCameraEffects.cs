using UnityEngine;
using UnityEngine.Rendering;

namespace NammaYatra.Rendering
{
    /// <summary>Lightweight WebGL camera grade tuned for clear natural daylight, not a dark cinematic filter.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class WebGlCameraEffects : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float motionBlur = .12f;
        [SerializeField, Range(0f, 1f)] private float ambientOcclusion = 0f;
        [SerializeField, Range(.5f, 2f)] private float exposure = 1.85f;
        [SerializeField, Range(.5f, 1.5f)] private float contrast = .94f;
        [SerializeField, Range(0f, 1.5f)] private float saturation = 1.14f;
        [SerializeField, Range(-.2f, .2f)] private float warmShift = .008f;

        private Material material;
        private Camera attachedCamera;
        private Vector3 previousPosition;
        private Quaternion previousRotation;
        private bool hasPreviousPose;

        private void OnEnable()
        {
            attachedCamera = GetComponent<Camera>();
            attachedCamera.depthTextureMode |= DepthTextureMode.Depth;
            previousPosition = attachedCamera.transform.position;
            previousRotation = attachedCamera.transform.rotation;
            hasPreviousPose = false;
            Shader shader = Resources.Load<Shader>("Shaders/WebGLGradeMotion");
            if (!shader) shader = Shader.Find("Hidden/NammaYatra/WebGLGradeMotion");
            if (shader && shader.isSupported)
                material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLES2)
                motionBlur = 0f;
        }

        public void SetMotionBlur(float amount) => motionBlur = Mathf.Clamp01(amount);
        public void SetAmbientOcclusion(float amount) => ambientOcclusion = 0f;

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!material || !source || !destination)
            {
                Graphics.Blit(source, destination);
                return;
            }

            Vector2 motion = Vector2.zero;
            if (hasPreviousPose)
            {
                Vector3 previousAim = previousPosition + previousRotation * Vector3.forward * 24f;
                Vector3 currentAim = attachedCamera.transform.position + attachedCamera.transform.forward * 24f;
                Vector3 previousViewport = attachedCamera.WorldToViewportPoint(previousAim);
                Vector3 currentViewport = attachedCamera.WorldToViewportPoint(currentAim);
                motion = Vector2.ClampMagnitude(new Vector2(previousViewport.x-currentViewport.x,
                    previousViewport.y-currentViewport.y), .045f);
            }

            material.SetVector("_MotionVector", motion);
            material.SetFloat("_MotionAmount", motionBlur);
            material.SetFloat("_AOIntensity", 0f);
            material.SetFloat("_Exposure", exposure);
            material.SetFloat("_Contrast", contrast);
            material.SetFloat("_Saturation", saturation);
            material.SetFloat("_WarmShift", warmShift);
            Graphics.Blit(source, destination, material);
            previousPosition = attachedCamera.transform.position;
            previousRotation = attachedCamera.transform.rotation;
            hasPreviousPose = true;
        }

        private void OnDisable()
        {
            if (material) Destroy(material);
            material = null;
            hasPreviousPose = false;
        }
    }
}