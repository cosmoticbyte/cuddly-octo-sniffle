using System;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class DialoguePanel
    {
        private readonly GameObject root;
        private readonly Text speakerText, roleText, bodyText, progressText, continueLabel, actionLabel, secondaryActionLabel;
        private readonly Button continueButton, closeButton, actionButton, secondaryActionButton;
        private readonly Action<bool> onVisibilityChanged;
        private DialogueSession session;

        public bool IsOpen => root.activeSelf && session != null && !session.IsClosed;
        public DialogueSession CurrentSession => session;
        public Button ContinueButton => continueButton;
        public Button CloseButton => closeButton;
        public Button ActionButton => actionButton;
        public Button SecondaryActionButton => secondaryActionButton;

        public DialoguePanel(Transform parent, Font font, Action<bool> visibilityChanged)
        {
            onVisibilityChanged = visibilityChanged;
            root = new GameObject("Dialogue Panel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var backdrop = root.GetComponent<RectTransform>();
            backdrop.anchorMin = Vector2.zero; backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.03f, 0.45f);

            var card = Box("Dialogue Card", root.transform, new Vector2(0, 30), new Vector2(960, 270),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Color(0.04f, 0.08f, 0.10f, 0.96f));

            speakerText = Label(card.transform, "NPC Name", new Vector2(28, -18), new Vector2(540, 34), 26,
                new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(0, 1), TextAnchor.MiddleLeft, font);
            roleText = Label(card.transform, "ROLE", new Vector2(-28, -20), new Vector2(320, 26), 16,
                new Color(0.75f, 0.85f, 0.88f, 0.9f), new Vector2(1, 1), TextAnchor.MiddleRight, font);
            bodyText = Label(card.transform, "", new Vector2(28, -64), new Vector2(904, 122), 21,
                Color.white, new Vector2(0, 1), TextAnchor.UpperLeft, font);
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Truncate;
            progressText = Label(card.transform, "1 / 1", new Vector2(28, 22), new Vector2(100, 32), 17,
                new Color(0.78f, 0.82f, 0.84f, 0.9f), new Vector2(0, 0), TextAnchor.MiddleLeft, font);

            closeButton = MakeButton(card.transform, "Dialogue Close", "CLOSE", new Vector2(-20, 18), new Vector2(126, 50),
                new Vector2(1, 0), new Color(0.36f, 0.16f, 0.14f, 0.95f), font, out _, Close);
            continueButton = MakeButton(card.transform, "Dialogue Continue", "CONTINUE", new Vector2(-158, 18), new Vector2(158, 50),
                new Vector2(1, 0), new Color(0.16f, 0.40f, 0.34f, 0.96f), font, out continueLabel, Continue);
            actionButton = MakeButton(card.transform, "Dialogue Action", "ACTION", new Vector2(-328, 18), new Vector2(204, 50),
                new Vector2(1, 0), new Color(0.62f, 0.42f, 0.12f, 0.96f), font, out actionLabel, TriggerAction);
            secondaryActionButton = MakeButton(card.transform, "Dialogue Secondary Action", "MISSION", new Vector2(-544, 18), new Vector2(226, 50),
                new Vector2(1, 0), new Color(0.20f, 0.36f, 0.56f, 0.96f), font, out secondaryActionLabel, TriggerSecondaryAction);

            root.SetActive(false);
        }

        public void Open(DialogueSession next)
        {
            if (next == null) return;
            if (session != null && !session.IsClosed) session.Close();
            session = next;
            root.SetActive(true);
            onVisibilityChanged?.Invoke(true);
            Refresh();
        }

        public void Continue()
        {
            if (session == null) return;
            if (session.Advance()) Refresh();
            else CloseInternal();
        }

        public void TriggerAction()
        {
            if (session == null || !session.HasAction) return;
            var current = session;
            current.TriggerAction();
            if (session == current && !current.IsClosed) Refresh();
        }

        public void TriggerSecondaryAction()
        {
            if (session == null || !session.HasSecondaryAction) return;
            var current = session;
            current.TriggerSecondaryAction();
            if (session == current && !current.IsClosed) Refresh();
        }

        public void Close()
        {
            if (session != null && !session.IsClosed) session.Close();
            CloseInternal();
        }

        private void CloseInternal()
        {
            session = null;
            if (root.activeSelf)
            {
                root.SetActive(false);
                onVisibilityChanged?.Invoke(false);
            }
        }

        private void Refresh()
        {
            if (session == null) return;
            speakerText.text = session.SpeakerName;
            roleText.text = session.SpeakerRole.ToUpperInvariant();
            bodyText.text = session.CurrentLine;
            progressText.text = (session.CurrentIndex + 1) + " / " + session.Lines.Count;
            continueLabel.text = session.HasNext ? "CONTINUE" : "FINISH";
            actionButton.gameObject.SetActive(session.HasAction);
            if (session.HasAction) actionLabel.text = session.ActionLabel.ToUpperInvariant();
            secondaryActionButton.gameObject.SetActive(session.HasSecondaryAction);
            if (session.HasSecondaryAction) secondaryActionLabel.text = session.SecondaryActionLabel.ToUpperInvariant();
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

        private static Button MakeButton(Transform parent, string name, string caption, Vector2 pos, Vector2 size,
            Vector2 anchor, Color color, Font font, out Text label, UnityEngine.Events.UnityAction onClick)
        {
            var go = Box(name, parent, pos, size, anchor, anchor, anchor, color);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(onClick);
            label = Label(go.transform, caption, Vector2.zero, size, 17, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter, font);
            return button;
        }
    }
}
