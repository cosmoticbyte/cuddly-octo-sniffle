using System;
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
        private readonly Button playButton, continueButton, menuSettingsButton, aboutButton, exitButton;
        private readonly Button confirmNewGameButton, cancelNewGameButton;
        private readonly Button resumeButton, pauseSettingsButton, saveButton, loadButton, mainMenuButton;
        private readonly Font font;
        private readonly GameObject eventObject;
        private MissionCompletionRecord pendingCompletion;
        private float messageUntil;

        public CanvasScaler Scaler => canvasScaler;
        public RectTransform SafeAreaRect => safeArea;
        public DialoguePanel Dialogue => dialoguePanel;
        public ShopPanel Shop => shopPanel;
        public MissionPanel Missions => missionPanel;
        public MissionCompletePanel MissionComplete => missionCompletePanel;
        public InventoryPanel Inventory => inventoryPanel;
        public SettingsPanel Settings => settingsPanel;
        public AboutPanel About => aboutPanel;
        public MobileHud Hud => mobileHud;

        public Button PlayButton => playButton;
        public Button ContinueButton => continueButton;
        public Button MenuSettingsButton => menuSettingsButton;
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
            || missionCompletePanel.IsOpen || inventoryPanel.IsOpen || settingsPanel.IsOpen || aboutPanel.IsOpen;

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

            var menuCard = Box("Main Menu Card", menu.transform, Vector2.zero, new Vector2(560, 560),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.07f, 0.10f, 0.14f, 0.94f));
            Box("Card Top Trim", menuCard.transform, Vector2.zero, new Vector2(560, 4),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.96f, 0.72f, 0.35f, 1f));

            Label(menuCard.transform, "SHERU BHAI", 220, 52, new Color(0.96f, 0.72f, 0.35f, 1f));
            Label(menuCard.transform, "SAANJH VALLEY · INDIAN OPEN-WORLD LIFE SIMULATOR", 174, 16, new Color(0.82f, 0.88f, 0.90f, 0.95f));

            playButton = Button(menuCard.transform, "Play", 96, OnPlayClicked, new Color(0.76f, 0.44f, 0.14f, 0.98f));
            continueButton = Button(menuCard.transform, "Continue", 24, game.ContinueGame, new Color(0.16f, 0.42f, 0.32f, 0.98f));
            menuSettingsButton = Button(menuCard.transform, "Settings", -48, OpenSettings, new Color(0.18f, 0.28f, 0.36f, 0.96f));
            aboutButton = Button(menuCard.transform, "About", -120, OpenAbout, new Color(0.18f, 0.28f, 0.36f, 0.96f));
            exitButton = Button(menuCard.transform, "Exit", -192, game.ExitApplication, new Color(0.40f, 0.16f, 0.14f, 0.96f));
            menuSaveHint = Label(menuCard.transform, "", -246, 15, new Color(0.74f, 0.84f, 0.82f, 0.9f));

            // New Game Confirmation Modal (shown when clicking Play with an existing save)
            newGameConfirm = Panel("New Game Confirm", new Color(0.01f, 0.02f, 0.03f, 0.78f));
            var confirmCard = Box("Confirm Card", newGameConfirm.transform, Vector2.zero, new Vector2(560, 260),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.06f, 0.09f, 0.12f, 0.98f));
            Label(confirmCard.transform, "START NEW GAME?", 82, 28, new Color(0.96f, 0.72f, 0.35f, 1f));
            var confirmMsg = Label(confirmCard.transform, "An existing save file was found.\nStarting a new game will replace your previous saved journey.", 18, 17, Color.white);
            confirmMsg.rectTransform.sizeDelta = new Vector2(500, 64);
            confirmNewGameButton = Button(confirmCard.transform, "Start Fresh", -56, () => { newGameConfirm.SetActive(false); game.NewGame(true); }, new Color(0.74f, 0.36f, 0.14f, 0.98f));
            cancelNewGameButton = Button(confirmCard.transform, "Cancel", -114, () => newGameConfirm.SetActive(false), new Color(0.22f, 0.28f, 0.32f, 0.96f));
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

            message = Label(safeArea, "", 250, 19, Color.white);
            message.rectTransform.sizeDelta = new Vector2(680, 72);

            game.StateChanged += Refresh;
            game.Missions.MissionCompleted += OnMissionCompleted;
            game.Missions.MissionFailed += OnMissionFailed;
            RefreshMenuSaveState();
        }

        private void OnPlayClicked()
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
            settingsPanel.Open();
        }

        public void OpenAbout()
        {
            if (settingsPanel.IsOpen) settingsPanel.Close();
            aboutPanel.Open();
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
            SyncOverlayState();
        }

        private void CloseSecondaryOverlays()
        {
            if (missionPanel.IsOpen) missionPanel.Close();
            if (inventoryPanel.IsOpen) inventoryPanel.Close();
            if (missionCompletePanel.IsOpen) missionCompletePanel.Close();
            if (settingsPanel.IsOpen) settingsPanel.Close();
            if (aboutPanel.IsOpen) aboutPanel.Close();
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
                menuSaveHint.text = hasSave ? "Saved journey available — tap Continue to resume." : "No saved journey yet — tap Play to enter Saanjh Valley.";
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
            if (game.Missions != null)
            {
                game.Missions.MissionCompleted -= OnMissionCompleted;
                game.Missions.MissionFailed -= OnMissionFailed;
            }
            mobileHud.Dispose();
            inventoryPanel.Dispose();
            if (root != null) UnityEngine.Object.Destroy(root);
            if (eventObject != null) UnityEngine.Object.Destroy(eventObject);
        }
    }
}
