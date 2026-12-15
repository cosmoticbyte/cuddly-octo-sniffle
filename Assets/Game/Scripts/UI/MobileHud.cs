using System;
using SheruBhai.Core;
using SheruBhai.Economy;
using SheruBhai.Interaction;
using SheruBhai.Mission;
using SheruBhai.NPC;
using SheruBhai.Player;
using SheruBhai.Vehicle;
using SheruBhai.World;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class MobileHud : IDisposable
    {
        private readonly GameManager game;
        private readonly Transform root;
        private readonly Font font;
        private readonly Sprite circle, rounded;
        private readonly Texture2D circleTexture, roundedTexture;
        private readonly GameObject onFootGroup, vehicleGroup, objectiveCard;
        private readonly Text wallet, needsText, prompt, movement;
        private readonly Text objectiveTitleText, objectiveBodyText;
        private readonly Button missionsButton, inventoryButton;
        private readonly MiniMapWidget miniMap;
        private readonly Text speedText, vehicleStatusText, vehicleTitleText;
        private readonly RectTransform speedBarFill;
        private readonly Image interactImage, engineImage;
        private readonly Color panel = new Color(0.035f, 0.07f, 0.08f, 0.73f);
        private readonly Color accent = new Color(0.96f, 0.72f, 0.35f, 0.95f);
        private readonly Color gasTint = new Color(0.14f, 0.42f, 0.24f, 0.86f);
        private readonly Color brakeTint = new Color(0.50f, 0.14f, 0.12f, 0.86f);
        private Transform player;
        private PlayerInteractor interactor;
        private PlayerMotor motor;
        private WorldBootstrap world;
        private NpcController cachedMarkerNpc;
        private string cachedMarkerNpcId;
        private float nextSlowHudTick;
        private int lastBalance = int.MinValue, lastMinute = -1, lastEnergy = -1, lastHunger = -1, lastThirst = -1;
        private const float SpeedBarMaxWidth = 244f;

        public Button MissionsButton => missionsButton;
        public Button InventoryButton => inventoryButton;
        public MiniMapWidget MiniMap => miniMap;
        public string WalletDisplayText => wallet.text;
        public string ObjectiveDisplayText => objectiveBodyText.text;

        public MobileHud(GameManager owner, Transform parent, Font uiFont)
        {
            game = owner; root = parent; font = uiFont;
            circleTexture = Shape(true); roundedTexture = Shape(false);
            circle = Sprite.Create(circleTexture, new Rect(0, 0, 64, 64), Vector2.one * 0.5f);
            rounded = Sprite.Create(roundedTexture, new Rect(0, 0, 64, 64), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 16);

            // First sibling: actions/pause/joystick/vehicle buttons sit above the look surface in raycast order.
            var look = Image("Look area", root, Vector2.zero, Vector2.zero, new Vector2(0.45f, 0), Vector2.one, Color.clear, null);
            look.rectTransform.offsetMin = look.rectTransform.offsetMax = Vector2.zero;
            look.gameObject.AddComponent<TouchControlSurface>().Bind(game.Input, TouchControlKind.Look);

            var title = Image("Identity", root, new Vector2(28, -20), new Vector2(296, 98), new Vector2(0, 1), new Vector2(0, 1), panel, rounded);
            title.rectTransform.pivot = new Vector2(0, 1);
            Text(title.transform, "SHERU BHAI", new Vector2(14, -8), new Vector2(268, 26), 21, accent, new Vector2(0, 1), TextAnchor.MiddleLeft);
            wallet = Text(title.transform, "", new Vector2(14, -36), new Vector2(268, 24), 17, Color.white, new Vector2(0, 1), TextAnchor.MiddleLeft);
            needsText = Text(title.transform, "", new Vector2(14, -64), new Vector2(268, 22), 14, new Color(0.78f, 0.90f, 0.86f, 0.95f), new Vector2(0, 1), TextAnchor.MiddleLeft);

            // Top-center Current Objective Tracker
            var objBg = Image("Objective Tracker", root, new Vector2(0, -20), new Vector2(450, 74), new Vector2(0.5f, 1), new Vector2(0.5f, 1), panel, rounded);
            objBg.rectTransform.pivot = new Vector2(0.5f, 1);
            objBg.raycastTarget = false;
            objectiveCard = objBg.gameObject;
            objectiveTitleText = Text(objBg.transform, "", new Vector2(14, -8), new Vector2(422, 22), 15, accent, new Vector2(0, 1), TextAnchor.MiddleLeft);
            objectiveBodyText = Text(objBg.transform, "", new Vector2(14, -34), new Vector2(422, 34), 14, Color.white, new Vector2(0, 1), TextAnchor.UpperLeft);
            objectiveBodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            objectiveCard.SetActive(false);

            // On-foot control group (active when walking; hidden while riding)
            onFootGroup = Group("OnFootControls");
            var joystick = Image("Move joystick", onFootGroup.transform, new Vector2(140, 142), new Vector2(180, 180), Vector2.zero, Vector2.zero, panel, circle);
            var ring = Image("Joystick ring", joystick.transform, Vector2.zero, new Vector2(142, 142), Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(1, 1, 1, 0.06f), circle);
            ring.raycastTarget = false;
            var knob = Image("Joystick knob", joystick.transform, Vector2.zero, new Vector2(64, 64), Vector2.one * 0.5f, Vector2.one * 0.5f, accent, circle);
            knob.raycastTarget = false;
            joystick.gameObject.AddComponent<TouchControlSurface>().Bind(game.Input, TouchControlKind.Joystick, knob.rectTransform);
            movement = Text(onFootGroup.transform, "WALK / RUN", new Vector2(40, 26), new Vector2(240, 25), 16, Color.white, Vector2.zero, TextAnchor.MiddleCenter);
            Action(onFootGroup.transform, "Jump", "JUMP", new Vector2(-82, 104), 100, TouchControlKind.Jump, panel);
            Action(onFootGroup.transform, "Run", "RUN", new Vector2(-207, 190), 90, TouchControlKind.Run, panel);
            Action(onFootGroup.transform, "Sprint", "SPRINT\nHOLD", new Vector2(-207, 78), 90, TouchControlKind.Sprint, panel);
            interactImage = Action(onFootGroup.transform, "Interact", "USE", new Vector2(-95, 236), 88, TouchControlKind.Interact, panel);

            // Vehicle driving control & speedometer group (active ONLY while riding)
            vehicleGroup = Group("VehicleControls");
            VehicleButton(vehicleGroup.transform, "Steer Left", "< LEFT", new Vector2(96, 114), new Vector2(124, 104), Vector2.zero, TouchControlKind.VehicleSteerLeft, panel);
            VehicleButton(vehicleGroup.transform, "Steer Right", "RIGHT >", new Vector2(236, 114), new Vector2(124, 104), Vector2.zero, TouchControlKind.VehicleSteerRight, panel);
            VehicleButton(vehicleGroup.transform, "Accelerator", "GAS", new Vector2(-88, 122), new Vector2(118, 126), new Vector2(1, 0), TouchControlKind.VehicleGas, gasTint);
            VehicleButton(vehicleGroup.transform, "Brake", "BRAKE\nREV", new Vector2(-224, 106), new Vector2(118, 96), new Vector2(1, 0), TouchControlKind.VehicleBrake, brakeTint);
            VehicleButton(vehicleGroup.transform, "Exit Vehicle", "EXIT", new Vector2(-88, 256), new Vector2(104, 64), new Vector2(1, 0), TouchControlKind.VehicleExit, panel);
            engineImage = VehicleButton(vehicleGroup.transform, "Engine Toggle", "ENGINE", new Vector2(-214, 256), new Vector2(114, 64), new Vector2(1, 0), TouchControlKind.VehicleEngine, panel);

            var dash = Image("Vehicle Dashboard", vehicleGroup.transform, new Vector2(0, 72), new Vector2(290, 104), new Vector2(0.5f, 0), new Vector2(0.5f, 0), panel, rounded);
            dash.raycastTarget = false;
            vehicleTitleText = Text(dash.transform, "RAAHI 125", new Vector2(0, -10), new Vector2(268, 22), 14, accent, new Vector2(0.5f, 1), TextAnchor.MiddleCenter);
            speedText = Text(dash.transform, "0 km/h", new Vector2(0, -32), new Vector2(268, 34), 28, Color.white, new Vector2(0.5f, 1), TextAnchor.MiddleCenter);
            var barBg = Image("Speed bar bg", dash.transform, new Vector2(0, -68), new Vector2(SpeedBarMaxWidth, 8), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(1, 1, 1, 0.14f), rounded);
            barBg.raycastTarget = false;
            var barFill = Image("Speed bar fill", barBg.transform, Vector2.zero, new Vector2(0, 8), new Vector2(0, 0.5f), new Vector2(0, 0.5f), accent, rounded);
            barFill.rectTransform.pivot = new Vector2(0, 0.5f);
            barFill.raycastTarget = false;
            speedBarFill = barFill.rectTransform;
            vehicleStatusText = Text(dash.transform, "ENGINE OFF", new Vector2(0, -80), new Vector2(272, 22), 14, Color.white, new Vector2(0.5f, 1), TextAnchor.MiddleCenter);
            vehicleGroup.SetActive(false);

            Text(root, "DRAG TO LOOK · PINCH TO ZOOM", new Vector2(-240, 330), new Vector2(340, 24), 14, new Color(1, 1, 1, 0.48f), new Vector2(1, 0), TextAnchor.MiddleCenter);
            var promptPanel = Image("Interaction prompt", root, new Vector2(0, 156), new Vector2(460, 44), new Vector2(0.5f, 0), new Vector2(0.5f, 0), panel, rounded);
            promptPanel.raycastTarget = false;
            prompt = Text(promptPanel.transform, "", Vector2.zero, new Vector2(444, 40), 18, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);
            var bagImg = Image("Inventory Button", root, new Vector2(-282, -50), new Vector2(102, 54), Vector2.one, Vector2.one, panel, rounded);
            inventoryButton = bagImg.gameObject.AddComponent<Button>(); inventoryButton.targetGraphic = bagImg;
            inventoryButton.onClick.AddListener(() => game.UI?.OpenInventory());
            Text(bagImg.transform, "BAG", Vector2.zero, new Vector2(98, 48), 16, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);

            var jobsImg = Image("Missions Button", root, new Vector2(-156, -50), new Vector2(124, 54), Vector2.one, Vector2.one, panel, rounded);
            missionsButton = jobsImg.gameObject.AddComponent<Button>(); missionsButton.targetGraphic = jobsImg;
            missionsButton.onClick.AddListener(() => game.UI?.OpenMissions());
            Text(jobsImg.transform, "MISSIONS", Vector2.zero, new Vector2(120, 48), 16, accent, Vector2.one * 0.5f, TextAnchor.MiddleCenter);

            var pause = Image("Pause", root, new Vector2(-52, -50), new Vector2(64, 54), Vector2.one, Vector2.one, panel, rounded);
            var button = pause.gameObject.AddComponent<Button>(); button.targetGraphic = pause;
            button.onClick.AddListener(game.TogglePause);
            Text(pause.transform, "II", Vector2.zero, new Vector2(60, 48), 25, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);

            miniMap = new MiniMapWidget(root, font);
        }

        private GameObject Group(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return go;
        }

        private Image Action(Transform parent, string name, string label, Vector2 position, float size, TouchControlKind kind, Color tint)
        {
            var image = Image(name, parent, position, Vector2.one * size, new Vector2(1, 0), new Vector2(1, 0), tint, circle);
            image.gameObject.AddComponent<TouchControlSurface>().Bind(game.Input, kind);
            Text(image.transform, label, Vector2.zero, new Vector2(size - 6, size - 8), 17, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);
            return image;
        }

        private Image VehicleButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Vector2 anchor, TouchControlKind kind, Color tint)
        {
            var image = Image(name, parent, position, size, anchor, anchor, tint, rounded);
            image.gameObject.AddComponent<TouchControlSurface>().Bind(game.Input, kind);
            Text(image.transform, label, Vector2.zero, new Vector2(size.x - 8, size.y - 8), 19, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);
            return image;
        }

        private static Image Image(string name, Transform parent, Vector2 position, Vector2 size, Vector2 min, Vector2 max, Color color, Sprite sprite)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
            var image = obj.GetComponent<Image>(); var rect = image.rectTransform;
            rect.anchorMin = min; rect.anchorMax = max; rect.anchoredPosition = position; rect.sizeDelta = size;
            image.color = color; image.sprite = sprite;
            if (sprite != null && sprite.border != Vector4.zero) image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        private Text Text(Transform parent, string value, Vector2 position, Vector2 size, int fontSize, Color color, Vector2 anchor, TextAnchor alignment)
        {
            var obj = new GameObject("Label", typeof(RectTransform), typeof(Text)); obj.transform.SetParent(parent, false);
            var text = obj.GetComponent<Text>(); text.rectTransform.anchorMin = text.rectTransform.anchorMax = anchor;
            text.rectTransform.pivot = anchor; text.rectTransform.anchoredPosition = position; text.rectTransform.sizeDelta = size;
            text.font = font; text.text = value; text.fontSize = fontSize; text.color = color; text.alignment = alignment; text.raycastTarget = false;
            return text;
        }

        private static Texture2D Shape(bool circular)
        {
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false) { name = "Original HUD shape", filterMode = FilterMode.Bilinear };
            var pixels = new Color32[64 * 64];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                float dx = Mathf.Abs(x - 31.5f), dy = Mathf.Abs(y - 31.5f);
                float distance = circular ? Mathf.Sqrt(dx * dx + dy * dy) - 30f
                    : new Vector2(Mathf.Max(0, dx - 16), Mathf.Max(0, dy - 16)).magnitude - 14f;
                pixels[y * 64 + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(1f - distance) * 255));
            }
            texture.SetPixels32(pixels); texture.Apply(); return texture;
        }

        public void Tick()
        {
            if (game.Players.Current != player)
            {
                player = game.Players.Current;
                interactor = player != null ? player.GetComponent<PlayerInteractor>() : null;
                motor = player != null ? player.GetComponent<PlayerMotor>() : null;
                world = player != null ? player.GetComponentInParent<WorldBootstrap>() : null;
            }
            int minute = (int)(game.World.Hour * 60f);
            if (lastBalance != game.Economy.Balance || minute != lastMinute)
            {
                lastBalance = game.Economy.Balance; lastMinute = minute;
                string period = game.World.Hour >= 6f && game.World.Hour < 19.5f ? "DAY" : "NIGHT";
                wallet.text = EconomyManager.FormatRupees(lastBalance) + "   " + (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00") + " " + period;
            }
            if (game.Needs != null)
            {
                int en = Mathf.RoundToInt(game.Needs.Energy);
                int fd = Mathf.RoundToInt(game.Needs.Hunger);
                int wt = Mathf.RoundToInt(game.Needs.Thirst);
                if (en != lastEnergy || fd != lastHunger || wt != lastThirst)
                {
                    lastEnergy = en; lastHunger = fd; lastThirst = wt;
                    needsText.text = "EN " + en + "% · FD " + fd + "% · WT " + wt + "%";
                }
            }
            if (Time.unscaledTime >= nextSlowHudTick)
            {
                nextSlowHudTick = Time.unscaledTime + 0.1f;
                UpdateObjectiveTracker();
                miniMap?.Tick(game, player, world);
            }

            bool overlayOpen = game.UI != null && game.UI.IsOverlayOpen;
            var bike = game.Players.ActiveVehicle as MotorcycleController;
            bool inVehicle = bike != null;
            bool showOnFoot = !overlayOpen && !inVehicle;
            bool showVehicle = !overlayOpen && inVehicle;
            if (onFootGroup.activeSelf != showOnFoot) onFootGroup.SetActive(showOnFoot);
            if (vehicleGroup.activeSelf != showVehicle) vehicleGroup.SetActive(showVehicle);
            if (overlayOpen) return;

            if (inVehicle)
            {
                string region = world != null ? WorldDefinition.RegionAt(bike.transform.position) : "Practice yard";
                SetText(prompt, region);
                SetText(vehicleTitleText, bike.Definition != null ? bike.Definition.vehicleName.ToUpperInvariant() : "MOTORCYCLE");
                int kmh = Mathf.RoundToInt(bike.SpeedKmh);
                SetText(speedText, kmh + " km/h");
                float maxKmh = bike.Definition != null ? bike.Definition.maxForwardSpeed * 3.6f : 70f;
                speedBarFill.sizeDelta = new Vector2(SpeedBarMaxWidth * Mathf.Clamp01(bike.SpeedKmh / Mathf.Max(1f, maxKmh)), 8f);
                SetText(vehicleStatusText, bike.StatusText);
                engineImage.color = bike.Engine == EngineState.Running ? gasTint : panel;
                return;
            }

            string hint = interactor != null ? interactor.Prompt : "";
            SetText(prompt, string.IsNullOrEmpty(hint) ? (world != null && player != null ? WorldDefinition.RegionAt(player.position) : "Explore the practice yard") : hint);
            interactImage.color = string.IsNullOrEmpty(hint) ? panel : new Color(0.48f, 0.32f, 0.10f, 0.88f);
            SetText(movement, motor == null ? "" : motor.IsSprinting ? "SPRINTING" : motor.Speed > 2.2f ? "RUNNING" : motor.Speed > 0.12f ? "WALKING" : "IDLE");
        }

        private static void SetText(Text target, string value)
        {
            if (target != null && target.text != value) target.text = value;
        }

        private void UpdateObjectiveTracker()
        {
            string trackedId = game.Missions != null ? game.Missions.TrackedMissionId : null;
            if (string.IsNullOrWhiteSpace(trackedId)
                || !game.Missions.TryGetState(trackedId, out var st)
                || st.completed || st.status != MissionStatus.Active)
            {
                if (objectiveCard.activeSelf) objectiveCard.SetActive(false);
                return;
            }

            var def = game.Missions.GetDefinition(trackedId);
            if (def == null)
            {
                if (objectiveCard.activeSelf) objectiveCard.SetActive(false);
                return;
            }

            if (!objectiveCard.activeSelf) objectiveCard.SetActive(true);
            int reward = game.Progression != null ? game.Progression.CalculateMissionReward(def) : def.reward;
            string timerSuffix = "";
            if (def.timeLimitGameHours > 0f)
            {
                float rem = Mathf.Max(0f, def.timeLimitGameHours - st.elapsedGameHours);
                int h = (int)rem;
                int m = Mathf.RoundToInt((rem - h) * 60f);
                timerSuffix = " · " + h + "h " + m.ToString("00") + "m left";
            }
            objectiveTitleText.text = (string.IsNullOrWhiteSpace(def.title) ? def.id : def.title).ToUpperInvariant()
                + "  (" + EconomyManager.FormatRupees(reward) + ")" + timerSuffix;

            var obj = game.Missions.GetCurrentObjective(trackedId);
            if (obj != null)
            {
                string distText = "";
                Transform refPos = game.Players.ActiveVehicle != null ? game.Players.ActiveVehicle.transform : player;
                if (refPos != null && obj.hasMarker)
                {
                    Vector3 target = ResolveMarkerTarget(obj);
                    int meters = Mathf.RoundToInt(Vector3.Distance(refPos.position, target));
                    distText = " (" + meters + " m)";
                }
                objectiveBodyText.text = obj.description + distText;
            }
            else
            {
                objectiveBodyText.text = "Progress: " + st.progress + " / " + def.EffectiveStepCount;
            }
        }

        private Vector3 ResolveMarkerTarget(MissionObjectiveDefinition obj)
        {
            if (!string.IsNullOrWhiteSpace(obj.targetNpcId))
            {
                if (cachedMarkerNpc == null || cachedMarkerNpcId != obj.targetNpcId)
                {
                    cachedMarkerNpcId = obj.targetNpcId;
                    cachedMarkerNpc = null;
                    foreach (var npc in UnityEngine.Object.FindObjectsByType<NpcController>(FindObjectsSortMode.None))
                        if (npc.Definition != null && npc.Definition.id == obj.targetNpcId) { cachedMarkerNpc = npc; break; }
                }
                if (cachedMarkerNpc != null) return cachedMarkerNpc.transform.position;
            }
            return obj.markerPosition;
        }

        public void Dispose()
        {
            miniMap?.Dispose();
            UnityEngine.Object.Destroy(circle); UnityEngine.Object.Destroy(rounded);
            UnityEngine.Object.Destroy(circleTexture); UnityEngine.Object.Destroy(roundedTexture);
        }
    }
}
