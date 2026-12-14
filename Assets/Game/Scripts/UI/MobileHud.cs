using System;
using SheruBhai.Core;
using SheruBhai.Interaction;
using SheruBhai.Player;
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
        private readonly Text wallet, prompt, movement;
        private readonly Image interactImage;
        private readonly Color panel = new Color(0.035f, 0.07f, 0.08f, 0.73f);
        private readonly Color accent = new Color(0.96f, 0.72f, 0.35f, 0.95f);
        private Transform player;
        private PlayerInteractor interactor;
        private PlayerMotor motor;
        private WorldBootstrap world;
        private int lastBalance = int.MinValue, lastMinute = -1;
        public MobileHud(GameManager owner, Transform parent, Font uiFont)
        {
            game = owner; root = parent; font = uiFont;
            circleTexture = Shape(true); roundedTexture = Shape(false);
            circle = Sprite.Create(circleTexture, new Rect(0, 0, 64, 64), Vector2.one * 0.5f);
            rounded = Sprite.Create(roundedTexture, new Rect(0, 0, 64, 64), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, Vector4.one * 16);
            // First sibling: actions/pause/joystick are above the look surface in raycast order.
            var look = Image("Look area", root, Vector2.zero, Vector2.zero, new Vector2(0.45f, 0), Vector2.one, Color.clear, null);
            look.rectTransform.offsetMin = look.rectTransform.offsetMax = Vector2.zero;
            look.gameObject.AddComponent<TouchControlSurface>().Bind(game.Input, TouchControlKind.Look);
            var title = Image("Identity", root, new Vector2(28, -24), new Vector2(250, 76), new Vector2(0, 1), new Vector2(0, 1), panel, rounded);
            title.rectTransform.pivot = new Vector2(0, 1);
            Text(title.transform, "SHERU BHAI", new Vector2(14, -8), new Vector2(220, 28), 22, accent, new Vector2(0, 1), TextAnchor.MiddleLeft);
            wallet = Text(title.transform, "", new Vector2(14, -38), new Vector2(220, 24), 18, Color.white, new Vector2(0, 1), TextAnchor.MiddleLeft);
            var joystick = Image("Move joystick", root, new Vector2(140, 142), new Vector2(180, 180), Vector2.zero, Vector2.zero, panel, circle);
            var ring = Image("Joystick ring", joystick.transform, Vector2.zero, new Vector2(142, 142), Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(1, 1, 1, 0.06f), circle);
            ring.raycastTarget = false;
            var knob = Image("Joystick knob", joystick.transform, Vector2.zero, new Vector2(64, 64), Vector2.one * 0.5f, Vector2.one * 0.5f, accent, circle);
            knob.raycastTarget = false;
            joystick.gameObject.AddComponent<TouchControlSurface>().Bind(game.Input, TouchControlKind.Joystick, knob.rectTransform);
            movement = Text(root, "WALK / RUN", new Vector2(40, 26), new Vector2(240, 25), 16, Color.white, Vector2.zero, TextAnchor.MiddleCenter);
            Action("Jump", "JUMP", new Vector2(-82, 104), 100, TouchControlKind.Jump);
            Action("Sprint", "SPRINT\nHOLD", new Vector2(-207, 78), 90, TouchControlKind.Sprint);
            interactImage = Action("Interact", "USE", new Vector2(-95, 236), 88, TouchControlKind.Interact);
            Text(root, "DRAG TO LOOK", new Vector2(-240, 330), new Vector2(200, 24), 14, new Color(1, 1, 1, 0.48f), new Vector2(1, 0), TextAnchor.MiddleCenter);
            var promptPanel = Image("Interaction prompt", root, new Vector2(0, 120), new Vector2(460, 48), new Vector2(0.5f, 0), new Vector2(0.5f, 0), panel, rounded);
            promptPanel.raycastTarget = false;
            prompt = Text(promptPanel.transform, "", Vector2.zero, new Vector2(444, 44), 19, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);
            var pause = Image("Pause", root, new Vector2(-52, -50), new Vector2(64, 54), Vector2.one, Vector2.one, panel, rounded);
            var button = pause.gameObject.AddComponent<Button>(); button.targetGraphic = pause;
            button.onClick.AddListener(game.TogglePause);
            Text(pause.transform, "II", Vector2.zero, new Vector2(60, 48), 25, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);
        }
        private Image Action(string name, string label, Vector2 position, float size, TouchControlKind kind)
        {
            var image = Image(name, root, position, Vector2.one * size, new Vector2(1, 0), new Vector2(1, 0), panel, circle);
            image.gameObject.AddComponent<TouchControlSurface>().Bind(game.Input, kind);
            Text(image.transform, label, Vector2.zero, new Vector2(size - 6, size - 8), 17, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);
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
                wallet.text = "Rs " + lastBalance + "    " + (minute / 60).ToString("00") + ":" + (minute % 60).ToString("00");
            }
            string hint = interactor != null ? interactor.Prompt : "";
            prompt.text = string.IsNullOrEmpty(hint) ? (world != null && player != null ? WorldDefinition.RegionAt(player.position) : "Explore the practice yard") : hint;
            interactImage.color = string.IsNullOrEmpty(hint) ? panel : new Color(0.48f, 0.32f, 0.10f, 0.88f);
            movement.text = motor == null ? "" : motor.IsSprinting ? "SPRINTING" : motor.Speed > 2.2f ? "RUNNING" : "WALK / RUN";
        }
        public void Dispose()
        {
            UnityEngine.Object.Destroy(circle); UnityEngine.Object.Destroy(rounded);
            UnityEngine.Object.Destroy(circleTexture); UnityEngine.Object.Destroy(roundedTexture);
        }
    }
}
