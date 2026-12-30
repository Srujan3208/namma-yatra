using System;
using NammaYatra.Vehicle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NammaYatra.UI
{
    /// <summary>Spring-animated button: anticipation, squash and stretch, overshoot, slow in and out.</summary>
    public sealed class SpringButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public Action<bool> Pressed;
        public float Delay;
        private float scale, velocity, age;
        private bool down;

        public void OnPointerDown(PointerEventData e) { down = true; velocity += 1.2f; Pressed?.Invoke(true); }
        public void OnPointerUp(PointerEventData e) => Release();
        public void OnPointerExit(PointerEventData e) => Release();
        private void Release() { if (!down) return; down = false; velocity += 2.2f; Pressed?.Invoke(false); }
        private void OnDisable() => Release();

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .033f);
            age += dt;
            float rest = age < Delay ? 0f : down ? .9f : 1f; // staggered entrance: staging and timing
            velocity += ((rest - scale) * 260f - velocity * 17f) * dt;
            scale += velocity * dt;
            float stretch = Mathf.Clamp(velocity * .025f, -.08f, .08f);
            transform.localScale = new Vector3(scale - stretch, scale + stretch, 1f);
        }
    }

    public sealed class ReferenceHud : MonoBehaviour
    {
        private RickshawInput input;
        private Rigidbody body;
        private Canvas hud, oldHud;
        private RectTransform needle, knob, progress, routePanel;
        private Text speed, distance, clock;
        private Font font;
        private int gear; // 0 D, 1 N, 2 R
        private float metres, needleAngle = 120f, needleVelocity;
        private bool gas;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => new GameObject("Reference HUD driver").AddComponent<ReferenceHud>();

        // Coordinates are the centre of each item in the 1672 x 941 reference picture.
        private RectTransform Place(Transform parent, string sprite, float x, float y, float w, float h)
        {
            var go = new GameObject(sprite, typeof(RawImage));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Hud/" + sprite);
            var r = image.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(x / 1672f, 1f - y / 941f);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        private Text Words(Transform parent, string value, float x, float y, int size)
        {
            var t = new GameObject("Text", typeof(Text)).GetComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = font; t.text = value; t.fontSize = size; t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white; t.raycastTarget = false;
            t.rectTransform.sizeDelta = new Vector2(190f, 42f);
            t.rectTransform.pivot = new Vector2(.5f, .5f);
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(x / 1672f, 1f - y / 941f);
            return t;
        }

        private void Button(Transform t, string sprite, float x, float y, float w, float h, Action<bool> action)
        {
            var button = Place(t, sprite, x, y, w, h).gameObject.AddComponent<SpringButton>();
            button.Pressed = action;
            button.Delay = x / 6000f;
        }

        private void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var old = GameObject.Find("Driving HUD");
            if (old)
            {
                oldHud = old.GetComponent<Canvas>();
                var group = old.AddComponent<CanvasGroup>();
                group.alpha = 0f; group.blocksRaycasts = false;
            }
            var go = new GameObject("Reference HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            hud = go.GetComponent<Canvas>();
            hud.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1672f, 941f);
            scaler.matchWidthOrHeight = .5f;
            Transform t = go.transform;

            // Centres and sizes are measured from the reference picture.
            Place(t, "ref_title", 213, 55, 378, 74);
            routePanel = Place(t, "ref_route", 839.5f, 51, 467, 86);
            var track = Place(t, "pill", 839, 57, 414, 8);
            progress = Place(track, "pill", 0, 0, 0, 0);
            progress.GetComponent<RawImage>().texture = null;
            progress.GetComponent<RawImage>().color = new Color(1f, .75f, .1f);
            progress.anchorMin = Vector2.zero; progress.anchorMax = new Vector2(0f, 1f);
            distance = Words(t, "", 839, 80, 18);
            Place(t, "ref_weather", 1359, 40.5f, 120, 43);
            Place(t, "ref_time", 1499.5f, 40.5f, 139, 43); clock = Words(t, "", 1513, 41, 18);

            Button(t, "ref_horn", 56, 357, 88, 88, down => input.SetTouch(RickshawInput.TouchControl.Horn, down));
            Button(t, "ref_light", 56, 459, 88, 88, down => { if (down) input.ToggleHeadlights(); });
            Button(t, "ref_camera", 1627, 328, 86, 86, down => { if (down) DriveFeel.NextView(); });
            Button(t, "ref_map", 1627, 428, 86, 86, down => { if (down) routePanel.gameObject.SetActive(!routePanel.gameObject.activeSelf); });
            Button(t, "ref_pause", 1628.5f, 51, 73, 72, down =>
            {
                var menu = FindFirstObjectByType<OpeningExperienceRuntime>();
                if (!down && menu) menu.TogglePauseFromHud();
            });
            Button(t, "ref_brake", 1448, 840, 118, 94, down => input.SetTouch(RickshawInput.TouchControl.Brake, down));
            Button(t, "ref_gas", 1584, 811.5f, 104, 173, Throttle);

            Place(t, "ref_gear", 1628, 576.5f, 82, 165);
            knob = Place(t, "knob", 1635, 531, 40, 40);
            string[] names = { "D", "N", "R" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Words(t, names[i], 1635, 531 + i * 45, 28);
                var hit = Place(t, "knob", 1628, 531 + i * 45, 72, 44);
                hit.GetComponent<RawImage>().color = Color.clear;
                hit.gameObject.AddComponent<EventTrigger>().triggers.Add(Click(() =>
                {
                    Throttle(false);
                    gear = index;
                    input.SetGear(gear);
                }));
            }

            Place(t, "ref_cluster", 858.5f, 865.5f, 463, 151);
            needle = Place(t, "needle", 850, 868, 6, 66);
            needle.pivot = new Vector2(.5f, .08f);
            speed = Words(t, "", 850, 852, 40);

            var wheel = Place(t, "ref_wheel", 233, 764, 308, 308);
            wheel.gameObject.AddComponent<SteeringWheelControl>().Bind(input);
        }

        private static EventTrigger.Entry Click(Action action)
        {
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            entry.callback.AddListener(_ => action());
            return entry;
        }

        private void Throttle(bool down)
        {
            gas = down;
            input.SetTouch(RickshawInput.TouchControl.Accelerate, down && gear == 0);
            input.SetTouch(RickshawInput.TouchControl.Reverse, down && gear == 2);
        }

        private void Update()
        {
            if (!input)
            {
                input = FindFirstObjectByType<RickshawInput>();
                if (!input || !FindFirstObjectByType<EventSystem>()) { input = null; return; }
                body = input.GetComponent<Rigidbody>();
                gear = (int)input.SelectedGear;
                Build();
            }
            if (oldHud) hud.enabled = oldHud.enabled;
            float v = body ? body.linearVelocity.magnitude : 0f;
            metres += v * Time.deltaTime;
            float kmh = v * 3.6f;
            speed.text = "<b><i>" + Mathf.RoundToInt(kmh) + "</i></b>";
            distance.text = (metres / 1000f).ToString("0.0") + " km / 36.3 km";
            progress.anchorMax = new Vector2(Mathf.Clamp01(metres / 36300f), 1f);
            clock.text = DateTime.Now.ToString("h:mm tt");
            float dt = Mathf.Min(Time.unscaledDeltaTime, .033f);
            // Needle overshoots slightly and settles (follow through).
            float goal = Mathf.Lerp(120f, -120f, kmh / 80f);
            needleVelocity += ((goal - needleAngle) * 90f - needleVelocity * 12f) * dt;
            needleAngle += needleVelocity * dt;
            needle.localEulerAngles = new Vector3(0f, 0f, needleAngle + (gas ? Mathf.Sin(Time.time * 40f) * .6f : 0f));
            // Gear knob eases between positions along a slight arc.
            float y = Mathf.Lerp(knob.anchorMin.y, 1f - (531 + gear * 45) / 941f, 1f - Mathf.Exp(-14f * dt));
            float bend = Mathf.Abs(y - (1f - (531 + gear * 45) / 941f)) * 60f;
            knob.anchorMin = knob.anchorMax = new Vector2(1635f / 1672f, y);
            knob.anchoredPosition = new Vector2(-bend, 0f);
        }
    }
}
