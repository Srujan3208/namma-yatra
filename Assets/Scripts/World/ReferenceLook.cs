using System;
using NammaYatra.Vehicle;
using Surface_ = NammaYatra.Rendering.ProceduralSurface;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NammaYatra.World
{
    /// <summary>Rainy Agumbe ghat dressing and HUD, generated entirely in code.</summary>
    public sealed class ReferenceLook : MonoBehaviour
    {
        private const int Points = 160; // about 1.3 km from the start
        private RickshawInput input;
        private Font font;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("Reference look").AddComponent<ReferenceLook>();

        private void Update()
        {
            input = FindFirstObjectByType<RickshawInput>();
            if (!input || !FindFirstObjectByType<EventSystem>()) return;
            BuildScenery();
            SetMood();
            enabled = false;
        }

        private static void SetMood()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .006f;
            RenderSettings.fogColor = new Color(.52f, .60f, .58f);
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (light.type == LightType.Directional)
                {
                    light.color = new Color(1f, .91f, .72f);
                    light.transform.rotation = Quaternion.Euler(24f, -35f, 0f);
                }
        }

        private Material rock, moss, bark, leaf;

        private GameObject Model(string name, Vector3 position, Quaternion rotation, Vector3 scale, Transform parent = null)
        {
            var prefab = Resources.Load<GameObject>("Models/" + name);
            if (!prefab) return null;
            var go = Instantiate(prefab, position, rotation, parent ? parent : transform);
            go.transform.localScale = scale;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>())
            {
                var materials = renderer.sharedMaterials;
                for (int m = 0; m < materials.Length; m++)
                {
                    if (!materials[m]) continue;
                    string key = materials[m].name;
                    if (key.StartsWith("rock")) materials[m] = rock;
                    else if (key.StartsWith("moss")) materials[m] = moss;
                    else if (key.StartsWith("bark")) materials[m] = bark;
                    else if (key.StartsWith("leaf")) materials[m] = leaf;
                    else materials[m].enableInstancing = true;
                }
                renderer.sharedMaterials = materials;
            }
            return go;
        }

        private static Material Surface(Color low, Color high, int sx, int sy, float gloss, float bump)
        {
            var material = Surface_.Create(low, high, sx, sy, gloss, bump);
            material.enableInstancing = true;
            return material;
        }

        private void BuildScenery()
        {
            rock = Surface(new Color(.07f, .08f, .07f), new Color(.34f, .34f, .29f), 1, 1, .45f, 6f);
            moss = Surface(new Color(.05f, .10f, .03f), new Color(.27f, .40f, .12f), 2, 2, .25f, 4f);
            bark = Surface(new Color(.07f, .05f, .03f), new Color(.34f, .25f, .16f), 6, 1, .15f, 7f);
            leaf = Surface(new Color(.25f, .35f, .15f), new Color(.85f, .95f, .6f), 4, 4, .3f, 2f);
            var scatter = Resources.Load<Shader>("Shaders/LeafScatter"); // effect 8
            if (scatter) { var tex = leaf.mainTexture; leaf = new Material(scatter) { mainTexture = tex, enableInstancing = true }; }

            // Swap the box rickshaw visuals for the modelled one; physics stays unchanged.
            var oldRenderers = input.GetComponentsInChildren<Renderer>();
            if (Model("rickshaw", input.transform.position, input.transform.rotation, Vector3.one, input.transform))
                foreach (var renderer in oldRenderers) renderer.enabled = false;

            var road = GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
            if (!road) return;
            // The road ribbon stores three vertices per point: edge, centre, edge.
            Vector3[] v = road.GetComponent<MeshFilter>().sharedMesh.vertices;
            var random = new System.Random(36);
            Func<float, float, float> range = (min, max) => Mathf.Lerp(min, max, (float)random.NextDouble());
            int count = Mathf.Min(Points, v.Length / 3 - 1);
            for (int i = 0; i < count; i++)
            {
                Vector3 c = road.transform.TransformPoint(v[i * 3 + 1]);
                Vector3 n = road.transform.TransformPoint(v[i * 3 + 4]);
                Vector3 step = n - c;
                if (step.sqrMagnitude < .01f) continue;
                Quaternion face = Quaternion.LookRotation(step);
                Vector3 right = Vector3.Cross(Vector3.up, step).normalized;
                Vector3 mid = (c + n) * .5f;
                Model("guardrail", mid + right * 3.4f, face, new Vector3(1f, 1f, step.magnitude / 4f));
                Model("marker", c - right * 3.2f, face, Vector3.one);
                for (int k = 0; k < 2; k++)
                    Model("rock", mid - right * (8f + k * .7f) + Vector3.up * (.8f + k * 2.4f),
                        Quaternion.Euler(0f, range(0f, 360f), 0f), Vector3.one * range(2.2f, 3f));
                if (i % 2 == 0)
                    for (int k = 0; k < 3; k++)
                        Model("fern", c - right * range(3.6f, 6f) + step * k / 3f,
                            Quaternion.Euler(0f, range(0f, 360f), 0f), Vector3.one * range(.9f, 1.5f));
                if (i % 3 == 0)
                {
                    Model("tree", mid + right * range(5.5f, 9f) - Vector3.up, Quaternion.Euler(0f, range(0f, 360f), 0f), Vector3.one * range(.8f, 1.1f));
                    Model("tree", mid - right * range(10f, 12f) + Vector3.up * 3f, Quaternion.Euler(0f, range(0f, 360f), 0f), Vector3.one * range(.8f, 1f));
                }
                if (i == 3) BuildSign(c - right * 4.6f, face);
                if (i == count - 8) Model("temple", c + right * 18f, face, Vector3.one);
            }
        }

        private void BuildSign(Vector3 at, Quaternion face)
        {
            Model("sign", at, face, Vector3.one * .85f);
            var text = new GameObject("Sign text").AddComponent<TextMesh>();
            text.transform.SetParent(transform, false);
            text.transform.SetPositionAndRotation(at + Vector3.up * 2.12f - face * Vector3.forward * .08f, face);
            text.text = "Agumbe Ghat  \u2191";
            text.font = Font();
            text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
            text.anchor = TextAnchor.MiddleCenter;
            text.fontSize = 64;
            text.characterSize = .04f;
        }

        private Font Font() => font ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
