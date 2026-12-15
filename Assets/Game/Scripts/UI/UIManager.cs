using System;
using System.Collections.Generic;
using SheruBhai.Core;
using SheruBhai.Economy;
using SheruBhai.Inventory;
using SheruBhai.Mission;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class UIManager : IDisposable
    {
        private readonly GameManager game;
        private readonly GameObject root, menu, pause, hud, newGameConfirm;
        private readonly CanvasScaler canvasScaler;
        private readonly RectTransform safeArea;
        private readonly Text message, menuSaveHint;
        private readonly MobileHud mobileHud;
        private readonly DialoguePanel dialoguePanel;
        private readonly ShopPanel shopPanel;
        private readonly MissionPanel missionPanel;
        private readonly MissionCompletePanel missionCompletePanel;
        private readonly InventoryPanel inventoryPanel;
        private readonly SettingsPanel settingsPanel;
        private readonly AboutPanel aboutPanel;
        private readonly LanguagePanel languagePanel;
        private readonly CreditsPanel creditsPanel;
        private readonly Button playButton, continueButton, newGameButton, menuSettingsButton, languageButton, creditsButton, aboutButton, exitButton;
        private readonly Button confirmNewGameButton, cancelNewGameButton;
        private readonly Button resumeButton, pauseSettingsButton, saveButton, loadButton, mainMenuButton;
        private readonly Texture2D logoTexture;
        private readonly Sprite logoSprite;
        private readonly List<LocalizedText> localized = new List<LocalizedText>();
        private readonly Font font;
        private readonly GameObject eventObject;
        private MissionCompletionRecord pendingCompletion;
        private float messageUntil;

        private sealed class LocalizedText
        {
            public Text target;
            public string key;
            public string fallback;
            public bool uppercase;
        }

        public CanvasScaler Scaler => canvasScaler;
        public RectTransform SafeAreaRect => safeArea;
        public DialoguePanel Dialogue => dialoguePanel;
        public ShopPanel Shop => shopPanel;
        public MissionPanel Missions => missionPanel;
        public MissionCompletePanel MissionComplete => missionCompletePanel;
        public InventoryPanel Inventory => inventoryPanel;
        public SettingsPanel Settings => settingsPanel;
        public AboutPanel About => aboutPanel;
        public LanguagePanel Language => languagePanel;
        public CreditsPanel Credits => creditsPanel;
        public MobileHud Hud => mobileHud;
        public Sprite LogoSprite => logoSprite;

        public Button PlayButton => playButton;
        public Button ContinueButton => continueButton;
        public Button NewGameButton => newGameButton;
        public Button MenuSettingsButton => menuSettingsButton;
        public Button LanguageButton => languageButton;
        public Button CreditsButton => creditsButton;
        public Button AboutButton => aboutButton;
        public Button ExitButton => exitButton;
        public Button ConfirmNewGameButton => confirmNewGameButton;
        public Button CancelNewGameButton => cancelNewGameButton;
        public Button ResumeButton => resumeButton;
        public Button PauseSettingsButton => pauseSettingsButton;
        public Button SaveButton => saveButton;
        public Button LoadButton => loadButton;
        public Button MainMenuButton => mainMenuButton;
        public bool IsNewGameConfirmOpen => newGameConfirm != null && newGameConfirm.activeSelf;

        public bool IsOverlayOpen => dialoguePanel.IsOpen || shopPanel.IsOpen || missionPanel.IsOpen
            || missionCompletePanel.IsOpen || inventoryPanel.IsOpen || settingsPanel.IsOpen || aboutPanel.IsOpen
            || languagePanel.IsOpen || creditsPanel.IsOpen;

        public UIManager(GameManager game, Transform parent)
        {
            this.game = game;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root = new GameObject("Foundation UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasScaler = root.GetComponent<CanvasScaler>();
            canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasScaler.referenceResolution = new Vector2(1280, 720);
            canvasScaler.matchWidthOrHeight = 0.5f;

            safeArea = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
            safeArea.SetParent(root.transform, false);
            Stretch(safeArea);

            eventObject = new GameObject("Foundation EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventObject.transform.SetParent(parent, false);
            var uiInput = eventObject.GetComponent<InputSystemUIInputModule>();
            uiInput.pointerBehavior = UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack;
            uiInput.AssignDefaultActions();

            // =====================================================================
            // MAIN MENU (Indian Open-World Dusk-Indigo & Saffron-Gold Visual Style)
            // =====================================================================
            menu = Panel("Main Menu", new Color(0.05f, 0.07f, 0.11f, 0.98f));
            var menuBanner = Box("Sunset Stripe", menu.transform, new Vector2(0, 0), new Vector2(0, 8),
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Color(0.92f, 0.56f, 0.18f, 1f));
            menuBanner.GetComponent<RectTransform>().offsetMin = new Vector2(0, -8);
            menuBanner.GetComponent<RectTransform>().offsetMax = Vector2.zero;

            var menuCard = Box("Main Menu Card", menu.transform, Vector2.zero, new Vector2(760, 640),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.07f, 0.10f, 0.14f, 0.94f));
            Box("Card Top Trim", menuCard.transform, Vector2.zero, new Vector2(760, 4),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.96f, 0.72f, 0.35f, 1f));

            // Original procedural Sheru Bhai sunset-road emblem (temporary logo asset).
            logoTexture = BuildLogoTexture(128);
            logoSprite = Sprite.Create(logoTexture, new Rect(0, 0, 128, 128), Vector2.one * 0.5f);
            var logoObject = new GameObject("Sheru Bhai Logo", typeof(RectTransform), typeof(Image));
            logoObject.transform.SetParent(menuCard.transform, false);
            var logoRect = logoObject.GetComponent<RectTransform>();
            logoRect.anchorMin = logoRect.anchorMax = logoRect.pivot = new Vector2(0.5f, 0.5f);
            logoRect.anchoredPosition = new Vector2(0, 226); logoRect.sizeDelta = new Vector2(136, 136);
            var logoImage = logoObject.GetComponent<Image>();
            logoImage.sprite = logoSprite; logoImage.preserveAspect = true; logoImage.raycastTarget = false;

            Label(menuCard.transform, "SHERU BHAI", 126, 48, new Color(0.96f, 0.72f, 0.35f, 1f));
            Register(Label(menuCard.transform, Localization.Get("menu.subtitle"), 78, 15, new Color(0.82f, 0.88f, 0.90f, 0.95f)),
                "menu.subtitle", "SAANJH VALLEY · INDIAN OPEN-WORLD LIFE SIMULATOR");

            var leftColumn = new Vector2(-158, 0);
            var rightColumn = new Vector2(158, 0);
            playButton = MenuButton(menuCard.transform, "Play", "menu.play", "Play", leftColumn + new Vector2(0, 16), OnPlayClicked, new Color(0.76f, 0.44f, 0.14f, 0.98f));
            continueButton = MenuButton(menuCard.transform, "Continue", "menu.continue", "Continue", rightColumn + new Vector2(0, 16), game.ContinueGame, new Color(0.16f, 0.42f, 0.32f, 0.98f));
            newGameButton = MenuButton(menuCard.transform, "New Game", "menu.newGame", "New Game", leftColumn + new Vector2(0, -44), OnNewGameClicked, new Color(0.20f, 0.36f, 0.52f, 0.98f));
            menuSettingsButton = MenuButton(menuCard.transform, "Settings", "menu.settings", "Settings", rightColumn + new Vector2(0, -44), OpenSettings, new Color(0.18f, 0.28f, 0.36f, 0.96f));
            languageButton = MenuButton(menuCard.transform, "Language", "menu.language", "Language", leftColumn + new Vector2(0, -104), OpenLanguage, new Color(0.18f, 0.28f, 0.36f, 0.96f));
            creditsButton = MenuButton(menuCard.transform, "Credits", "menu.credits", "Credits", rightColumn + new Vector2(0, -104), OpenCredits, new Color(0.18f, 0.28f, 0.36f, 0.96f));
            aboutButton = MenuButton(menuCard.transform, "About", "menu.about", "About", leftColumn + new Vector2(0, -164), OpenAbout, new Color(0.18f, 0.28f, 0.36f, 0.96f));
            exitButton = MenuButton(menuCard.transform, "Exit", "menu.exit", "Exit", rightColumn + new Vector2(0, -164), game.ExitApplication, new Color(0.40f, 0.16f, 0.14f, 0.96f));
            menuSaveHint = Register(Label(menuCard.transform, "", -226, 15, new Color(0.74f, 0.84f, 0.82f, 0.9f)),
                "menu.hintNew", "No saved journey yet — press Play or New Game to enter Saanjh Valley.");
            menuSaveHint.rectTransform.sizeDelta = new Vector2(700, 44);

            // New Game Confirmation Modal (shown when starting fresh would replace an existing save)
            newGameConfirm = Panel("New Game Confirm", new Color(0.01f, 0.02f, 0.03f, 0.78f));
            var confirmCard = Box("Confirm Card", newGameConfirm.transform, Vector2.zero, new Vector2(620, 300),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.06f, 0.09f, 0.12f, 0.98f));
            Register(Label(confirmCard.transform, Localization.Get("menu.confirmTitle"), 102, 28, new Color(0.96f, 0.72f, 0.35f, 1f)),
                "menu.confirmTitle", "START NEW GAME?");
            var confirmMessage = Label(confirmCard.transform, Localization.Get("menu.confirmMessage"), 22, 17, Color.white);
            confirmMessage.rectTransform.sizeDelta = new Vector2(540, 74);
            Register(confirmMessage, "menu.confirmMessage", "An existing save file was found.\nStarting a new game will replace your previous saved journey.");
            confirmNewGameButton = MenuButton(confirmCard.transform, "Start Fresh", "menu.confirmStart", "Start Fresh", new Vector2(-142, -84), () => { newGameConfirm.SetActive(false); game.NewGame(true); }, new Color(0.74f, 0.36f, 0.14f, 0.98f), 250);
            cancelNewGameButton = MenuButton(confirmCard.transform, "Cancel", "menu.confirmCancel", "Cancel", new Vector2(142, -84), () => newGameConfirm.SetActive(false), new Color(0.22f, 0.28f, 0.32f, 0.96f), 250);
            newGameConfirm.SetActive(false);

            // =====================================================================
            // PAUSE MENU
            // =====================================================================
            pause = Panel("Pause Menu", new Color(0.02f, 0.04f, 0.06f, 0.86f));
            var pauseCard = Box("Pause Card", pause.transform, Vector2.zero, new Vector2(460, 470),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.06f, 0.09f, 0.13f, 0.98f));
            Box("Pause Top Trim", pauseCard.transform, Vector2.zero, new Vector2(460, 4),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.96f, 0.72f, 0.35f, 1f));
            Label(pauseCard.transform, "PAUSED", 184, 36, new Color(0.96f, 0.72f, 0.35f, 1f));
            resumeButton = Button(pauseCard.transform, "Resume", 104, game.TogglePause, new Color(0.16f, 0.44f, 0.30f, 0.98f));
            pauseSettingsButton = Button(pauseCard.transform, "Settings", 34, OpenSettings, new Color(0.18f, 0.28f, 0.36f, 0.96f));
            saveButton = Button(pauseCard.transform, "Save Game", -36, () => { game.SaveGame(); RefreshMenuSaveState(); }, new Color(0.68f, 0.44f, 0.14f, 0.98f));
            loadButton = Button(pauseCard.transform, "Load Save", -106, () => game.LoadGame(), new Color(0.20f, 0.34f, 0.44f, 0.96f));
            mainMenuButton = Button(pauseCard.transform, "Main Menu", -176, game.ReturnToMenu, new Color(0.40f, 0.16f, 0.14f, 0.96f));

            // =====================================================================
            // IN-GAME HUD & OVERLAYS
            // =====================================================================
            hud = new GameObject("HUD", typeof(RectTransform));
            hud.transform.SetParent(safeArea, false); Stretch(hud.GetComponent<RectTransform>());
            mobileHud = new MobileHud(game, hud.transform, font);

            dialoguePanel = new DialoguePanel(safeArea, font, _ => SyncOverlayState());
            shopPanel = new ShopPanel(safeArea, font, _ => SyncOverlayState());
            missionPanel = new MissionPanel(safeArea, font, _ => SyncOverlayState());
            inventoryPanel = new InventoryPanel(safeArea, font, _ => SyncOverlayState());
            missionCompletePanel = new MissionCompletePanel(safeArea, font, _ => SyncOverlayState());
            settingsPanel = new SettingsPanel(game, safeArea, font, _ => SyncOverlayState());
            aboutPanel = new AboutPanel(safeArea, font, _ => SyncOverlayState());
            languagePanel = new LanguagePanel(game, safeArea, font, _ => SyncOverlayState());
            creditsPanel = new CreditsPanel(safeArea, font, _ => SyncOverlayState());

            message = Label(safeArea, "", 250, 19, Color.white);
            message.rectTransform.sizeDelta = new Vector2(680, 72);

            game.StateChanged += Refresh;
            game.UserSettings.Changed += RefreshLocalizedText;
            game.Missions.MissionCompleted += OnMissionCompleted;
            game.Missions.MissionFailed += OnMissionFailed;
            RefreshLocalizedText();
        }

        private void OnPlayClicked()
        {
            if (game.HasSave()) newGameConfirm.SetActive(true);
            else game.NewGame(false);
        }

        private void OnNewGameClicked()
        {
            if (game.HasSave()) newGameConfirm.SetActive(true);
            else game.NewGame(false);
        }

        public void OpenDialogue(DialogueSession session)
        {
            if (session == null) return;
            CloseSecondaryOverlays();
            dialoguePanel.Open(session);
        }

        public void OpenShop(ShopCatalog catalog, PlayerInventory inventory, Action onClosed = null)
        {
            if (catalog == null) return;
            CloseSecondaryOverlays();
            if (dialoguePanel.IsOpen) dialoguePanel.Close();
            float discount = game.Progression != null && catalog.shopId == "peepalgaon.kirana"
                ? game.Progression.KiranaDiscountFraction
                : 0f;
            shopPanel.Open(catalog, game.Economy, inventory, game.Needs, onClosed, discount);
        }

        public void OpenMissions()
        {
            if (game.State != GameState.Playing) return;
            CloseSecondaryOverlays();
            if (dialoguePanel.IsOpen) dialoguePanel.Close();
            if (shopPanel.IsOpen) shopPanel.Close();
            missionPanel.Open(game.Missions, game.Progression, game.Economy);
        }

        public void OpenInventory()
        {
            if (game.State != GameState.Playing) return;
            CloseSecondaryOverlays();
            if (dialoguePanel.IsOpen) dialoguePanel.Close();
            if (shopPanel.IsOpen) shopPanel.Close();
            var inv = game.Players.Current != null ? game.Players.Current.GetComponent<PlayerInventory>() : null;
            inventoryPanel.Open(inv, game.Needs);
        }

        public void OpenSettings()
        {
            if (aboutPanel.IsOpen) aboutPanel.Close();
            if (languagePanel.IsOpen) languagePanel.Close();
            if (creditsPanel.IsOpen) creditsPanel.Close();
            settingsPanel.Open();
        }

        public void OpenAbout()
        {
            if (settingsPanel.IsOpen) settingsPanel.Close();
            if (languagePanel.IsOpen) languagePanel.Close();
            if (creditsPanel.IsOpen) creditsPanel.Close();
            aboutPanel.Open();
        }

        public void OpenLanguage()
        {
            if (settingsPanel.IsOpen) settingsPanel.Close();
            if (aboutPanel.IsOpen) aboutPanel.Close();
            if (creditsPanel.IsOpen) creditsPanel.Close();
            languagePanel.Open();
        }

        public void OpenCredits()
        {
            if (settingsPanel.IsOpen) settingsPanel.Close();
            if (aboutPanel.IsOpen) aboutPanel.Close();
            if (languagePanel.IsOpen) languagePanel.Close();
            creditsPanel.Open();
        }

        public void CloseOverlays()
        {
            pendingCompletion = null;
            if (newGameConfirm != null && newGameConfirm.activeSelf) newGameConfirm.SetActive(false);
            if (dialoguePanel.IsOpen) dialoguePanel.Close();
            if (shopPanel.IsOpen) shopPanel.Close();
            if (missionPanel.IsOpen) missionPanel.Close();
            if (inventoryPanel.IsOpen) inventoryPanel.Close();
            if (missionCompletePanel.IsOpen) missionCompletePanel.Close();
            if (settingsPanel.IsOpen) settingsPanel.Close();
            if (aboutPanel.IsOpen) aboutPanel.Close();
            if (languagePanel.IsOpen) languagePanel.Close();
            if (creditsPanel.IsOpen) creditsPanel.Close();
            SyncOverlayState();
        }

        private void CloseSecondaryOverlays()
        {
            if (missionPanel.IsOpen) missionPanel.Close();
            if (inventoryPanel.IsOpen) inventoryPanel.Close();
            if (missionCompletePanel.IsOpen) missionCompletePanel.Close();
            if (settingsPanel.IsOpen) settingsPanel.Close();
            if (aboutPanel.IsOpen) aboutPanel.Close();
            if (languagePanel.IsOpen) languagePanel.Close();
            if (creditsPanel.IsOpen) creditsPanel.Close();
        }

        private void OnMissionCompleted(MissionCompletionRecord record)
        {
            if (record == null || game.State != GameState.Playing) return;
            if (dialoguePanel.IsOpen || shopPanel.IsOpen)
            {
                pendingCompletion = record;
                return;
            }
            CloseSecondaryOverlays();
            missionCompletePanel.Show(record, game.Progression);
        }

        private void OnMissionFailed(MissionDefinition def, string reason)
        {
            if (def == null) return;
            ShowMessage("Mission failed: " + def.title + " — " + reason);
            if (missionPanel.IsOpen) missionPanel.Refresh();
        }

        private void SyncOverlayState()
        {
            if (pendingCompletion != null && !dialoguePanel.IsOpen && !shopPanel.IsOpen && game.State == GameState.Playing)
            {
                var queued = pendingCompletion;
                pendingCompletion = null;
                missionCompletePanel.Show(queued, game.Progression);
            }
            game.Input.SetUiOverlayOpen(IsOverlayOpen);
        }

        public void RefreshMenuSaveState()
        {
            bool hasSave = game.HasSave();
            if (continueButton != null)
            {
                continueButton.interactable = hasSave;
                continueButton.GetComponent<Image>().color = hasSave
                    ? new Color(0.16f, 0.44f, 0.30f, 0.98f)
                    : new Color(0.18f, 0.22f, 0.24f, 0.65f);
            }
            if (loadButton != null)
            {
                loadButton.interactable = hasSave;
                loadButton.GetComponent<Image>().color = hasSave
                    ? new Color(0.20f, 0.34f, 0.44f, 0.96f)
                    : new Color(0.18f, 0.22f, 0.24f, 0.65f);
            }
            if (menuSaveHint != null)
            {
                string key = hasSave ? "menu.hintSaved" : "menu.hintNew";
                menuSaveHint.text = Localization.Get(key, hasSave
                    ? "Saved journey found — Play continues it, or start a New Game."
                    : "No saved journey yet — press Play or New Game to enter Saanjh Valley.");
                var entry = localized.Find(item => item.target == menuSaveHint);
                if (entry != null) entry.key = key;
            }
        }

        public void RefreshLocalizedText()
        {
            foreach (var entry in localized)
            {
                if (entry.target == null || string.IsNullOrEmpty(entry.key)) continue;
                string value = Localization.Get(entry.key, entry.fallback);
                entry.target.text = entry.uppercase ? value.ToUpperInvariant() : value;
            }
            RefreshMenuSaveState();
            languagePanel?.Refresh();
            creditsPanel?.Refresh();
        }

        private Text Register(Text target, string key, string fallback, bool uppercase = false)
        {
            localized.Add(new LocalizedText { target = target, key = key, fallback = fallback, uppercase = uppercase });
            return target;
        }

        private Button MenuButton(Transform parent, string name, string key, string fallback, Vector2 position,
            UnityEngine.Events.UnityAction action, Color tint, float width = 292f)
        {
            return ButtonAt(parent, name, key, fallback, position, new Vector2(width, 52), action, tint);
        }

        private Button ButtonAt(Transform parent, string name, string key, string fallback, Vector2 position,
            Vector2 size, UnityEngine.Events.UnityAction action, Color tint)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = size; rect.anchoredPosition = position;
            obj.GetComponent<Image>().color = tint;
            var button = obj.GetComponent<Button>(); button.targetGraphic = obj.GetComponent<Image>();
            button.onClick.AddListener(action);
            var label = Label(obj.transform, Localization.Get(key, fallback).ToUpperInvariant(), 0, 22, Color.white);
            label.rectTransform.sizeDelta = size;
            Register(label, key, fallback, true);
            return button;
        }

        private GameObject Panel(string name, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(safeArea, false); Stretch(panel.GetComponent<RectTransform>());
            panel.GetComponent<Image>().color = color;
            return panel;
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

        private Text Label(Transform parent, string text, float y, int size, Color color)
        {
            var obj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(520, 64); rect.anchoredPosition = new Vector2(0, y);
            var label = obj.GetComponent<Text>();
            label.font = font; label.text = text; label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter; label.color = color; label.raycastTarget = false;
            return label;
        }

        private Button Button(Transform parent, string title, float y, UnityEngine.Events.UnityAction action, Color tint)
        {
            var obj = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(320, 54); rect.anchoredPosition = new Vector2(0, y);
            obj.GetComponent<Image>().color = tint;
            var button = obj.GetComponent<Button>(); button.targetGraphic = obj.GetComponent<Image>();
            button.onClick.AddListener(action);
            var label = Label(obj.transform, title.ToUpperInvariant(), 0, 22, Color.white);
            label.rectTransform.sizeDelta = rect.sizeDelta;
            return button;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        // Original procedural Sheru Bhai emblem: dusk-indigo to saffron sky, setting sun,
        // valley land and the highway to Saanjh Bazaar. Temporary placeholder logo asset.
        private static Texture2D BuildLogoTexture(int size)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Sheru Bhai Logo",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            var skyTop = new Color(0.09f, 0.13f, 0.27f);
            var skyLow = new Color(0.91f, 0.53f, 0.19f);
            var sunCore = new Color(1f, 0.92f, 0.58f);
            var sunEdge = new Color(0.97f, 0.69f, 0.25f);
            var landTop = new Color(0.14f, 0.20f, 0.14f);
            var landBottom = new Color(0.08f, 0.12f, 0.09f);
            var road = new Color(0.20f, 0.22f, 0.25f);
            var dash = new Color(0.95f, 0.78f, 0.42f);
            const float horizon = 0.60f, sunCx = 0.5f, sunCy = 0.42f, sunR = 0.24f;
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    Color c;
                    if (v >= horizon)
                    {
                        float t = Mathf.InverseLerp(horizon, 1f, v);
                        c = Color.Lerp(skyLow, skyTop, t * t);
                        float dx = u - sunCx, dy = v - sunCy;
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / sunR;
                        if (d < 1f) c = Color.Lerp(sunCore, sunEdge, d);
                        else if (d < 1.7f) c = Color.Lerp(c, sunEdge, Mathf.Clamp01(1f - (d - 1f) / 0.7f) * 0.35f);
                    }
                    else
                    {
                        float t = v / horizon;
                        c = Color.Lerp(landBottom, landTop, t);
                        float roadHalf = 0.035f + 0.20f * Mathf.Pow(1f - t, 1.4f);
                        float dx = Mathf.Abs(u - 0.5f);
                        if (dx < roadHalf)
                        {
                            c = road;
                            if (dx < roadHalf * 0.16f && Mathf.Repeat(t * 5.5f, 1f) < 0.55f) c = dash;
                        }
                    }
                    pixels[y * size + x] = c;
                }
            }
            float corner = size * 0.14f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float px = Mathf.Min(x + 0.5f, size - x - 0.5f), py = Mathf.Min(y + 0.5f, size - y - 0.5f);
                float cx = Mathf.Min(px, corner), cy = Mathf.Min(py, corner);
                float dd = Mathf.Sqrt((corner - cx) * (corner - cx) + (corner - cy) * (corner - cy));
                var col = pixels[y * size + x];
                col.a = (byte)(Mathf.Clamp01(corner - dd) * 255f);
                pixels[y * size + x] = col;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private void Refresh(GameState state)
        {
            if (state != GameState.Playing) CloseOverlays();
            menu.SetActive(state == GameState.MainMenu);
            pause.SetActive(state == GameState.Paused);
            hud.SetActive(state == GameState.Playing);
            RefreshMenuSaveState();
        }

        public void ShowMessage(string text) { message.text = text; messageUntil = Time.unscaledTime + 6f; }

        public void Tick()
        {
            ApplySafeArea(Screen.safeArea, Screen.width, Screen.height);
            mobileHud.Tick();
            if (Time.unscaledTime > messageUntil) message.text = "";
        }

        public void ApplySafeArea(Rect area, int screenWidth, int screenHeight)
        {
            if (screenWidth <= 0 || screenHeight <= 0) return;
            safeArea.anchorMin = new Vector2(Mathf.Clamp01(area.xMin / screenWidth), Mathf.Clamp01(area.yMin / screenHeight));
            safeArea.anchorMax = new Vector2(Mathf.Clamp01(area.xMax / screenWidth), Mathf.Clamp01(area.yMax / screenHeight));
            // Adapt match factor smoothly between portrait/tall and wide Android screens.
            float aspect = (float)screenWidth / screenHeight;
            canvasScaler.matchWidthOrHeight = aspect >= 1.6f ? 0.65f : 0.45f;
        }

        public void Dispose()
        {
            game.StateChanged -= Refresh;
            game.UserSettings.Changed -= RefreshLocalizedText;
            if (game.Missions != null)
            {
                game.Missions.MissionCompleted -= OnMissionCompleted;
                game.Missions.MissionFailed -= OnMissionFailed;
            }
            mobileHud.Dispose();
            inventoryPanel.Dispose();
            if (logoSprite != null) UnityEngine.Object.Destroy(logoSprite);
            if (logoTexture != null) UnityEngine.Object.Destroy(logoTexture);
            if (root != null) UnityEngine.Object.Destroy(root);
            if (eventObject != null) UnityEngine.Object.Destroy(eventObject);
        }
    }
}
