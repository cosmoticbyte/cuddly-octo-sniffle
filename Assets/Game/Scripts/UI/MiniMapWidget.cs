using System;
using SheruBhai.Core;
using SheruBhai.Mission;
using SheruBhai.Vehicle;
using SheruBhai.World;
using UnityEngine;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public sealed class MiniMapWidget : IDisposable
    {
        private const float WorldHalfExtent = 148f;
        private const float MapSizePx = 148f;

        private readonly GameObject frame;
        private readonly Texture2D mapTexture;
        private readonly Sprite mapSprite;
        private readonly RectTransform playerDot, bikeDot, objectiveDot;
        private readonly Text regionLabel;
        private MotorcycleController cachedBike;

        public bool IsVisible => frame != null && frame.activeSelf;

        public MiniMapWidget(Transform parent, Font font)
        {
            frame = new GameObject("MiniMap", typeof(RectTransform), typeof(Image));
            frame.transform.SetParent(parent, false);
            var rect = frame.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 1);
            rect.anchoredPosition = new Vector2(-24, -88);
            rect.sizeDelta = new Vector2(MapSizePx + 12f, MapSizePx + 28f);
            frame.GetComponent<Image>().color = new Color(0.035f, 0.07f, 0.09f, 0.86f);
            frame.GetComponent<Image>().raycastTarget = false;

            mapTexture = BuildValleyMapTexture();
            mapSprite = Sprite.Create(mapTexture, new Rect(0, 0, 128, 128), Vector2.one * 0.5f);

            var mapObj = new GameObject("MapImage", typeof(RectTransform), typeof(Image));
            mapObj.transform.SetParent(frame.transform, false);
            var mapRect = mapObj.GetComponent<RectTransform>();
            mapRect.anchorMin = mapRect.anchorMax = mapRect.pivot = new Vector2(0.5f, 1);
            mapRect.anchoredPosition = new Vector2(0, -6);
            mapRect.sizeDelta = new Vector2(MapSizePx, MapSizePx);
            var img = mapObj.GetComponent<Image>();
            img.sprite = mapSprite;
            img.raycastTarget = false;

            bikeDot = MakeDot(mapObj.transform, "BikeDot", 7f, new Color(0.35f, 0.85f, 0.98f, 1f));
            objectiveDot = MakeDot(mapObj.transform, "ObjectiveDot", 10f, new Color(1.0f, 0.78f, 0.18f, 1f));
            playerDot = MakeDot(mapObj.transform, "PlayerDot", 9f, new Color(0.98f, 0.98f, 0.98f, 1f));
            objectiveDot.gameObject.SetActive(false);
            bikeDot.gameObject.SetActive(false);

            var labelObj = new GameObject("MapRegion", typeof(RectTransform), typeof(Text));
            labelObj.transform.SetParent(frame.transform, false);
            regionLabel = labelObj.GetComponent<Text>();
            regionLabel.rectTransform.anchorMin = regionLabel.rectTransform.anchorMax = regionLabel.rectTransform.pivot = new Vector2(0.5f, 0);
            regionLabel.rectTransform.anchoredPosition = new Vector2(0, 2);
            regionLabel.rectTransform.sizeDelta = new Vector2(MapSizePx + 6f, 20f);
            regionLabel.font = font;
            regionLabel.fontSize = 12;
            regionLabel.color = new Color(0.95f, 0.78f, 0.42f, 1f);
            regionLabel.alignment = TextAnchor.MiddleCenter;
            regionLabel.text = "SAANJH VALLEY";
            regionLabel.raycastTarget = false;
        }

        public void Tick(GameManager game, Transform player, WorldBootstrap world)
        {
            if (frame == null) return;
            Transform actor = game.Players.ActiveVehicle != null ? game.Players.ActiveVehicle.transform : player;
            if (actor == null) return;

            playerDot.anchoredPosition = WorldToMap(actor.position);
            playerDot.localRotation = Quaternion.Euler(0f, 0f, -actor.eulerAngles.y);
            regionLabel.text = WorldDefinition.RegionAt(actor.position).ToUpperInvariant();

            if (cachedBike == null && world != null)
                cachedBike = UnityEngine.Object.FindFirstObjectByType<MotorcycleController>();
            if (cachedBike != null && game.Players.ActiveVehicle == null)
            {
                bikeDot.gameObject.SetActive(true);
                bikeDot.anchoredPosition = WorldToMap(cachedBike.transform.position);
            }
            else
            {
                bikeDot.gameObject.SetActive(false);
            }

            if (world != null && world.MissionMarker != null && world.MissionMarker.IsMarkerVisible)
            {
                objectiveDot.gameObject.SetActive(true);
                objectiveDot.anchoredPosition = WorldToMap(world.MissionMarker.MarkerPosition);
            }
            else
            {
                objectiveDot.gameObject.SetActive(false);
            }
        }

        private static Vector2 WorldToMap(Vector3 pos)
        {
            float nx = Mathf.Clamp(pos.x / WorldHalfExtent, -1f, 1f);
            float nz = Mathf.Clamp(pos.z / WorldHalfExtent, -1f, 1f);
            return new Vector2(nx * (MapSizePx * 0.46f), nz * (MapSizePx * 0.46f));
        }

        private static RectTransform MakeDot(Transform parent, string name, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            rect.sizeDelta = new Vector2(size, size);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rect;
        }

        private static Texture2D BuildValleyMapTexture()
        {
            var tex = new Texture2D(128, 128, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var px = new Color32[128 * 128];
            Color32 grass = new Color(0.16f, 0.27f, 0.18f, 1f);
            Color32 farm = new Color(0.24f, 0.34f, 0.16f, 1f);
            Color32 road = new Color(0.32f, 0.34f, 0.36f, 1f);
            Color32 lane = new Color(0.44f, 0.35f, 0.24f, 1f);
            Color32 water = new Color(0.18f, 0.44f, 0.62f, 1f);
            Color32 building = new Color(0.76f, 0.50f, 0.32f, 1f);

            for (int y = 0; y < 128; y++)
            {
                float wz = (y / 127f) * (WorldHalfExtent * 2f) - WorldHalfExtent;
                for (int x = 0; x < 128; x++)
                {
                    float wx = (x / 127f) * (WorldHalfExtent * 2f) - WorldHalfExtent;
                    Color32 c = grass;
                    if (Mathf.Abs(Mathf.Abs(wx) - 63f) < 16f && Mathf.Abs(wz + 63f) < 18f) c = farm;
                    if (Mathf.Abs(wx + 80f) < 10f && Mathf.Abs(wz) < 8f) c = water;
                    if (Mathf.Abs(wz + 95f) < 4.5f && Mathf.Abs(wx) < 86f) c = lane;
                    if (Mathf.Abs(wz - 85f) < 5.5f && Mathf.Abs(wx) < 56f) c = road;
                    if (Mathf.Abs(wx) < 5.5f && Mathf.Abs(wz) < 128f) c = road;
                    // Village houses & bazaar landmarks
                    if ((Mathf.Abs(Mathf.Abs(wx) - 22f) < 5f && (Mathf.Abs(wz + 117f) < 5f || Mathf.Abs(wz + 93f) < 5f || Mathf.Abs(wz + 69f) < 5f))
                        || (Mathf.Abs(wx - 38f) < 5f && Mathf.Abs(wz + 112f) < 5f)
                        || (Mathf.Abs(wx - 42f) < 6f && Mathf.Abs(wz - 65f) < 5f)
                        || (Mathf.Abs(wx + 22f) < 6f && Mathf.Abs(wz - 85f) < 6f))
                        c = building;
                    px[y * 128 + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        public void Dispose()
        {
            if (mapSprite != null) UnityEngine.Object.Destroy(mapSprite);
            if (mapTexture != null) UnityEngine.Object.Destroy(mapTexture);
        }
    }
}
