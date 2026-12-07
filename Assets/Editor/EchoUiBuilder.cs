using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace EchoRun.EditorTools
{
    /// <summary>
    /// Small helpers that create uGUI objects with the project's placeholder style (dark panels,
    /// light buttons, TextMeshPro text). Used by the Milestone 4 menu and HUD builder.
    /// </summary>
    internal static class EchoUiBuilder
    {
        public static readonly Color PanelColor = new Color(0.08f, 0.1f, 0.14f, 0.94f);
        public static readonly Color DimColor = new Color(0f, 0f, 0f, 0.6f);
        public static readonly Color ButtonColor = new Color(0.93f, 0.95f, 0.98f, 1f);
        public static readonly Color ButtonTextColor = new Color(0.08f, 0.1f, 0.14f, 1f);
        public static readonly Color AccentColor = new Color(0.3f, 0.65f, 1f, 1f);
        private const int UiLayer = 5;

        private static Sprite _uiSprite, _background, _knob;

        public static Sprite UISprite => _uiSprite != null ? _uiSprite : _uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        public static Sprite BackgroundSprite => _background != null ? _background : _background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        public static Sprite KnobSprite => _knob != null ? _knob : _knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        // ------------------------------------------------------------------ scene objects

        public static void CreateEventSystem()
        {
            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            // Uses the Input System's default UI actions (pointer, touch, navigate, submit, cancel).
            module.AssignDefaultActions();
        }

        public static Canvas CreateCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = UiLayer;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        // ------------------------------------------------------------------ layout

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = UiLayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Anchors and pivots at <paramref name="anchor"/> (0..1 per axis), then offsets by <paramref name="position"/>.</summary>
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image AddImage(RectTransform rt, Color color, Sprite sprite = null, bool raycast = false)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            image.raycastTarget = raycast;
            return image;
        }

        public static void Prefer(Component c, float height = -1f, float width = -1f, float flexibleWidth = -1f)
        {
            if (!c.TryGetComponent(out LayoutElement le)) le = c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.preferredWidth = width;
            le.flexibleWidth = flexibleWidth;
        }

        /// <summary>Full-screen dimmed overlay with a centered box that stacks its children vertically.</summary>
        public static RectTransform Panel(string name, Transform parent, Vector2 boxSize, out RectTransform box)
        {
            RectTransform root = Stretch(Rect(name, parent));
            AddImage(root, DimColor, raycast: true); // blocks clicks to the game behind the menu

            box = Place(Rect("Box", root), new Vector2(0.5f, 0.5f), Vector2.zero, boxSize);
            AddImage(box, PanelColor, UISprite);
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(60, 60, 50, 50);
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            return root;
        }

        public static RectTransform Row(string name, Transform parent, float height)
        {
            RectTransform row = Rect(name, parent);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            Prefer(row, height);
            return row;
        }

        // ------------------------------------------------------------------ widgets

        public static TextMeshProUGUI Text(string name, Transform parent, string text, float size,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, Color? color = null)
        {
            RectTransform rt = Rect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = alignment;
            tmp.color = color ?? Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button Button(string name, Transform parent, string label, float fontSize = 44f, float height = 100f)
        {
            RectTransform rt = Rect(name, parent);
            rt.sizeDelta = new Vector2(600f, height);
            Image image = AddImage(rt, ButtonColor, UISprite, raycast: true);
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(0.85f, 0.92f, 1f);
            colors.pressedColor = new Color(0.65f, 0.78f, 0.95f);
            colors.selectedColor = new Color(0.85f, 0.92f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.55f, 0.6f);
            button.colors = colors;

            TextMeshProUGUI text = Text("Label", rt, label, fontSize, TextAlignmentOptions.Center, ButtonTextColor);
            Stretch(text.rectTransform);
            Prefer(button, height);
            return button;
        }

        public static Slider Slider(string name, Transform parent)
        {
            var resources = new DefaultControls.Resources { standard = UISprite, background = BackgroundSprite, knob = KnobSprite };
            GameObject go = DefaultControls.CreateSlider(resources);
            go.name = name;
            SetLayerRecursively(go, UiLayer);
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.sizeDelta = new Vector2(500f, 40f);
            // Bigger handle for fingers.
            var handle = go.transform.Find("Handle Slide Area/Handle") as RectTransform;
            if (handle != null) handle.sizeDelta = new Vector2(56f, 0f);
            return go.GetComponent<Slider>();
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }
    }
}
