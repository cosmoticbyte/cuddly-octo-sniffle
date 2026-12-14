using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai.Inventory
{
    public enum ItemCategory { Beverage, Food, Water, Supplies, Tool, MissionItem }

    public sealed class ItemMetadata
    {
        public string Id { get; }
        public string DisplayName { get; }
        public string Description { get; }
        public ItemCategory Category { get; }
        public string IconBadge { get; }
        public Color IconTint { get; }
        public bool Usable { get; }
        public bool Removable { get; }
        public float EnergyRestore { get; }
        public float HungerRestore { get; }
        public float ThirstRestore { get; }

        public ItemMetadata(
            string id,
            string displayName,
            string description,
            ItemCategory category,
            string iconBadge,
            Color iconTint,
            bool usable,
            bool removable,
            float energyRestore = 0f,
            float hungerRestore = 0f,
            float thirstRestore = 0f)
        {
            Id = id;
            DisplayName = displayName;
            Description = description;
            Category = category;
            IconBadge = iconBadge;
            IconTint = iconTint;
            Usable = usable;
            Removable = removable;
            EnergyRestore = energyRestore;
            HungerRestore = hungerRestore;
            ThirstRestore = thirstRestore;
        }
    }

    public static class ItemCatalog
    {
        private static readonly Dictionary<string, ItemMetadata> Entries = new Dictionary<string, ItemMetadata>
        {
            { "masala_chai", new ItemMetadata("masala_chai", "Masala Chai", "Hot ginger-cardamom tea from Peepalgaon Kirana. Boosts Energy (+18) and Water (+15).", ItemCategory.Beverage, "CHAI", new Color(0.76f, 0.44f, 0.16f), true, true, 18f, 0f, 15f) },
            { "parle_biscuits", new ItemMetadata("parle_biscuits", "Masala Biscuits", "Crisp tea-time biscuit packet. Restores Food (+20) and Energy (+8).", ItemCategory.Food, "BISC", new Color(0.86f, 0.64f, 0.24f), true, true, 8f, 20f, 0f) },
            { "drinking_water", new ItemMetadata("drinking_water", "Drinking Water", "Cool sealed bottle of drinking water. Restores Water (+40) and Energy (+6).", ItemCategory.Water, "H2O", new Color(0.22f, 0.58f, 0.78f), true, true, 6f, 0f, 40f) },
            { "poha_plate", new ItemMetadata("poha_plate", "Indori Poha Plate", "Warm spiced flattened rice topped with sev. Restores Food (+35) and Energy (+15).", ItemCategory.Food, "POHA", new Color(0.92f, 0.74f, 0.22f), true, true, 15f, 35f, 0f) },
            { "rice_sack", new ItemMetadata("rice_sack", "Saanjh Rice Sack", "2 kg household grain sack from local farms. Restores Food (+45) and Energy (+12).", ItemCategory.Supplies, "RICE", new Color(0.72f, 0.66f, 0.50f), true, true, 12f, 45f, 0f) },
            { "garage_chai", new ItemMetadata("garage_chai", "Workshop Chai", "Strong cutting chai brewed by Ustad Rafiq. Restores Energy (+22) and Water (+12).", ItemCategory.Beverage, "CHAI", new Color(0.70f, 0.36f, 0.14f), true, true, 22f, 0f, 12f) },
            { "rider_water", new ItemMetadata("rider_water", "Rider Water Bottle", "Refillable roadside water bottle for long rides. Restores Water (+42) and Energy (+8).", ItemCategory.Water, "H2O", new Color(0.18f, 0.54f, 0.74f), true, true, 8f, 0f, 42f) },
            { "headlight_bulb", new ItemMetadata("headlight_bulb", "Spare Headlight Bulb", "12V halogen headlamp bulb for the Raahi 125 motorcycle.", ItemCategory.Tool, "BULB", new Color(0.88f, 0.78f, 0.32f), false, true) },
            { "puncture_kit", new ItemMetadata("puncture_kit", "Puncture Repair Kit", "Tube patches, tyre levers and mini pump for rural roads.", ItemCategory.Tool, "KIT", new Color(0.36f, 0.48f, 0.62f), false, true) },
            { "engine_oil", new ItemMetadata("engine_oil", "4T Engine Oil", "1L four-stroke commuter motorcycle engine oil.", ItemCategory.Tool, "OIL", new Color(0.46f, 0.34f, 0.20f), false, true) },
            { "tea", new ItemMetadata("tea", "Babli Chai Cup", "Fresh kulhad tea from Babli Chai stall. Restores Energy (+16) and Water (+14).", ItemCategory.Beverage, "CHAI", new Color(0.76f, 0.44f, 0.16f), true, true, 16f, 0f, 14f) },
            { "water", new ItemMetadata("water", "Chilled Water", "Fresh drinking water from the bazaar stall. Restores Water (+38) and Energy (+6).", ItemCategory.Water, "H2O", new Color(0.22f, 0.58f, 0.78f), true, true, 6f, 0f, 38f) },
            { "rice", new ItemMetadata("rice", "Haat Grain Pack", "Freshly weighed grain from Saanjh Haat. Restores Food (+40) and Energy (+10).", ItemCategory.Supplies, "RICE", new Color(0.72f, 0.66f, 0.50f), true, true, 10f, 40f, 0f) },
            { "delivery_ration_pack", new ItemMetadata("delivery_ration_pack", "Neem House Ration Sack", "Mission item from Ramesh Kirana. Deliver to Neem House 3 porch in Peepalgaon.", ItemCategory.MissionItem, "PACK", new Color(0.78f, 0.52f, 0.18f), false, false) },
            { "garage_repair_kit", new ItemMetadata("garage_repair_kit", "Clutch & Spanner Kit", "Mission item for Ustad Rafiq. Bring to the Raahi Garage repair bay.", ItemCategory.MissionItem, "TOOL", new Color(0.26f, 0.50f, 0.72f), false, false) },
            { "haat_spice_bundle", new ItemMetadata("haat_spice_bundle", "Saanjh Haat Spice Parcel", "Mission item for Kamla Chachi. Return this haldi-jeera parcel to her in Peepalgaon.", ItemCategory.MissionItem, "SPIC", new Color(0.84f, 0.34f, 0.22f), false, false) }
        };

        public static ItemMetadata Get(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return new ItemMetadata("unknown", "Unknown Item", "Local item.", ItemCategory.Supplies, "ITEM", new Color(0.4f, 0.45f, 0.5f), false, true);
            if (Entries.TryGetValue(id, out var meta)) return meta;
            string nice = id.Replace('_', ' ');
            nice = char.ToUpperInvariant(nice[0]) + (nice.Length > 1 ? nice.Substring(1) : "");
            return new ItemMetadata(id, nice, "Carried item (" + nice + ").", ItemCategory.Supplies, "ITEM", new Color(0.36f, 0.48f, 0.44f), false, true);
        }

        public static Texture2D CreateIconTexture(ItemCategory category, Color tint)
        {
            var tex = new Texture2D(32, 32, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[32 * 32];
            Color32 bg = new Color(tint.r * 0.35f, tint.g * 0.35f, tint.b * 0.35f, 1f);
            Color32 fg = new Color(Mathf.Min(1f, tint.r * 1.15f), Mathf.Min(1f, tint.g * 1.15f), Mathf.Min(1f, tint.b * 1.15f), 1f);
            Color32 hi = new Color(0.98f, 0.96f, 0.90f, 1f);

            for (int y = 0; y < 32; y++)
            {
                for (int x = 0; x < 32; x++)
                {
                    bool border = x <= 1 || x >= 30 || y <= 1 || y >= 30;
                    Color32 c = border ? fg : bg;
                    if (!border)
                    {
                        if (category == ItemCategory.Beverage && x >= 9 && x <= 21 && y >= 7 && y <= 20) c = fg;
                        else if (category == ItemCategory.Beverage && x >= 21 && x <= 25 && y >= 11 && y <= 17 && (x == 25 || y == 11 || y == 17)) c = hi;
                        else if (category == ItemCategory.Water && ((x >= 11 && x <= 20 && y >= 6 && y <= 21) || (x >= 13 && x <= 18 && y >= 22 && y <= 26))) c = fg;
                        else if (category == ItemCategory.Food && (x - 16) * (x - 16) + (y - 15) * (y - 15) <= 81) c = fg;
                        else if (category == ItemCategory.Tool && (Mathf.Abs(x - y) <= 2 && x >= 7 && x <= 24)) c = hi;
                        else if (category == ItemCategory.MissionItem && x >= 8 && x <= 23 && y >= 8 && y <= 23) c = (x == 15 || x == 16 || y == 15 || y == 16) ? hi : fg;
                        else if (category == ItemCategory.Supplies && x >= 9 && x <= 22 && y >= 7 && y <= 23) c = fg;
                    }
                    px[y * 32 + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
