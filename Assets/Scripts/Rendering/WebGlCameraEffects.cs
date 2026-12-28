using UnityEngine;
using UnityEngine.Rendering;

namespace NammaYatra.Rendering
{
    /// <summary>Built-in pipeline camera grade and subtle history blur, with safe shader fallback.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class WebGlCameraEffects : MonoBehaviour
    {
        [SerializeField, Range(0f, 0.25f)] private float motionBlur = .055f;
        [SerializeField, Range(.5f, 1.5f)] private float exposure = 1.02f;
        [SerializeField, Range(.5f, 1.5f)] private float contrast = 1.06f;
        [SerializeField, Range(0f, 1.5f)] private float saturation = .92f;
        [SerializeField, Range(-.2f, .2f)] private float warmShift = .025f;
        private Material material;
        private RenderTexture history;
        private RenderTexture frame;
        private bool hasHistory;
        private Camera attachedCamera;

        private void OnEnable()
        {
            attachedCamera = GetComponent<Camera>();
            Shader shader = Resources.Load<Shader>("Shaders/WebGLGradeMotion");
            if (!shader) shader = Shader.Find("Hidden/NammaYatra/WebGLGradeMotion");
            if (shader && shader.isSupported) material = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLES2)
                motionBlur = 0f;
        }

        public void SetMotionBlur(float amount) => motionBlur = Mathf.Clamp(amount,0f,.25f);

        private void OnDisable() => Release();

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!material || !source || !destination)
            {
                Graphics.Blit(source, destination);
                return;
            }
            EnsureBuffers(source);
            material.SetFloat("_Exposure", exposure);
            material.SetFloat("_Contrast", contrast);
            material.SetFloat("_Saturation", saturation);
            material.SetFloat("_WarmShift", warmShift);
            material.SetFloat("_MotionAmount", hasHistory ? motionBlur : 0f);
            material.SetTexture("_HistoryTex", history);
            Graphics.Blit(source, frame, material);
            Graphics.Blit(frame, history);
            Graphics.Blit(frame, destination);
            hasHistory = true;
        }

        private void EnsureBuffers(RenderTexture source)
        {
            if (frame && history && frame.width == source.width && frame.height == source.height) return;
            ReleaseBuffers();
            frame = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.Default)
                { name = "NammaYatra grade frame", filterMode = FilterMode.Bilinear };
            history = new RenderTexture(source.width, source.height, 0, RenderTextureFormat.Default)
                { name = "NammaYatra motion history", filterMode = FilterMode.Bilinear };
            frame.Create(); history.Create(); hasHistory = false;
        }

        private void ReleaseBuffers()
        {
            if (frame) { frame.Release(); Destroy(frame); frame = null; }
            if (history) { history.Release(); Destroy(history); history = null; }
            hasHistory = false;
        }

        private void Release()
        {
            ReleaseBuffers();
            if (material) Destroy(material);
            material = null;
        }
    }
}
