using UnityEngine;

namespace NammaYatra.Rendering
{
    /// <summary>Effects 5-7 and 9-12, attached to the gameplay camera.</summary>
    public sealed class TwelveEffects : MonoBehaviour
    {
        /// <summary>How many of the twelve effects are on; F key or the FX button steps through.</summary>
        public static int Level = 8;
        private static TwelveEffects active;
        private GameObject wetRoad;
        private const int MirrorLayer = 4;
        private Camera cam, mirror;
        private Material post;
        private RenderTexture reflection;
        private Matrix4x4 previous;
        private Light sun;
        private Transform rain, vehicle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => new GameObject("Effects spawner").AddComponent<Spawner>();

        private sealed class Spawner : MonoBehaviour
        {
            private void Update()
            {
                var rig = FindFirstObjectByType<NammaYatra.Vehicle.RickshawInput>();
                if (!rig || !Camera.main) return;
                Camera.main.gameObject.AddComponent<TwelveEffects>().vehicle = rig.transform;
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            cam = GetComponent<Camera>();
            cam.allowHDR = true;
            cam.depthTextureMode |= DepthTextureMode.Depth;
            var old = GetComponent<WebGlCameraEffects>();
            if (old) old.enabled = false;
            var shader = Resources.Load<Shader>("Shaders/TwelvePost");
            if (shader && shader.isSupported) post = new Material(shader);
            previous = cam.projectionMatrix * cam.worldToCameraMatrix;
            Sky(); Shadows(); Rain(); Mirror();
            active = this;
            Apply();
        }

        public static void Step()
        {
            Level = (Level + 1) % 13;
            if (active) active.Apply();
        }

        private void Apply()
        {
            ProceduralSurface.ShowLevel(Level);
            cam.clearFlags = Level >= 5 ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            if (sun) sun.shadows = Level >= 6 ? LightShadows.Soft : LightShadows.Hard;
            if (wetRoad) wetRoad.SetActive(Level >= 7);
            if (rain) rain.gameObject.SetActive(Level >= 9);
            Shader.SetGlobalFloat("_Scatter", Level >= 8 ? 1f : 0f);
        }

        private void Sky() // 5: HDR panorama already in the project
        {
            var hdri = Resources.Load<Texture>("Rendering/rainforest_trail_1k");
            var shader = Shader.Find("Skybox/Panoramic");
            if (!hdri || !shader) return;
            var sky = new Material(shader);
            sky.SetTexture("_MainTex", hdri);
            sky.SetFloat("_Exposure", .58f);
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            DynamicGI.UpdateEnvironment();
            cam.clearFlags = CameraClearFlags.Skybox;
        }

        private void Shadows() // 6
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 65f;
            QualitySettings.shadowCascades = 4;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; l.shadows = LightShadows.Soft; l.shadowStrength = .62f; }
        }

        private void Rain() // 9
        {
            var go = new GameObject("Monsoon rain");
            rain = go.transform;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 1.1f; main.startSpeed = 0f; main.startSize = .025f; main.maxParticles = 2500;
            main.startColor = new Color(.8f, .87f, .95f, .45f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission; emission.rateOverTime = 1800f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(30f, 1f, 30f);
            var velocity = ps.velocityOverLifetime; velocity.enabled = true; velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = 0f; velocity.y = -13f; velocity.z = 0f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = .04f;
            r.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
        }

        private void Mirror() // 7: wet overlay on the road plus a mirrored camera
        {
            var road = GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
            var shader = Resources.Load<Shader>("Shaders/WetReflection");
            if (!road || !shader) return;
            var wet = new GameObject("Wet road reflection", typeof(MeshFilter), typeof(MeshRenderer)) { layer = MirrorLayer };
            wetRoad = wet;
            wet.transform.SetParent(road.transform, false);
            wet.GetComponent<MeshFilter>().sharedMesh = road.GetComponent<MeshFilter>().sharedMesh;
            wet.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader);
            reflection = new RenderTexture(Screen.width / 2, Screen.height / 2, 16);
            mirror = new GameObject("Mirror camera").AddComponent<Camera>();
            mirror.enabled = false;
            Shader.SetGlobalTexture("_Mirror", reflection);
        }

        private void LateUpdate()
        {
            if (Input.GetKeyDown(KeyCode.F)) Step();
            if (rain) rain.position = transform.position + transform.forward * 10f + Vector3.up * 10f;
        }

        private void OnPreCull()
        {
            if (!mirror || !vehicle || Level < 7) return;
            // The road slopes, so the mirror plane follows its height under the vehicle.
            float height = vehicle.position.y;
            Matrix4x4 flip = Matrix4x4.identity;
            flip.m11 = -1f; flip.m13 = 2f * height;
            mirror.CopyFrom(cam);
            mirror.enabled = false;
            mirror.targetTexture = reflection;
            mirror.cullingMask = cam.cullingMask & ~(1 << MirrorLayer);
            mirror.worldToCameraMatrix = cam.worldToCameraMatrix * flip;
            var view = mirror.worldToCameraMatrix;
            Vector3 normal = view.MultiplyVector(Vector3.up).normalized;
            Vector3 point = view.MultiplyPoint(new Vector3(0f, height + .03f, 0f));
            mirror.projectionMatrix = cam.CalculateObliqueMatrix(new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal)));
            GL.invertCulling = true;
            mirror.Render();
            GL.invertCulling = false;
        }

        private void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (!post) { Graphics.Blit(source, destination); return; }
            Vector3 s = sun ? cam.WorldToViewportPoint(transform.position - sun.transform.forward * 1000f) : Vector3.zero;
            post.SetVector("_Fx", new Vector4(Level >= 4 ? 1f : 0f, Level >= 10 ? 1f : 0f, Level >= 11 ? 1f : 0f, Level >= 12 ? 1f : 0f));
            post.SetVector("_Sun", new Vector4(s.x, s.y, s.z > 0f ? 1f : 0f, 0f));
            post.SetMatrix("_InvProj", cam.projectionMatrix.inverse);
            post.SetMatrix("_CamToWorld", cam.cameraToWorldMatrix);
            post.SetMatrix("_PrevVP", previous);
            Graphics.Blit(source, destination, post);
            previous = cam.projectionMatrix * cam.worldToCameraMatrix;
        }
    }
}
