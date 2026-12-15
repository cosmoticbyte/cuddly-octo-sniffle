using SheruBhai.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    // Runtime presenter for the Loading scene. It reads progress from the
    // persistent SceneManagerController while the next scene streams in.
    public sealed class LoadingScreen : MonoBehaviour
    {
        private Text statusText, tipText;
        private RectTransform progressFill;
        private float nextTipChange;
        private int tipIndex;

        private void Start()
        {
            var game = GameManager.Instance;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            string target = game != null && game.Scenes != null ? game.Scenes.TargetScene : null;
            // Someone pressed Play directly on Loading.unity: continue the normal boot to the main menu.
            if (game != null && game.IsInitialized && string.IsNullOrEmpty(target)) game.BootInitial();

            var canvasObject = new GameObject("Loading Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;

            var background = Box("Background", canvasObject.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero,
                new Color(0.05f, 0.07f, 0.11f, 1f));
            Stretch(background.GetComponent<RectTransform>());
            Box("Sunset Stripe", canvasObject.transform, new Vector2(0, 0), new Vector2(0, 8), new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1),
                new Color(0.92f, 0.56f, 0.18f, 1f));

            Label(canvasObject.transform, "SHERU BHAI", new Vector2(0, 128), new Vector2(900, 96), 72,
                new Color(0.96f, 0.72f, 0.35f, 1f), TextAnchor.MiddleCenter, font);
            Label(canvasObject.transform, "SAANJH VALLEY", new Vector2(0, 62), new Vector2(700, 40), 26,
                new Color(0.82f, 0.88f, 0.90f, 0.95f), TextAnchor.MiddleCenter, font);

            var barBackground = Box("Progress Background", canvasObject.transform, new Vector2(0, -30), new Vector2(560, 14),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.16f, 0.22f, 0.26f, 0.96f));
            var fill = Box("Progress Fill", barBackground.transform, Vector2.zero, new Vector2(0, 14),
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Color(0.96f, 0.72f, 0.35f, 1f));
            progressFill = fill.GetComponent<RectTransform>();
            progressFill.pivot = new Vector2(0, 0.5f);
            progressFill.anchoredPosition = Vector2.zero;

            statusText = Label(canvasObject.transform, Loaded(null), new Vector2(0, -74), new Vector2(700, 36), 20,
                Color.white, TextAnchor.MiddleCenter, font);
            tipText = Label(canvasObject.transform, Localization.Get("loading.tip1"), new Vector2(0, -128), new Vector2(780, 40), 18,
                new Color(0.74f, 0.84f, 0.82f, 0.9f), TextAnchor.MiddleCenter, font);

            // No EventSystem here: the persistent UIKit owns the only one; the loading canvas is display-only.
            nextTipChange = Time.unscaledTime + 2.5f;
        }

        private void Update()
        {
            var game = GameManager.Instance;
            float progress = game != null && game.Scenes != null ? game.Scenes.Progress : 0f;
            if (progressFill != null) progressFill.sizeDelta = new Vector2(560f * Mathf.Clamp01(progress), 14f);
            if (statusText != null) statusText.text = Loaded(game != null && game.Scenes != null ? game.Scenes.TargetScene : null);

            if (tipText == null) return;
            if (Time.unscaledTime >= nextTipChange)
            {
                nextTipChange = Time.unscaledTime + 2.5f;
                tipIndex = (tipIndex + 1) % 3;
                tipText.text = Localization.Get("loading.tip" + (tipIndex + 1));
            }
            else if (Time.frameCount % 30 == 0)
            {
                tipText.text = Localization.Get("loading.tip" + (tipIndex + 1));
            }
        }

        private static string Loaded(string targetScene)
        {
            string preparing = Localization.Get("loading.preparing", "Preparing…");
            if (string.IsNullOrWhiteSpace(targetScene)) return preparing;
            string targetLabel = targetScene == "SaanjhValley" ? "Saanjh Valley" : targetScene == "MainMenu" ? "Main Menu" : targetScene;
            return preparing + "  ·  " + targetLabel;
        }

        private static GameObject Box(string name, Transform parent, Vector2 pos, Vector2 size, Vector2 min, Vector2 max, Vector2 pivot, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot;
            rect.anchoredPosition = pos; rect.sizeDelta = size;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Text Label(Transform parent, string value, Vector2 pos, Vector2 size, int fontSize, Color color, TextAnchor align, Font font)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos; rect.sizeDelta = size;
            text.font = font; text.text = value; text.fontSize = fontSize;
            text.color = color; text.alignment = align; text.raycastTarget = false;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}
