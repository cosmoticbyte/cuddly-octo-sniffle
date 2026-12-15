using System;
using SheruBhai.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    // Main-menu language picker. Language choice is persisted by GameSettings and
    // applied immediately to all localized menu labels through UIManager.RefreshLocalizedText.
    public sealed class LanguagePanel
    {
        private readonly GameManager game;
        private readonly GameObject root;
        private readonly Button englishButton, hindiButton, closeButton;
        private readonly Image englishImage, hindiImage;
        private readonly Text titleText, noteText, englishText, hindiText, closeText;
        private readonly Action<bool> onVisibilityChanged;

        public bool IsOpen => root.activeSelf;
        public Button EnglishButton => englishButton;
        public Button HindiButton => hindiButton;
        public Button CloseButton => closeButton;

        public LanguagePanel(GameManager owner, Transform parent, Font font, Action<bool> visibilityChanged)
        {
            game = owner;
            onVisibilityChanged = visibilityChanged;
            root = new GameObject("Language Panel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var full = root.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.03f, 0.72f);

            var card = Box("Language Card", root.transform, Vector2.zero, new Vector2(640, 360),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.05f, 0.08f, 0.11f, 0.98f));
            Box("Top Accent", card.transform, Vector2.zero, new Vector2(640, 5),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.92f, 0.62f, 0.22f, 1f));

            titleText = Label(card.transform, "LANGUAGE", new Vector2(28, -22), new Vector2(400, 36), 28,
                new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(0, 1), TextAnchor.MiddleLeft, font);
            noteText = Label(card.transform, string.Empty, new Vector2(28, -66), new Vector2(584, 54), 16,
                new Color(0.76f, 0.86f, 0.88f, 0.95f), new Vector2(0, 1), TextAnchor.UpperLeft, font);
            noteText.horizontalOverflow = HorizontalWrapMode.Wrap;

            englishButton = Option(card.transform, new Vector2(28, -150), font, out englishImage, out englishText,
                () => { game.UserSettings.SetLanguage(GameLanguage.English); Refresh(); });
            hindiButton = Option(card.transform, new Vector2(332, -150), font, out hindiImage, out hindiText,
                () => { game.UserSettings.SetLanguage(GameLanguage.Hindi); Refresh(); });

            var closeObj = Box("Language Close", card.transform, new Vector2(-28, 22), new Vector2(160, 48),
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Color(0.42f, 0.18f, 0.14f, 0.96f));
            closeButton = closeObj.AddComponent<Button>();
            closeButton.targetGraphic = closeObj.GetComponent<Image>();
            closeButton.onClick.AddListener(Close);
            closeText = Label(closeObj.transform, "CLOSE", Vector2.zero, new Vector2(156, 44), 18, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter, font);

            root.SetActive(false);
            Refresh();
        }

        public void Open()
        {
            Refresh();
            root.SetActive(true);
            onVisibilityChanged?.Invoke(true);
        }

        public void Close()
        {
            if (!root.activeSelf) return;
            root.SetActive(false);
            onVisibilityChanged?.Invoke(false);
        }

        public void Refresh()
        {
            Color active = new Color(0.74f, 0.48f, 0.14f, 0.98f);
            Color idle = new Color(0.16f, 0.24f, 0.28f, 0.95f);
            var language = game.UserSettings.Language;
            englishImage.color = language == GameLanguage.English ? active : idle;
            hindiImage.color = language == GameLanguage.Hindi ? active : idle;

            titleText.text = Localization.Get("language.title", "LANGUAGE");
            noteText.text = Localization.Get("language.note", string.Empty);
            englishText.text = Localization.Get("language.english", "English");
            hindiText.text = Localization.Get("language.hindi", "Hindi");
            closeText.text = Localization.Get("language.close", "Close").ToUpperInvariant();
        }

        private static Button Option(Transform parent, Vector2 pos, Font font, out Image image, out Text label, Action clicked)
        {
            var go = Box("Language Option", parent, pos, new Vector2(280, 64), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Color(0.16f, 0.24f, 0.28f, 0.95f));
            image = go.GetComponent<Image>();
            var button = go.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(clicked);
            label = Label(go.transform, "English", Vector2.zero, new Vector2(272, 58), 22, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter, font);
            return button;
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
