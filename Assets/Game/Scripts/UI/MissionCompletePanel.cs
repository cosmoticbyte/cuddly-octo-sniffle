using System;
using SheruBhai.Economy;
using SheruBhai.Mission;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class MissionCompletePanel
    {
        private readonly GameObject root;
        private readonly Text titleText, rewardText, balanceText, progressText, unlockText;
        private readonly Button continueButton;
        private readonly Action<bool> onVisibilityChanged;

        public bool IsOpen => root.activeSelf;
        public Button ContinueButton => continueButton;
        public string TitleText => titleText.text;
        public string RewardText => rewardText.text;

        public MissionCompletePanel(Transform parent, Font font, Action<bool> visibilityChanged)
        {
            onVisibilityChanged = visibilityChanged;

            root = new GameObject("Mission Complete Panel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var full = root.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.03f, 0.65f);

            var card = Box("Mission Complete Card", root.transform, Vector2.zero, new Vector2(680, 360),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.04f, 0.09f, 0.10f, 0.98f));

            Label(card.transform, "MISSION COMPLETED", new Vector2(0, -26), new Vector2(620, 32), 20,
                new Color(0.55f, 0.94f, 0.68f, 1f), new Vector2(0.5f, 1), TextAnchor.MiddleCenter, font);
            titleText = Label(card.transform, "Mission Title", new Vector2(0, -68), new Vector2(620, 44), 32,
                new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(0.5f, 1), TextAnchor.MiddleCenter, font);
            rewardText = Label(card.transform, "Reward Earned: \u20B90", new Vector2(0, -130), new Vector2(620, 36), 25,
                Color.white, new Vector2(0.5f, 1), TextAnchor.MiddleCenter, font);
            balanceText = Label(card.transform, "Wallet Balance: \u20B90", new Vector2(0, -172), new Vector2(620, 28), 19,
                new Color(0.82f, 0.90f, 0.88f, 0.95f), new Vector2(0.5f, 1), TextAnchor.MiddleCenter, font);
            progressText = Label(card.transform, "", new Vector2(0, -208), new Vector2(620, 26), 17,
                new Color(0.76f, 0.86f, 0.92f, 0.95f), new Vector2(0.5f, 1), TextAnchor.MiddleCenter, font);
            unlockText = Label(card.transform, "", new Vector2(0, -242), new Vector2(620, 34), 16,
                new Color(0.96f, 0.84f, 0.48f, 1f), new Vector2(0.5f, 1), TextAnchor.MiddleCenter, font);
            unlockText.horizontalOverflow = HorizontalWrapMode.Wrap;

            var btnObj = Box("Mission Complete Continue", card.transform, new Vector2(0, 24), new Vector2(240, 52),
                new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Color(0.16f, 0.44f, 0.28f, 0.98f));
            continueButton = btnObj.AddComponent<Button>();
            continueButton.targetGraphic = btnObj.GetComponent<Image>();
            continueButton.onClick.AddListener(Close);
            Label(btnObj.transform, "CONTINUE", Vector2.zero, new Vector2(236, 48), 20, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter, font);

            root.SetActive(false);
        }

        public void Show(MissionCompletionRecord record, ProgressionManager progression)
        {
            if (record == null || record.Definition == null) return;
            titleText.text = string.IsNullOrWhiteSpace(record.Definition.title) ? record.Definition.id : record.Definition.title;
            rewardText.text = "Reward Earned: +" + EconomyManager.FormatRupees(record.RewardPaid);
            balanceText.text = "Current Wallet: " + EconomyManager.FormatRupees(record.WalletBalanceAfter);
            progressText.text = progression != null
                ? "Rank: " + progression.PlayerRank + " (Lv " + progression.PlayerLevel + ") · Completed " + progression.CompletedCount + "/" + progression.TotalRegisteredMissions
                : "";
            unlockText.text = !string.IsNullOrWhiteSpace(record.UnlockedActivityTitle)
                ? "Unlocked: " + record.UnlockedActivityTitle
                : "";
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
