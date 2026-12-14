using System;
using System.Collections.Generic;
using SheruBhai.Inventory;
using SheruBhai.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class InventoryPanel : IDisposable
    {
        private const int SlotCapacity = 12;
        private readonly GameObject root;
        private readonly Font font;
        private readonly Action<bool> onVisibilityChanged;
        private readonly Button[] slotButtons = new Button[SlotCapacity];
        private readonly Image[] slotBackgrounds = new Image[SlotCapacity];
        private readonly Image[] slotIcons = new Image[SlotCapacity];
        private readonly Text[] slotNames = new Text[SlotCapacity];
        private readonly Text[] slotQuantities = new Text[SlotCapacity];
        private readonly Image detailIcon;
        private readonly Text detailName, detailCategory, detailDescription, statusText, capacityText;
        private readonly Button useButton, removeButton, closeButton;
        private readonly Dictionary<string, Texture2D> iconTextures = new Dictionary<string, Texture2D>();
        private readonly Dictionary<string, Sprite> iconSprites = new Dictionary<string, Sprite>();
        private readonly List<InventorySlotData> currentSlots = new List<InventorySlotData>();

        private PlayerInventory inventory;
        private PlayerNeeds needs;
        private string selectedItemId;

        public bool IsOpen => root.activeSelf;
        public Button UseButton => useButton;
        public Button RemoveButton => removeButton;
        public Button CloseButton => closeButton;
        public IReadOnlyList<Button> SlotButtons => slotButtons;
        public string SelectedItemId => selectedItemId;
        public string StatusText => statusText.text;

        public InventoryPanel(Transform parent, Font uiFont, Action<bool> visibilityChanged)
        {
            font = uiFont;
            onVisibilityChanged = visibilityChanged;

            root = new GameObject("Inventory Panel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var full = root.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.03f, 0.66f);

            var card = Box("Inventory Card", root.transform, Vector2.zero, new Vector2(960, 560),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.05f, 0.08f, 0.11f, 0.98f));
            Box("Top Accent", card.transform, Vector2.zero, new Vector2(960, 5),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.92f, 0.62f, 0.22f, 1f));

            Label(card.transform, "INVENTORY BAG", new Vector2(28, -18), new Vector2(400, 34), 27,
                new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(0, 1), TextAnchor.MiddleLeft);
            capacityText = Label(card.transform, "0 / 12 Slots", new Vector2(-28, -22), new Vector2(260, 28), 18,
                new Color(0.78f, 0.88f, 0.88f, 0.95f), new Vector2(1, 1), TextAnchor.MiddleRight);

            // Left: 4 x 3 Item Slots Grid
            var gridBg = Box("Slot Grid", card.transform, new Vector2(28, -68), new Vector2(560, 404),
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Color(0.025f, 0.05f, 0.07f, 0.85f));
            for (int i = 0; i < SlotCapacity; i++)
            {
                int col = i % 4;
                int row = i / 4;
                float x = 14f + col * 136f;
                float y = -14f - row * 128f;
                var slot = Box("Slot_" + i, gridBg.transform, new Vector2(x, y), new Vector2(124, 116),
                    new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Color(0.09f, 0.14f, 0.18f, 0.95f));
                slotBackgrounds[i] = slot.GetComponent<Image>();
                int captured = i;
                var btn = slot.AddComponent<Button>();
                btn.targetGraphic = slotBackgrounds[i];
                btn.onClick.AddListener(() => SelectSlot(captured));
                slotButtons[i] = btn;

                var iconObj = Box("Icon", slot.transform, new Vector2(0, -10), new Vector2(46, 46),
                    new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), Color.clear);
                slotIcons[i] = iconObj.GetComponent<Image>();
                slotIcons[i].raycastTarget = false;

                slotNames[i] = Label(slot.transform, "", new Vector2(0, -60), new Vector2(116, 32), 13,
                    Color.white, new Vector2(0.5f, 1), TextAnchor.MiddleCenter);
                slotNames[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                slotQuantities[i] = Label(slot.transform, "", new Vector2(-6, 4), new Vector2(60, 22), 14,
                    new Color(0.96f, 0.78f, 0.40f, 1f), new Vector2(1, 0), TextAnchor.MiddleRight);
            }

            // Right: Item Details & Actions
            var detailBg = Box("Detail Card", card.transform, new Vector2(-28, -68), new Vector2(328, 404),
                new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Color(0.035f, 0.065f, 0.085f, 0.94f));
            var dIconObj = Box("Detail Icon", detailBg.transform, new Vector2(18, -18), new Vector2(68, 68),
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), Color.clear);
            detailIcon = dIconObj.GetComponent<Image>();
            detailIcon.raycastTarget = false;
            detailName = Label(detailBg.transform, "Empty Bag", new Vector2(98, -20), new Vector2(214, 34), 20,
                new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(0, 1), TextAnchor.MiddleLeft);
            detailCategory = Label(detailBg.transform, "", new Vector2(98, -56), new Vector2(214, 24), 14,
                new Color(0.75f, 0.86f, 0.88f, 0.92f), new Vector2(0, 1), TextAnchor.MiddleLeft);
            detailDescription = Label(detailBg.transform, "Buy supplies from Peepalgaon Kirana or accept missions to fill your bag.",
                new Vector2(18, -106), new Vector2(292, 162), 16, Color.white, new Vector2(0, 1), TextAnchor.UpperLeft);
            detailDescription.horizontalOverflow = HorizontalWrapMode.Wrap;

            useButton = MakeButton(detailBg.transform, "USE ITEM", new Vector2(18, 72), new Vector2(292, 46),
                new Vector2(0, 0), new Color(0.16f, 0.46f, 0.28f, 0.98f), UseSelected);
            removeButton = MakeButton(detailBg.transform, "REMOVE 1", new Vector2(18, 16), new Vector2(292, 44),
                new Vector2(0, 0), new Color(0.42f, 0.22f, 0.16f, 0.96f), RemoveSelected);

            statusText = Label(card.transform, "Select any item slot to inspect, use or remove.", new Vector2(28, 22), new Vector2(720, 42), 16,
                new Color(0.84f, 0.94f, 0.86f, 1f), new Vector2(0, 0), TextAnchor.MiddleLeft);
            closeButton = MakeButton(card.transform, "CLOSE", new Vector2(-28, 18), new Vector2(150, 48),
                new Vector2(1, 0), new Color(0.38f, 0.16f, 0.14f, 0.96f), Close);

            root.SetActive(false);
        }

        public void Open(PlayerInventory playerInventory, PlayerNeeds playerNeeds)
        {
            inventory = playerInventory;
            needs = playerNeeds;
            statusText.text = "Tap an item slot to view details or use consumables.";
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

        public void SelectSlot(int index)
        {
            if (index < 0 || index >= currentSlots.Count) return;
            selectedItemId = currentSlots[index].id;
            Refresh();
        }

        public bool UseSelected()
        {
            if (inventory == null || string.IsNullOrEmpty(selectedItemId)) return false;
            bool ok = inventory.TryUse(selectedItemId, needs, out string fb);
            statusText.text = fb;
            statusText.color = ok ? new Color(0.65f, 0.96f, 0.72f, 1f) : new Color(0.98f, 0.68f, 0.56f, 1f);
            Refresh();
            return ok;
        }

        public bool RemoveSelected()
        {
            if (inventory == null || string.IsNullOrEmpty(selectedItemId)) return false;
            var meta = ItemCatalog.Get(selectedItemId);
            if (!meta.Removable)
            {
                statusText.text = meta.DisplayName + " is an active mission item and cannot be discarded.";
                statusText.color = new Color(0.98f, 0.68f, 0.56f, 1f);
                return false;
            }
            bool ok = inventory.TryRemove(selectedItemId, 1);
            statusText.text = ok ? "Removed 1 x " + meta.DisplayName + "." : "Could not remove item.";
            statusText.color = ok ? new Color(0.88f, 0.90f, 0.78f, 1f) : new Color(0.98f, 0.68f, 0.56f, 1f);
            Refresh();
            return ok;
        }

        public void Refresh()
        {
            currentSlots.Clear();
            if (inventory != null) currentSlots.AddRange(inventory.Capture());

            capacityText.text = currentSlots.Count + " / " + SlotCapacity + " Slots";

            // Maintain selection if still present, else default to first slot.
            bool foundSelected = false;
            foreach (var s in currentSlots) if (s.id == selectedItemId) { foundSelected = true; break; }
            if (!foundSelected) selectedItemId = currentSlots.Count > 0 ? currentSlots[0].id : null;

            for (int i = 0; i < SlotCapacity; i++)
            {
                if (i < currentSlots.Count)
                {
                    var slot = currentSlots[i];
                    var meta = ItemCatalog.Get(slot.id);
                    bool selected = slot.id == selectedItemId;
                    slotBackgrounds[i].color = selected ? new Color(0.22f, 0.34f, 0.28f, 0.98f) : new Color(0.09f, 0.14f, 0.18f, 0.95f);
                    slotIcons[i].sprite = GetIcon(meta);
                    slotIcons[i].color = Color.white;
                    slotNames[i].text = meta.DisplayName;
                    slotQuantities[i].text = "x" + slot.quantity;
                    slotButtons[i].interactable = true;
                }
                else
                {
                    slotBackgrounds[i].color = new Color(0.05f, 0.08f, 0.10f, 0.72f);
                    slotIcons[i].sprite = null;
                    slotIcons[i].color = Color.clear;
                    slotNames[i].text = "";
                    slotQuantities[i].text = "";
                    slotButtons[i].interactable = false;
                }
            }

            if (!string.IsNullOrEmpty(selectedItemId))
            {
                var meta = ItemCatalog.Get(selectedItemId);
                int qty = inventory != null ? inventory.Count(selectedItemId) : 0;
                detailIcon.sprite = GetIcon(meta);
                detailIcon.color = Color.white;
                detailName.text = meta.DisplayName;
                detailCategory.text = meta.Category.ToString().ToUpperInvariant() + " · Qty: " + qty;
                detailDescription.text = meta.Description;
                useButton.interactable = meta.Usable && qty > 0;
                useButton.GetComponent<Image>().color = useButton.interactable ? new Color(0.16f, 0.46f, 0.28f, 0.98f) : new Color(0.22f, 0.24f, 0.26f, 0.72f);
                removeButton.interactable = meta.Removable && qty > 0;
                removeButton.GetComponent<Image>().color = removeButton.interactable ? new Color(0.42f, 0.22f, 0.16f, 0.96f) : new Color(0.22f, 0.24f, 0.26f, 0.72f);
            }
            else
            {
                detailIcon.sprite = null;
                detailIcon.color = Color.clear;
                detailName.text = "Empty Bag";
                detailCategory.text = "0 ITEMS";
                detailDescription.text = "Visit Peepalgaon Kirana, Raahi Garage or accept a mission to collect items.";
                useButton.interactable = false;
                useButton.GetComponent<Image>().color = new Color(0.22f, 0.24f, 0.26f, 0.72f);
                removeButton.interactable = false;
                removeButton.GetComponent<Image>().color = new Color(0.22f, 0.24f, 0.26f, 0.72f);
            }
        }

        private Sprite GetIcon(ItemMetadata meta)
        {
            if (iconSprites.TryGetValue(meta.Id, out var sprite)) return sprite;
            var tex = ItemCatalog.CreateIconTexture(meta.Category, meta.IconTint);
            sprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), Vector2.one * 0.5f);
            iconTextures[meta.Id] = tex;
            iconSprites[meta.Id] = sprite;
            return sprite;
        }

        private Button MakeButton(Transform parent, string caption, Vector2 pos, Vector2 size, Vector2 anchor, Color color, UnityEngine.Events.UnityAction onClick)
        {
            var go = Box(caption, parent, pos, size, anchor, anchor, anchor, color);
            var btn = go.AddComponent<Button>(); btn.targetGraphic = go.GetComponent<Image>(); btn.onClick.AddListener(onClick);
            Label(go.transform, caption, Vector2.zero, size, 17, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);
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

        public void Dispose()
        {
            foreach (var sp in iconSprites.Values) if (sp != null) UnityEngine.Object.Destroy(sp);
            foreach (var tx in iconTextures.Values) if (tx != null) UnityEngine.Object.Destroy(tx);
            iconSprites.Clear();
            iconTextures.Clear();
        }
    }
}
