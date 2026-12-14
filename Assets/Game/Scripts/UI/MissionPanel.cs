using System;
using System.Collections.Generic;
using SheruBhai.Core;
using SheruBhai.Economy;
using SheruBhai.Mission;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class MissionPanel
    {
        private sealed class MissionRowView
        {
            public GameObject Root, TrackRoot;
            public RectTransform Rect;
            public Image BadgeImage, TrackImage;
            public Text BadgeText, TitleText, DetailText, RewardText, TrackText;
            public Button TrackButton;
            public string BoundMissionId;
        }

        private readonly GameObject root;
        private readonly Transform rowsContainer;
        private readonly Font font;
        private readonly Text progressHeader, statsText, unlocksText;
        private readonly Button closeButton;
        private readonly Action<bool> onVisibilityChanged;
        private readonly ObjectPool<MissionRowView> rowPool;
        private readonly List<MissionRowView> activeRows = new List<MissionRowView>();
        private readonly List<Button> trackButtons = new List<Button>();

        private MissionManager missions;
        private ProgressionManager progression;
        private EconomyManager economy;

        public bool IsOpen => root.activeSelf;
        public Button CloseButton => closeButton;
        public IReadOnlyList<Button> TrackButtons => trackButtons;
        public string HeaderText => progressHeader.text;
        public string UnlocksSummaryText => unlocksText.text;

        public MissionPanel(Transform parent, Font uiFont, Action<bool> visibilityChanged)
        {
            font = uiFont;
            onVisibilityChanged = visibilityChanged;

            root = new GameObject("Mission Panel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var full = root.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.03f, 0.62f);

            var card = Box("Mission Card", root.transform, Vector2.zero, new Vector2(960, 560),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.04f, 0.08f, 0.10f, 0.97f));

            Label(card.transform, "MISSIONS & PROGRESSION", new Vector2(28, -18), new Vector2(460, 34), 26,
                new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(0, 1), TextAnchor.MiddleLeft);
            progressHeader = Label(card.transform, "Rank: Newcomer", new Vector2(-28, -20), new Vector2(400, 30), 19,
                Color.white, new Vector2(1, 1), TextAnchor.MiddleRight);

            statsText = Label(card.transform, "", new Vector2(28, -54), new Vector2(904, 24), 15,
                new Color(0.78f, 0.88f, 0.86f, 0.95f), new Vector2(0, 1), TextAnchor.MiddleLeft);

            var listArea = Box("Mission List", card.transform, new Vector2(0, 8), new Vector2(912, 368),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.02f, 0.05f, 0.06f, 0.78f));
            rowsContainer = listArea.transform;

            unlocksText = Label(card.transform, "Unlocks: Complete missions to unlock local perks.", new Vector2(28, 22), new Vector2(720, 44), 15,
                new Color(0.84f, 0.92f, 0.84f, 0.96f), new Vector2(0, 0), TextAnchor.MiddleLeft);
            unlocksText.horizontalOverflow = HorizontalWrapMode.Wrap;

            var closeObj = Box("Mission Close", card.transform, new Vector2(-24, 18), new Vector2(144, 48),
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Color(0.38f, 0.16f, 0.14f, 0.96f));
            closeButton = closeObj.AddComponent<Button>();
            closeButton.targetGraphic = closeObj.GetComponent<Image>();
            closeButton.onClick.AddListener(Close);
            Label(closeObj.transform, "CLOSE", Vector2.zero, new Vector2(140, 44), 18, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);

            rowPool = new ObjectPool<MissionRowView>(
                CreateRowView,
                v => v.Root.SetActive(true),
                v => v.Root.SetActive(false),
                v => { if (v.Root != null) UnityEngine.Object.Destroy(v.Root); },
                maxCapacity: 8);

            root.SetActive(false);
        }

        private MissionRowView CreateRowView()
        {
            var row = Box("MissionRow", rowsContainer, Vector2.zero, new Vector2(888, 53),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.08f, 0.14f, 0.16f, 0.92f));
            var badgeBox = Box("Badge", row.transform, new Vector2(10, 0), new Vector2(112, 34),
                new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Color(0.22f, 0.26f, 0.30f, 0.92f));
            var trackObj = Box("Track", row.transform, new Vector2(-10, 0), new Vector2(106, 36),
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Color(0.16f, 0.40f, 0.34f, 0.96f));

            var view = new MissionRowView
            {
                Root = row,
                Rect = row.GetComponent<RectTransform>(),
                BadgeImage = badgeBox.GetComponent<Image>(),
                BadgeText = Label(badgeBox.transform, "", Vector2.zero, new Vector2(108, 30), 13, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter),
                TitleText = Label(row.transform, "", new Vector2(134, -4), new Vector2(460, 24), 18, Color.white, new Vector2(0, 1), TextAnchor.MiddleLeft),
                DetailText = Label(row.transform, "", new Vector2(134, -27), new Vector2(540, 22), 13, new Color(0.76f, 0.84f, 0.86f, 0.94f), new Vector2(0, 1), TextAnchor.MiddleLeft),
                RewardText = Label(row.transform, "", new Vector2(-128, 0), new Vector2(96, 36), 19, new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(1, 0.5f), TextAnchor.MiddleRight),
                TrackRoot = trackObj,
                TrackImage = trackObj.GetComponent<Image>(),
                TrackButton = trackObj.AddComponent<Button>(),
                TrackText = Label(trackObj.transform, "TRACK", Vector2.zero, new Vector2(102, 34), 14, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter)
            };
            view.TrackButton.targetGraphic = view.TrackImage;
            view.TrackButton.onClick.AddListener(() =>
            {
                if (missions != null && !string.IsNullOrEmpty(view.BoundMissionId))
                {
                    missions.Track(view.BoundMissionId);
                    Refresh();
                }
            });
            return view;
        }

        public void Open(MissionManager missionManager, ProgressionManager progressionManager, EconomyManager economyManager)
        {
            missions = missionManager;
            progression = progressionManager;
            economy = economyManager;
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
            if (missions == null || progression == null || economy == null) return;

            int pct = Mathf.RoundToInt(progression.OverallProgress * 100f);
            progressHeader.text = "Lv " + progression.PlayerLevel + " " + progression.PlayerRank + " (" + pct + "%)";
            statsText.text = "Completed: " + progression.CompletedCount + "/" + progression.TotalRegisteredMissions
                + "   ·   Core Jobs: " + progression.CoreMissionsCompleted + "/3"
                + "   ·   Wallet: " + EconomyManager.FormatRupees(economy.Balance)
                + "   ·   Earned: " + EconomyManager.FormatRupees(economy.TotalEarned)
                + "   ·   Spent: " + EconomyManager.FormatRupees(economy.TotalSpent);

            if (progression.UnlockedActivities.Count == 0)
            {
                unlocksText.text = "Unlocked Perks: None yet — finish Village Delivery, Mechanic Job or Town Errand.";
            }
            else
            {
                var names = new List<string>();
                foreach (var u in progression.UnlockedActivities) names.Add(u.Title);
                unlocksText.text = "Unlocked Perks: " + string.Join("  |  ", names);
            }

            foreach (var row in activeRows) rowPool.Release(row);
            activeRows.Clear();
            trackButtons.Clear();

            var ordered = SortMissionsForDisplay();
            int maxRows = Mathf.Min(ordered.Count, 6);
            for (int i = 0; i < maxRows; i++)
            {
                var def = ordered[i];
                bool hasState = missions.TryGetState(def.id, out var st);
                string badge = !hasState ? "AVAILABLE"
                    : st.completed ? "COMPLETED"
                    : st.status == MissionStatus.Failed ? "FAILED"
                    : (missions.TrackedMissionId == def.id ? "TRACKING" : "ACTIVE");

                Color badgeColor = badge == "COMPLETED" ? new Color(0.16f, 0.44f, 0.28f, 0.96f)
                    : badge == "FAILED" ? new Color(0.50f, 0.16f, 0.14f, 0.96f)
                    : badge == "TRACKING" ? new Color(0.68f, 0.46f, 0.12f, 0.96f)
                    : badge == "ACTIVE" ? new Color(0.18f, 0.36f, 0.54f, 0.96f)
                    : new Color(0.22f, 0.26f, 0.30f, 0.92f);

                var view = rowPool.Acquire();
                view.BoundMissionId = def.id;
                view.Rect.anchoredPosition = new Vector2(0, -8f - i * 59f);
                view.BadgeImage.color = badgeColor;
                view.BadgeText.text = badge;
                view.TitleText.text = string.IsNullOrWhiteSpace(def.title) ? def.id : def.title;

                if (hasState && !st.completed && st.status == MissionStatus.Active)
                {
                    var obj = missions.GetCurrentObjective(def.id);
                    view.DetailText.text = obj != null ? "Objective: " + obj.description : "Progress: " + st.progress + " / " + def.EffectiveStepCount;
                }
                else if (hasState && st.status == MissionStatus.Failed)
                {
                    view.DetailText.text = "Failed: " + (string.IsNullOrWhiteSpace(st.failureReason) ? "Talk to giver to retry." : st.failureReason);
                }
                else if (hasState && st.completed)
                {
                    int paid = st.paidReward > 0 ? st.paidReward : def.reward;
                    view.DetailText.text = "Completed · Earned " + EconomyManager.FormatRupees(paid)
                        + (!string.IsNullOrWhiteSpace(def.unlockActivityTitle) ? " · Unlocked: " + def.unlockActivityTitle : "");
                }
                else
                {
                    view.DetailText.text = string.IsNullOrWhiteSpace(def.description) ? "Talk to local NPC to begin." : def.description;
                }

                int previewReward = hasState && st.completed && st.paidReward > 0 ? st.paidReward : progression.CalculateMissionReward(def);
                view.RewardText.text = EconomyManager.FormatRupees(previewReward);

                bool canTrack = hasState && !st.completed && st.status == MissionStatus.Active;
                view.TrackRoot.SetActive(canTrack);
                if (canTrack)
                {
                    bool tracked = missions.TrackedMissionId == def.id;
                    view.TrackImage.color = tracked ? new Color(0.68f, 0.46f, 0.12f, 0.96f) : new Color(0.16f, 0.40f, 0.34f, 0.96f);
                    view.TrackText.text = tracked ? "TRACKED" : "TRACK";
                    trackButtons.Add(view.TrackButton);
                }
                activeRows.Add(view);
            }
        }

        private List<MissionDefinition> SortMissionsForDisplay()
        {
            var list = new List<MissionDefinition>(missions.AllDefinitions);
            list.Sort((a, b) =>
            {
                int pa = Priority(a), pb = Priority(b);
                return pa != pb ? pa.CompareTo(pb) : string.CompareOrdinal(a.title, b.title);
            });
            return list;
        }

        private int Priority(MissionDefinition def)
        {
            if (missions.TryGetState(def.id, out var st))
            {
                if (!st.completed && st.status == MissionStatus.Active) return missions.TrackedMissionId == def.id ? 0 : 1;
                if (st.status == MissionStatus.Failed) return 2;
                return 4;
            }
            return def.category == MissionCategory.Delivery || def.category == MissionCategory.Mechanic || def.category == MissionCategory.Errand ? 2 : 3;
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

        private Text Label(Transform parent, string value, Vector2 pos, Vector2 size, int fontSize, Color color, Vector2 anchor, TextAnchor align)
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
