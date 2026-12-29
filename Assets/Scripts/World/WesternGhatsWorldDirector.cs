using System.Collections;
using UnityEngine;

namespace NammaYatra.World
{
    /// <summary>Living Western Ghats world: dynamic weather, wind, rain, wet-road response and ambient wildlife.</summary>
    public sealed class WesternGhatsWorldDirector : MonoBehaviour
    {
        [SerializeField] private float weatherCycleSeconds = 420f;
        [SerializeField] private float windStrength = 1.8f;
        private ParticleSystem rain;
        private ParticleSystem leafDrift;
        private Light sun;
        private float cycle;
        private float weatherBlend;
        private float targetRain;
        private Transform player;

        public static float SurfaceWetness { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntimeState() => SurfaceWetness = 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!FindFirstObjectByType<WesternGhatsWorldDirector>())
                new GameObject("Namma Yatra - Western Ghats living world").AddComponent<WesternGhatsWorldDirector>();
        }

        private IEnumerator Start()
        {
            float timeout = 30f;
            GameObject p = null;
            while (timeout > 0f && !p)
            {
                p = GameObject.Find("Indian Auto Rickshaw - physics prototype");
                if (!p)
                {
                    timeout -= Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            if (p) player = p.transform;
            else Debug.LogWarning("[Namma Yatra Weather] Player not found; weather volume remains at world origin.");
            sun = GameObject.Find("Prototype daylight")?.GetComponent<Light>();
            if (!sun) sun = FindFirstObjectByType<Light>();
            CreateRain();
            CreateLeafDrift();
            SetWeather(WeatherState.HumidCloud);
        }

        private enum WeatherState { HumidCloud, GhatDrizzle, MonsoonRain, Clearing }

        private void Update()
        {
            cycle += Time.deltaTime;
            if (cycle >= weatherCycleSeconds)
            {
                cycle = 0f;
                SetWeather((WeatherState)Random.Range(0, 4));
            }
            weatherBlend = Mathf.MoveTowards(weatherBlend, targetRain, Time.deltaTime * .055f);
            SurfaceWetness = Mathf.Clamp01(weatherBlend);
            if (rain)
            {
                var emission = rain.emission;
                emission.rateOverTime = Mathf.Lerp(0f, 850f, weatherBlend);
                var main = rain.main;
                main.startSpeed = Mathf.Lerp(7f, 15f, weatherBlend);
                main.startSize = Mathf.Lerp(.025f, .055f, weatherBlend);
                rain.transform.position = (player ? player.position : Vector3.zero) + Vector3.up * 11f;
            }
            // Weather may cool the sunlight and increase atmospheric haze, but it must not
            // lower the scene's key light below the daylight readability floor. Always bind
            // to the named gameplay sun rather than caching an arbitrary auxiliary light.
            Light canonicalSun = GameObject.Find("Prototype daylight")?.GetComponent<Light>();
            if (canonicalSun) sun = canonicalSun;
            if (sun)
            {
                sun.enabled = true;
                sun.type = LightType.Directional;
                sun.intensity = Mathf.Max(2.2f, Mathf.Lerp(2.35f, 2.2f, weatherBlend));
                sun.color = Color.Lerp(new Color(1f,.96f,.86f), new Color(.82f,.88f,.96f), weatherBlend);
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = .28f;
            }
            RenderSettings.fogDensity = Mathf.Lerp(.0012f, .0045f, weatherBlend);
            RenderSettings.fogColor = Color.Lerp(new Color(.57f,.65f,.63f), new Color(.43f,.51f,.57f), weatherBlend);
            if (leafDrift)
            {
                var velocity = leafDrift.velocityOverLifetime;
                velocity.x = new ParticleSystem.MinMaxCurve(-windStrength, windStrength);
            }
        }

        private void SetWeather(WeatherState state)
        {
            switch (state)
            {
                case WeatherState.HumidCloud: targetRain = .08f; break;
                case WeatherState.GhatDrizzle: targetRain = .32f; break;
                case WeatherState.MonsoonRain: targetRain = .92f; break;
                default: targetRain = .02f; break;
            }
            Debug.Log("[Namma Yatra Weather] " + state + " transition started.");
        }

        private void CreateRain()
        {
            var go = new GameObject("Monsoon rain - local particle volume");
            go.transform.SetParent(transform, false);
            rain = go.AddComponent<ParticleSystem>();
            var main = rain.main;
            main.loop = true; main.duration = 5f; main.startLifetime = 1.25f;
            main.startSpeed = 12f; main.startSize = .035f;
            main.startColor = new Color(.72f,.82f,.92f,.48f);
            main.maxParticles = 5000; main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = rain.emission; emission.rateOverTime = 0f;
            var shape = rain.shape; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(42f, 1f, 58f);
            var velocity = rain.velocityOverLifetime; velocity.enabled = true;
            // Unity requires all enabled velocity axes to use the same curve mode.
            velocity.x = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(-15f, -10f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            if (shader) renderer.sharedMaterial = new Material(shader);
            rain.Play();
        }

        private void CreateLeafDrift()
        {
            var go = new GameObject("Western Ghats wind-borne leaves and pollen");
            go.transform.SetParent(transform, false);
            leafDrift = go.AddComponent<ParticleSystem>();
            var main = leafDrift.main; main.loop = true; main.startLifetime = 8f;
            main.startSpeed = .7f; main.startSize = new ParticleSystem.MinMaxCurve(.035f,.11f);
            main.startColor = new Color(.36f,.48f,.18f,.75f); main.maxParticles = 120;
            var emission = leafDrift.emission; emission.rateOverTime = 2.2f;
            var shape = leafDrift.shape; shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(35f, 9f, 45f);
            var velocity = leafDrift.velocityOverLifetime; velocity.enabled = true;
            // Keep X/Y/Z in TwoConstants mode; changing only X at runtime otherwise
            // produces a Unity error because the default Y/Z curves are Constant.
            velocity.x = new ParticleSystem.MinMaxCurve(-windStrength, windStrength);
            velocity.y = new ParticleSystem.MinMaxCurve(-.15f,.12f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            if (shader) renderer.sharedMaterial = new Material(shader);
            leafDrift.Play();
        }
    }
}