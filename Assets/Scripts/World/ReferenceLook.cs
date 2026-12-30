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
                    else
                    {
                        // OBJ import keeps colour only; restore the glossy paint and metal.
                        materials[m].enableInstancing = true;
                        float gloss = key.StartsWith("glass") ? .95f : key.StartsWith("chrome") ? .82f
                            : key.StartsWith("paint") || key.StartsWith("yellow") || key.StartsWith("lamp") || key.StartsWith("busred") || key.StartsWith("carwhite") ? .8f : .3f;
                        materials[m].SetFloat("_Glossiness", gloss);
                        materials[m].SetFloat("_Metallic", key.StartsWith("chrome") ? .9f : 0f);
                    }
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
            // Cliff, plants, trees, valley, waterfalls and rail are built from the shared geometry.
            GhatBuilder.Build(road, v, transform, rock, moss, bark, leaf);
            for (int i = 0; i < Mathf.Min(Points, v.Length / 3 - 1); i++)
            {
                Vector3 c = road.transform.TransformPoint(v[i * 3 + 1]);
                Vector3 step = road.transform.TransformPoint(v[i * 3 + 4]) - c;
                if (step.sqrMagnitude < .01f) continue;
                Quaternion face = Quaternion.LookRotation(step);
                Vector3 right = Vector3.Cross(Vector3.up, step).normalized;
                if (i == 3) BuildSign(c - right * 3.9f, face);
                if (i == Points - 8) Model("temple", c + right * 30f, face, Vector3.one);
            }
        }

        private void BuildSign(Vector3 at, Quaternion face)
        {
            Model("sign", at, face, Vector3.one * .85f);
            // The board face, with its Kannada lettering, comes straight from the reference picture.
            var board = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(board.GetComponent<Collider>());
            board.transform.SetParent(transform, false);
            board.transform.SetPositionAndRotation(at + Vector3.up * 2.12f - face * Vector3.forward * .08f, face);
            board.transform.localScale = new Vector3(2.26f, 1.86f, 1f);
            var material = new Material(Shader.Find("Unlit/Texture")) { mainTexture = Resources.Load<Texture2D>("Hud/ref_sign") };
            board.GetComponent<Renderer>().sharedMaterial = material;
        }

        private Font Font() => font ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }
}
