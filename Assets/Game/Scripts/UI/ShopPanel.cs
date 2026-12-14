using System;
using System.Collections.Generic;
using SheruBhai.Core;
using SheruBhai.Economy;
using SheruBhai.Inventory;
using SheruBhai.Player;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class ShopPanel
    {
        private sealed class ShopRowView
        {
            public GameObject Root;
            public RectTransform Rect;
            public Text NameText, DescText, PriceText;
            public Button BuyButton;
            public Image BuyImage;
            public int BoundIndex;
        }

        private readonly GameObject root;
        private readonly Transform rowsContainer;
        private readonly Font font;
        private readonly Text titleText, balanceText, confirmationText;
        private readonly Button closeButton;
        private readonly Action<bool> onVisibilityChanged;
        private readonly ObjectPool<ShopRowView> rowPool;
        private readonly List<ShopRowView> activeRows = new List<ShopRowView>();
        private readonly List<Button> buyButtons = new List<Button>();
        private readonly List<ShopItem> currentItems = new List<ShopItem>();

        private ShopCatalog activeCatalog;
        private EconomyManager economy;
        private PlayerInventory inventory;
        private PlayerNeeds needs;
        private float activeDiscount;
        private Action onClosed;

        public bool IsOpen => root.activeSelf && activeCatalog != null;
        public ShopCatalog ActiveCatalog => activeCatalog;
        public Button CloseButton => closeButton;
        public IReadOnlyList<Button> BuyButtons => buyButtons;
        public string ConfirmationText => confirmationText.text;

        public ShopPanel(Transform parent, Font uiFont, Action<bool> visibilityChanged)
        {
            font = uiFont;
            onVisibilityChanged = visibilityChanged;

            root = new GameObject("Shop Panel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var full = root.GetComponent<RectTransform>();
            full.anchorMin = Vector2.zero; full.anchorMax = Vector2.one;
            full.offsetMin = full.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = new Color(0.01f, 0.02f, 0.03f, 0.58f);

            var card = Box("Shop Card", root.transform, Vector2.zero, new Vector2(860, 520),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.04f, 0.08f, 0.10f, 0.97f));

            titleText = Label(card.transform, "SHOP", new Vector2(28, -22), new Vector2(480, 36), 27,
                new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(0, 1), TextAnchor.MiddleLeft);
            balanceText = Label(card.transform, "Money: \u20B90", new Vector2(-28, -24), new Vector2(280, 32), 22,
                Color.white, new Vector2(1, 1), TextAnchor.MiddleRight);

            var listArea = Box("Shop Items", card.transform, new Vector2(0, 10), new Vector2(812, 340),
                Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.one * 0.5f, new Color(0.02f, 0.05f, 0.06f, 0.75f));
            rowsContainer = listArea.transform;

            confirmationText = Label(card.transform, "Select an item to purchase.", new Vector2(28, 22), new Vector2(600, 44), 17,
                new Color(0.86f, 0.94f, 0.88f, 1f), new Vector2(0, 0), TextAnchor.MiddleLeft);
            confirmationText.horizontalOverflow = HorizontalWrapMode.Wrap;

            var closeObj = Box("Shop Close", card.transform, new Vector2(-26, 20), new Vector2(150, 48),
                new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Color(0.38f, 0.16f, 0.14f, 0.96f));
            closeButton = closeObj.AddComponent<Button>();
            closeButton.targetGraphic = closeObj.GetComponent<Image>();
            closeButton.onClick.AddListener(Close);
            Label(closeObj.transform, "CLOSE", Vector2.zero, new Vector2(144, 44), 19, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);

            rowPool = new ObjectPool<ShopRowView>(
                CreateRowView,
                v => v.Root.SetActive(true),
                v => v.Root.SetActive(false),
                v => { if (v.Root != null) UnityEngine.Object.Destroy(v.Root); },
                maxCapacity: 8);

            root.SetActive(false);
        }

        private ShopRowView CreateRowView()
        {
            var row = Box("ShopRow", rowsContainer, Vector2.zero, new Vector2(788, 56),
                new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Color(0.08f, 0.14f, 0.16f, 0.92f));
            var view = new ShopRowView
            {
                Root = row,
                Rect = row.GetComponent<RectTransform>(),
                NameText = Label(row.transform, "", new Vector2(16, -6), new Vector2(260, 26), 20, Color.white, new Vector2(0, 1), TextAnchor.MiddleLeft),
                DescText = Label(row.transform, "", new Vector2(16, -30), new Vector2(450, 22), 14, new Color(0.76f, 0.84f, 0.86f, 0.92f), new Vector2(0, 1), TextAnchor.MiddleLeft),
                PriceText = Label(row.transform, "", new Vector2(-156, 0), new Vector2(110, 40), 20, new Color(0.96f, 0.72f, 0.35f, 1f), new Vector2(1, 0.5f), TextAnchor.MiddleRight)
            };
            var btnObj = Box("Buy", row.transform, new Vector2(-12, 0), new Vector2(124, 42),
                new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Color(0.16f, 0.44f, 0.28f, 0.96f));
            view.BuyImage = btnObj.GetComponent<Image>();
            view.BuyButton = btnObj.AddComponent<Button>();
            view.BuyButton.targetGraphic = view.BuyImage;
            view.BuyButton.onClick.AddListener(() => BuyItemAt(view.BoundIndex));
            Label(btnObj.transform, "BUY", Vector2.zero, new Vector2(118, 38), 18, Color.white, Vector2.one * 0.5f, TextAnchor.MiddleCenter);
            return view;
        }

        public void Open(ShopCatalog catalog, EconomyManager wallet, PlayerInventory playerInventory, PlayerNeeds playerNeeds, Action closedCallback = null, float discountFraction = 0f)
        {
            if (catalog == null || wallet == null) return;
            catalog.Validate();
            activeCatalog = catalog;
            economy = wallet;
            inventory = playerInventory;
            needs = playerNeeds;
            activeDiscount = Mathf.Clamp(discountFraction, 0f, 0.5f);
            onClosed = closedCallback;

            titleText.text = activeDiscount > 0f
                ? catalog.shopName.ToUpperInvariant() + " (" + Mathf.RoundToInt(activeDiscount * 100f) + "% OFF)"
                : catalog.shopName.ToUpperInvariant();
            confirmationText.text = "Tap BUY on any affordable item.";
            RebuildRows();
            RefreshBalanceAndButtons();
            root.SetActive(true);
            onVisibilityChanged?.Invoke(true);
        }

        public bool BuyItemAt(int index)
        {
            if (!IsOpen || index < 0 || index >= currentItems.Count) return false;
            var item = currentItems[index];
            bool ok = ShopCatalog.TryPurchase(item, economy, inventory, needs, out string message, activeDiscount);
            confirmationText.text = message;
            confirmationText.color = ok ? new Color(0.65f, 0.95f, 0.72f, 1f) : new Color(0.98f, 0.62f, 0.55f, 1f);
            RefreshBalanceAndButtons();
            return ok;
        }

        public void Close()
        {
            activeCatalog = null;
            var cb = onClosed;
            onClosed = null;
            if (root.activeSelf)
            {
                root.SetActive(false);
                onVisibilityChanged?.Invoke(false);
            }
            cb?.Invoke();
        }

        private void RebuildRows()
        {
            foreach (var row in activeRows) rowPool.Release(row);
            activeRows.Clear();
            buyButtons.Clear();
            currentItems.Clear();

            int count = Mathf.Min(activeCatalog.items.Length, 5);
            for (int i = 0; i < count; i++)
            {
                var item = activeCatalog.items[i];
                currentItems.Add(item);
                var view = rowPool.Acquire();
                view.BoundIndex = i;
                view.Rect.anchoredPosition = new Vector2(0, -12f - i * 64f);
                view.NameText.text = item.displayName;
                view.DescText.text = string.IsNullOrEmpty(item.description) ? "Local item" : item.description;
                view.PriceText.text = EconomyManager.FormatRupees(ShopCatalog.EffectivePrice(item, activeDiscount));
                activeRows.Add(view);
                buyButtons.Add(view.BuyButton);
            }
        }

        private void RefreshBalanceAndButtons()
        {
            if (economy == null) return;
            balanceText.text = "Money: " + EconomyManager.FormatRupees(economy.Balance);
            for (int i = 0; i < activeRows.Count && i < currentItems.Count; i++)
            {
                bool affordable = economy.CanAfford(ShopCatalog.EffectivePrice(currentItems[i], activeDiscount));
                activeRows[i].BuyImage.color = affordable ? new Color(0.16f, 0.44f, 0.28f, 0.96f) : new Color(0.24f, 0.24f, 0.26f, 0.75f);
            }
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
