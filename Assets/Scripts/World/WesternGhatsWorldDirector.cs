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
        private Material rainMaterial;
        private float cycle;
        private float weatherBlend;
        private float targetRain;
        private AudioSource ambience;
        private AudioSource rainAudio;
        private Transform player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!FindFirstObjectByType<WesternGhatsWorldDirector>())
                new GameObject("Namma Yatra - Western Ghats living world").AddComponent<WesternGhatsWorldDirector>();
        }

        private void Start()
        {
            var p = GameObject.Find("Indian Auto Rickshaw - physics prototype");
            if (p) player = p.transform;
            sun = FindFirstObjectByType<Light>();
            CreateRain();
            CreateLeafDrift();
            CreateAudioBeds();
            SetWeather(WeatherState.HumidCloud);
        }

        private enum WeatherState { HumidCloud, GhatDrizzle, MonsoonRain, Clearing }
        private void Update()
        {
            cycle += Time.deltaTime;
            if (cycle >= weatherCycleSeconds)
            {
                cycle = 0f;
                int next = Random.Range(0, 4);
                SetWeather((WeatherState)next);
            }
            weatherBlend = Mathf.MoveTowards(weatherBlend, targetRain, Time.deltaTime * .055f);
            if (rain)
            {
                var emission = rain.emission;
                emission.rateOverTime = Mathf.Lerp(0f, 850f, weatherBlend);
                var main = rain.main;
                main.startSpeed = Mathf.Lerp(7f, 15f, weatherBlend);
                main.startSize = Mathf.Lerp(.025f, .055f, weatherBlend);
                rain.transform.position = (player ? player.position : Vector3.zero) + Vector3.up * 11f;
            }
            if (rainAudio) rainAudio.volume = weatherBlend * .42f;
            if (sun)
            {
                sun.intensity = Mathf.Lerp(1.15f, .62f, weatherBlend);
                sun.color = Color.Lerp(new Color(1f,.96f,.86f), new Color(.72f,.79f,.88f), weatherBlend);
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
            velocity.x = new ParticleSystem.MinMaxCurve(-1.8f, 1.8f);
            velocity.y = new ParticleSystem.MinMaxCurve(-15f, -10f);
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
            velocity.y = new ParticleSystem.MinMaxCurve(-.15f,.12f);
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");
            if (shader) renderer.sharedMaterial = new Material(shader);
            leafDrift.Play();
        }

        private void CreateAudioBeds()
        {
            var ambientGo = new GameObject("Western Ghats forest ambience");
            ambientGo.transform.SetParent(transform, false);
            ambience = ambientGo.AddComponent<AudioSource>();
            ambience.loop = true; ambience.spatialBlend = 0f; ambience.volume = .16f;
            // Procedural low-level ambience bed; sound assets can replace this generated texture.
            ambience.clip = MakeNoiseBed(12f, 0.035f, 0.12f);
            ambience.Play();
            var rainGo = new GameObject("Rain ambience audio");
            rainGo.transform.SetParent(transform, false);
            rainAudio = rainGo.AddComponent<AudioSource>();
            rainAudio.loop = true; rainAudio.spatialBlend = 0f;
            rainAudio.clip = MakeNoiseBed(8f, 0.08f, 0.22f);
            rainAudio.Play();
        }

        private static AudioClip MakeNoiseBed(float seconds, float amplitude, float modulation)
        {
            const int rate = 22050;
            int count = Mathf.CeilToInt(rate * seconds);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                phase += 2f * Mathf.PI * 83f / rate;
                float slow = .65f + .35f * Mathf.Sin(phase * .071f);
                data[i] = (Random.value * 2f - 1f) * amplitude * slow * modulation;
            }
            var clip = AudioClip.Create("Procedural ambient texture", count, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}