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

            Place(t, "pill", 185, 46, 340, 74);
            Words(t, "<b><i>Namma Yatra</i></b>", 185, 34, 34);
            Words(t, "<i>Someshwara – Agumbe – Sringeri</i>", 185, 66, 17);
            routePanel = Place(t, "pill", 839, 52, 466, 86);
            Words(t, "Someshwara  →  Agumbe  →  Sringeri", 839, 28, 22);
            var track = Place(t, "pill", 839, 57, 414, 10);
            track.GetComponent<RawImage>().color = new Color(3f, 3f, 3f, 1f);
            progress = Place(track, "pill", 0, 0, 0, 0);
            progress.GetComponent<RawImage>().texture = null;
            progress.GetComponent<RawImage>().color = new Color(1f, .75f, .1f);
            progress.anchorMin = Vector2.zero; progress.anchorMax = new Vector2(0f, 1f);
            distance = Words(t, "", 839, 80, 19);
            Place(t, "pill", 1358, 42, 118, 46); Words(t, "24°C", 1358, 42, 21);
            Place(t, "pill", 1498, 42, 138, 46); clock = Words(t, "", 1498, 42, 20);

            Button(t, "horn", 56, 357, 92, 92, down => input.SetTouch(RickshawInput.TouchControl.Horn, down));
            Button(t, "light", 56, 459, 92, 92, down => { if (down) input.ToggleHeadlights(); });
            Button(t, "camera", 1627, 328, 92, 92, down => { if (down) DriveFeel.NextView(); });
            Button(t, "map", 1627, 428, 92, 92, down => { if (down) routePanel.gameObject.SetActive(!routePanel.gameObject.activeSelf); });
            Button(t, "pause", 1627, 47, 82, 82, down =>
            {
                var menu = FindFirstObjectByType<OpeningExperienceRuntime>();
                if (!down && menu) menu.ReturnToMainMenu();
            });
            Text fx = null;
            Button(t, "pill", 1627, 222, 92, 56, down => { if (!down) { NammaYatra.Rendering.TwelveEffects.Step(); fx.text = "FX " + NammaYatra.Rendering.TwelveEffects.Level; } });
            fx = Words(t, "FX 12", 1627, 222, 22);
            Button(t, "brake", 1449, 839, 122, 132, down => input.SetTouch(RickshawInput.TouchControl.Brake, down));
            Button(t, "gas", 1583, 809, 116, 214, Throttle);

            Place(t, "gearbox", 1628, 576, 80, 190);
            knob = Place(t, "knob", 1628, 532, 58, 58);
            string[] names = { "D", "N", "R" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Words(t, names[i], 1628, 532 + i * 45, 28);
                var hit = Place(t, "knob", 1628, 532 + i * 45, 72, 44);
                hit.GetComponent<RawImage>().color = Color.clear;
                hit.gameObject.AddComponent<EventTrigger>().triggers.Add(Click(() => { Throttle(false); gear = index; }));
            }

            Place(t, "dial", 850, 882, 200, 174);
            needle = Place(t, "needle", 850, 895, 8, 86);
            needle.pivot = new Vector2(.5f, .08f);
            speed = Words(t, "", 850, 868, 42);

            var wheel = Place(t, "wheel", 231, 762, 308, 308);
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
                Build();
            }
            if (oldHud) hud.enabled = oldHud.enabled;
            float v = body ? body.linearVelocity.magnitude : 0f;
            metres += v * Time.deltaTime;
            float kmh = v * 3.6f;
            speed.text = "<b>" + Mathf.RoundToInt(kmh) + "</b>\n<size=18>km/h</size>";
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
            float y = Mathf.Lerp(knob.anchorMin.y, 1f - (532 + gear * 45) / 941f, 1f - Mathf.Exp(-14f * dt));
            float bend = Mathf.Abs(y - (1f - (532 + gear * 45) / 941f)) * 60f;
            knob.anchorMin = knob.anchorMax = new Vector2(1628f / 1672f, y);
            knob.anchoredPosition = new Vector2(-bend, 0f);
        }
    }
}
