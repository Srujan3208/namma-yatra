using UnityEngine;

namespace NammaYatra.World
{
    /// <summary>Tyre spray, drifting mist, rain and forest sound, and a reflection probe that follows the vehicle.</summary>
    public sealed class Atmosphere : MonoBehaviour
    {
        private Transform vehicle, mistRoot;
        private Rigidbody body;
        private ParticleSystem[] spray;
        private ReflectionProbe probe;
        private float nextProbe;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => new GameObject("Atmosphere").AddComponent<Atmosphere>();

        private static ParticleSystem Emitter(Transform parent, Vector3 at, float size, float life, float alpha)
        {
            var go = new GameObject("Particles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startSize = size; main.startLifetime = life; main.startSpeed = .6f;
            main.startColor = new Color(.82f, .88f, .9f, alpha);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .25f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var soft = new Texture2D(64, 64);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                    soft.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(1f, 0f, Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 32f)));
            soft.Apply();
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = soft };
            return ps;
        }

        // Filtered noise for rain; short rising chirps for birds.
        private void Sound(string name, bool birds, float volume)
        {
            const int rate = 22050, seconds = 6;
            var data = new float[rate * seconds];
            var random = new System.Random(birds ? 4 : 8);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                if (!birds) { low += ((float)random.NextDouble() * 2f - 1f - low) * .35f; data[i] = low; continue; }
                float t = i / (float)rate % 1.7f;
                if (t < .12f) data[i] = Mathf.Sin(2f * Mathf.PI * (2400f + 5200f * t) * t) * Mathf.Sin(Mathf.PI * t / .12f);
            }
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            var source = gameObject.AddComponent<AudioSource>();
            source.clip = clip; source.loop = true; source.volume = volume; source.Play();
        }

        private void Start()
        {
            Sound("Rain", false, .22f);
            Sound("Forest", true, .06f);
        }

        private void Update()
        {
            if (!vehicle)
            {
                var input = FindFirstObjectByType<NammaYatra.Vehicle.RickshawInput>();
                if (!input) return;
                vehicle = input.transform;
                body = input.GetComponent<Rigidbody>();
                spray = new[] { Emitter(vehicle, new Vector3(-.6f, .1f, -.95f), .3f, .5f, .35f), Emitter(vehicle, new Vector3(.6f, .1f, -.95f), .3f, .5f, .35f) };
                mistRoot = new GameObject("Drifting mist").transform;
                var mist = Emitter(mistRoot, Vector3.zero, 14f, 12f, .1f);
                var shape = mist.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(20f, 3f, 70f);
                var emission = mist.emission; emission.rateOverTime = 4f;
                probe = new GameObject("Road reflection probe").AddComponent<ReflectionProbe>();
                probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
                probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.IndividualFaces;
                probe.size = new Vector3(60f, 30f, 60f);
                probe.resolution = 128;
            }
            float speed = body ? body.linearVelocity.magnitude : 0f;
            foreach (var p in spray) { var e = p.emission; e.rateOverTime = speed > 2f ? speed * 7f : 0f; }
            mistRoot.position = vehicle.position + vehicle.forward * 40f + vehicle.right * 22f - Vector3.up * 5f;
            if (Time.time < nextProbe) return;
            nextProbe = Time.time + 1f;
            probe.transform.position = vehicle.position + Vector3.up * 2f;
            probe.RenderProbe();
        }
    }
}
