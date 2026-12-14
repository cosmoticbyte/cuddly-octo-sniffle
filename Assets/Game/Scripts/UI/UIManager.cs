using System;
using SheruBhai.Core;
using SheruBhai.Economy;
using SheruBhai.Inventory;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class UIManager : IDisposable
    {
        private readonly GameManager game;
        private readonly GameObject root, menu, pause, hud;
        private readonly RectTransform safeArea;
        private readonly Text message;
        private readonly MobileHud mobileHud;
        private readonly DialoguePanel dialoguePanel;
        private readonly ShopPanel shopPanel;
        private readonly Font font;
        private readonly GameObject eventObject;
        private float messageUntil;
        public DialoguePanel Dialogue => dialoguePanel;
        public ShopPanel Shop => shopPanel;
        public bool IsOverlayOpen => dialoguePanel.IsOpen || shopPanel.IsOpen;
        public UIManager(GameManager game, Transform parent)
        {
            this.game = game;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            root = new GameObject("Foundation UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(parent, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            safeArea = new GameObject("Safe Area", typeof(RectTransform)).GetComponent<RectTransform>();
            safeArea.SetParent(root.transform, false);
            Stretch(safeArea);
            eventObject = new GameObject("Foundation EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventObject.transform.SetParent(parent, false);
            var uiInput = eventObject.GetComponent<InputSystemUIInputModule>();
            uiInput.pointerBehavior = UIPointerBehavior.SingleMouseOrPenButMultiTouchAndTrack;
            uiInput.AssignDefaultActions();
            menu = Panel("Main Menu");
            Label(menu.transform, "SHERU BHAI", 170, 48);
            Label(menu.transform, "An original Indian life simulator", 110, 24);
            Button(menu.transform, "New Game", 30, game.NewGame);
            Button(menu.transform, "Continue Save", -45, game.ContinueGame);
            Label(menu.transform, "Explore on foot. Talk, shop and try the controls practice point.", -145, 20);
            pause = Panel("Pause Menu");
            Label(pause.transform, "PAUSED", 160, 42);
            Button(pause.transform, "Resume", 65, game.TogglePause);
            Button(pause.transform, "Save Progress", -10, () => game.SaveGame());
            Button(pause.transform, "Main Menu", -85, game.ReturnToMenu);
            Button(pause.transform, "Camera sensitivity +", -160, () => AdjustSensitivity(0.15f));
            Button(pause.transform, "Camera sensitivity -", -235, () => AdjustSensitivity(-0.15f));
            hud = new GameObject("HUD", typeof(RectTransform));
            hud.transform.SetParent(safeArea, false); Stretch(hud.GetComponent<RectTransform>());
            mobileHud = new MobileHud(game, hud.transform, font);
            dialoguePanel = new DialoguePanel(safeArea, font, _ => SyncOverlayState());
            shopPanel = new ShopPanel(safeArea, font, _ => SyncOverlayState());
            message = Label(safeArea, "", 250, 19);
            message.rectTransform.sizeDelta = new Vector2(650, 80);
            game.StateChanged += Refresh;
        }
        public void OpenDialogue(DialogueSession session)
        {
            if (session == null) return;
            if (shopPanel.IsOpen) shopPanel.Close();
            dialoguePanel.Open(session);
        }
        public void OpenShop(ShopCatalog catalog, PlayerInventory inventory, Action onClosed = null)
        {
            if (catalog == null) return;
            if (dialoguePanel.IsOpen) dialoguePanel.Close();
            shopPanel.Open(catalog, game.Economy, inventory, game.Needs, onClosed);
        }
        public void CloseOverlays()
        {
            if (dialoguePanel.IsOpen) dialoguePanel.Close();
            if (shopPanel.IsOpen) shopPanel.Close();
            SyncOverlayState();
        }
        private void SyncOverlayState() => game.Input.SetUiOverlayOpen(IsOverlayOpen);
        private GameObject Panel(string name)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(safeArea, false); Stretch(panel.GetComponent<RectTransform>());
            panel.GetComponent<Image>().color = new Color(0.035f, 0.06f, 0.08f, 0.96f);
            return panel;
        }
        private Text Label(Transform parent, string text, float y, int size)
        {
            var obj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1100, 64); rect.anchoredPosition = new Vector2(0, y);
            var label = obj.GetComponent<Text>();
            label.font = font; label.text = text; label.fontSize = size;
            label.alignment = TextAnchor.MiddleCenter; label.color = Color.white; label.raycastTarget = false;
            return label;
        }
        private void Button(Transform parent, string title, float y, UnityEngine.Events.UnityAction action)
        {
            var obj = new GameObject(title, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(320, 60); rect.anchoredPosition = new Vector2(0, y);
            obj.GetComponent<Image>().color = new Color(0.18f, 0.32f, 0.3f);
            var button = obj.GetComponent<Button>(); button.targetGraphic = obj.GetComponent<Image>();
            button.onClick.AddListener(action);
            var label = Label(obj.transform, title, 0, 25);
            label.rectTransform.sizeDelta = rect.sizeDelta;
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
        }
        public void ShowMessage(string text) { message.text = text; messageUntil = Time.unscaledTime + 6f; }
        public void Tick()
        {
            Rect area = Screen.safeArea;
            if (Screen.width > 0 && Screen.height > 0)
            {
                safeArea.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
                safeArea.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            }
            mobileHud.Tick();
            if (Time.unscaledTime > messageUntil) message.text = "";
        }
        private void AdjustSensitivity(float amount)
        {
            game.Input.LookSensitivity = Mathf.Clamp(game.Input.LookSensitivity + amount, 0.3f, 3f);
            PlayerPrefs.SetFloat("CameraSensitivity", game.Input.LookSensitivity);
            PlayerPrefs.Save();
            ShowMessage("Camera sensitivity: " + game.Input.LookSensitivity.ToString("0.00"));
        }
        public void Dispose()
        {
            game.StateChanged -= Refresh;
            mobileHud.Dispose();
            if (root != null) UnityEngine.Object.Destroy(root);
            if (eventObject != null) UnityEngine.Object.Destroy(eventObject);
        }
    }
}
