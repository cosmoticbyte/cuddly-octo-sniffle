using System;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class AboutPanel
    {
        private readonly GameObject root;
        private readonly Button closeButton;
        private readonly Action<bool> onVisibilityChanged;

        public bool IsOpen => root.activeSelf;
        public Button CloseButton => closeButton;

        public AboutPanel(Transform parent, Font font, Action<bool> visibilityChanged)
        {
            onVisibilityChanged = visibilityChanged;
            root = new GameObject("About Panel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var full = root.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.03f, 0.72f);

            var card = Box("About Card", root.transform, Vector2.zero, new Vector2(780, 470),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.05f, 0.08f, 0.11f, 0.98f));
            Box("Top Accent", card.transform, Vector2.zero, new Vector2(780, 5),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.92f, 0.62f, 0.22f, 1f));

            Label(card.transform, "ABOUT SHERU BHAI", new Vector2(28, -22), new Vector2(560, 36), 28,
                new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(0, 1), TextAnchor.MiddleLeft, font);
            Label(card.transform, "Version " + Application.version + " · Android Open-World Edition", new Vector2(28, -60), new Vector2(560, 24), 16,
                new Color(0.76f, 0.86f, 0.88f, 0.95f), new Vector2(0, 1), TextAnchor.MiddleLeft, font);

            var body = Label(card.transform,
                "Sheru Bhai is an original Indian open-world life simulator set in Saanjh Valley — connecting Peepalgaon village, working farmlands and Saanjh Bazaar.\n\n"
                + "• Explore on foot or ride the Raahi 125 commuter motorcycle.\n"
                + "• Meet five local NPCs with daily routines, shops and missions.\n"
                + "• Manage Energy, Food, Water, Day/Night rest and your Indian Rupee (\u20B9) wallet.\n"
                + "• Progress is stored locally on your device with checksum validation and zero personal data collected.",
                new Vector2(28, -104), new Vector2(724, 270), 19, Color.white, new Vector2(0, 1), TextAnchor.UpperLeft, font);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;

            var closeObj = Box("About Close", card.transform, new Vector2(-28, 22), new Vector2(160, 48),
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Color(0.42f, 0.18f, 0.14f, 0.96f));
            closeButton = closeObj.AddComponent<Button>();
            closeButton.targetGraphic = closeObj.GetComponent<Image>();
            closeButton.onClick.AddListener(Close);
            Label(closeObj.transform, "CLOSE", Vector2.zero, new Vector2(156, 44), 18, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter, font);

            root.SetActive(false);
        }

        public void Open()
        {
            root.SetActive(true);
            onVisibilityChanged?.Invoke(true);
        }

        public void Close()
        {
            if (!root.activeSelf) return;
            root.SetActive(false);
            onVisibilityChanged?.Invoke(false);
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

        private static Text Label(Transform parent, string value, Vector2 pos, Vector2 size, int fontSize, Color color, Vector2 anchor, TextAnchor align, Font font)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
            rect.anchoredPosition = pos; rect.sizeDelta = size;
            text.font = font; text.text = value; text.fontSize = fontSize;
            text.color = color; text.alignment = align; text.raycastTarget = false;
            return text;
        }
    }
}
