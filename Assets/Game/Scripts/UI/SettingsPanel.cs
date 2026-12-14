using System;
using SheruBhai.Core;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class SettingsPanel
    {
        private readonly GameManager game;
        private readonly GameObject root;
        private readonly Button lowButton, medButton, highButton;
        private readonly Button audioDown, audioUp, musicDown, musicUp, camDown, camUp, ctrlDown, ctrlUp, resetButton, closeButton;
        private readonly Text audioText, musicText, camText, ctrlText, qualityText;
        private readonly Action<bool> onVisibilityChanged;

        public bool IsOpen => root.activeSelf;
        public Button LowQualityButton => lowButton;
        public Button MediumQualityButton => medButton;
        public Button HighQualityButton => highButton;
        public Button AudioUpButton => audioUp;
        public Button AudioDownButton => audioDown;
        public Button MusicUpButton => musicUp;
        public Button MusicDownButton => musicDown;
        public Button CameraUpButton => camUp;
        public Button CameraDownButton => camDown;
        public Button ControlUpButton => ctrlUp;
        public Button ControlDownButton => ctrlDown;
        public Button ResetButton => resetButton;
        public Button CloseButton => closeButton;

        public SettingsPanel(GameManager owner, Transform parent, Font font, Action<bool> visibilityChanged)
        {
            game = owner;
            onVisibilityChanged = visibilityChanged;

            root = new GameObject("Settings Panel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var full = root.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.03f, 0.72f);

            var card = Box("Settings Card", root.transform, Vector2.zero, new Vector2(820, 540),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.05f, 0.08f, 0.11f, 0.98f));
            Box("Top Accent", card.transform, Vector2.zero, new Vector2(820, 5),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.92f, 0.62f, 0.22f, 1f));

            Label(card.transform, "SETTINGS", new Vector2(28, -22), new Vector2(400, 36), 28,
                new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(0, 1), TextAnchor.MiddleLeft, font);
            qualityText = Label(card.transform, "Graphics: Medium", new Vector2(-28, -26), new Vector2(300, 28), 18,
                new Color(0.80f, 0.88f, 0.90f, 0.95f), new Vector2(1, 1), TextAnchor.MiddleRight, font);

            // Row 1: Graphics Quality
            Label(card.transform, "Graphics Quality", new Vector2(32, -88), new Vector2(280, 38), 21, Color.white, new Vector2(0, 1), TextAnchor.MiddleLeft, font);
            lowButton = SmallButton(card.transform, "Low", new Vector2(380, -86), new Vector2(118, 42), font,
                () => { game.UserSettings.SetGraphicsQuality(GraphicsQualityPreset.Low); Refresh(); });
            medButton = SmallButton(card.transform, "Medium", new Vector2(512, -86), new Vector2(118, 42), font,
                () => { game.UserSettings.SetGraphicsQuality(GraphicsQualityPreset.Medium); Refresh(); });
            highButton = SmallButton(card.transform, "High", new Vector2(644, -86), new Vector2(118, 42), font,
                () => { game.UserSettings.SetGraphicsQuality(GraphicsQualityPreset.High); Refresh(); });

            // Row 2: Audio Volume
            StepperRow(card.transform, "Audio Volume", -158, font, out audioDown, out audioText, out audioUp,
                () => { game.UserSettings.SetAudioVolume(game.UserSettings.AudioVolume - 0.1f, game.Audio); Refresh(); },
                () => { game.UserSettings.SetAudioVolume(game.UserSettings.AudioVolume + 0.1f, game.Audio); Refresh(); });

            // Row 3: Music Volume
            StepperRow(card.transform, "Music Volume", -228, font, out musicDown, out musicText, out musicUp,
                () => { game.UserSettings.SetMusicVolume(game.UserSettings.MusicVolume - 0.1f, game.Audio); Refresh(); },
                () => { game.UserSettings.SetMusicVolume(game.UserSettings.MusicVolume + 0.1f, game.Audio); Refresh(); });

            // Row 4: Camera Sensitivity
            StepperRow(card.transform, "Camera Sensitivity", -298, font, out camDown, out camText, out camUp,
                () => { game.UserSettings.SetCameraSensitivity(game.UserSettings.CameraSensitivity - 0.15f, game.Input); Refresh(); },
                () => { game.UserSettings.SetCameraSensitivity(game.UserSettings.CameraSensitivity + 0.15f, game.Input); Refresh(); });

            // Row 5: Control Sensitivity
            StepperRow(card.transform, "Control Sensitivity", -368, font, out ctrlDown, out ctrlText, out ctrlUp,
                () => { game.UserSettings.SetControlSensitivity(game.UserSettings.ControlSensitivity - 0.10f, game.Input); Refresh(); },
                () => { game.UserSettings.SetControlSensitivity(game.UserSettings.ControlSensitivity + 0.10f, game.Input); Refresh(); });

            resetButton = ActionButton(card.transform, "RESET DEFAULTS", new Vector2(32, 22), new Vector2(210, 48),
                new Vector2(0, 0), new Color(0.24f, 0.30f, 0.36f, 0.96f), font,
                () => { game.UserSettings.ResetDefaults(game.Audio, game.Input, game.Settings.masterVolume); Refresh(); });
            closeButton = ActionButton(card.transform, "CLOSE", new Vector2(-28, 22), new Vector2(156, 48),
                new Vector2(1, 0), new Color(0.42f, 0.18f, 0.14f, 0.96f), font, Close);

            root.SetActive(false);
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
            var s = game.UserSettings;
            qualityText.text = "Graphics: " + s.GraphicsQuality;
            Color active = new Color(0.74f, 0.48f, 0.14f, 0.98f);
            Color idle = new Color(0.16f, 0.24f, 0.28f, 0.95f);
            lowButton.GetComponent<Image>().color = s.GraphicsQuality == GraphicsQualityPreset.Low ? active : idle;
            medButton.GetComponent<Image>().color = s.GraphicsQuality == GraphicsQualityPreset.Medium ? active : idle;
            highButton.GetComponent<Image>().color = s.GraphicsQuality == GraphicsQualityPreset.High ? active : idle;

            audioText.text = Mathf.RoundToInt(s.AudioVolume * 100f) + "%";
            musicText.text = Mathf.RoundToInt(s.MusicVolume * 100f) + "%";
            camText.text = s.CameraSensitivity.ToString("0.00") + "x";
            ctrlText.text = s.ControlSensitivity.ToString("0.00") + "x";
        }

        private static void StepperRow(Transform parent, string title, float y, Font font,
            out Button down, out Text readout, out Button up, UnityEngine.Events.UnityAction onDown, UnityEngine.Events.UnityAction onUp)
        {
            Label(parent, title, new Vector2(32, y), new Vector2(300, 40), 21, Color.white, new Vector2(0, 1), TextAnchor.MiddleLeft, font);
            down = SmallButton(parent, "-", new Vector2(380, y), new Vector2(72, 42), font, onDown);
            readout = Label(parent, "100%", new Vector2(466, y), new Vector2(210, 42), 21,
                new Color(0.96f, 0.78f, 0.42f, 1f), new Vector2(0, 1), TextAnchor.MiddleCenter, font);
            up = SmallButton(parent, "+", new Vector2(690, y), new Vector2(72, 42), font, onUp);
        }

        private static Button SmallButton(Transform parent, string caption, Vector2 pos, Vector2 size, Font font, UnityEngine.Events.UnityAction action)
        {
            var go = Box(caption, parent, pos, size, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Color(0.16f, 0.28f, 0.30f, 0.96f));
            var btn = go.AddComponent<Button>(); btn.targetGraphic = go.GetComponent<Image>(); btn.onClick.AddListener(action);
            Label(go.transform, caption, Vector2.zero, size, 19, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter, font);
            return btn;
        }

        private static Button ActionButton(Transform parent, string caption, Vector2 pos, Vector2 size, Vector2 anchor, Color color, Font font, UnityEngine.Events.UnityAction action)
        {
            var go = Box(caption, parent, pos, size, anchor, anchor, anchor, color);
            var btn = go.AddComponent<Button>(); btn.targetGraphic = go.GetComponent<Image>(); btn.onClick.AddListener(action);
            Label(go.transform, caption, Vector2.zero, size, 18, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter, font);
            return btn;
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
