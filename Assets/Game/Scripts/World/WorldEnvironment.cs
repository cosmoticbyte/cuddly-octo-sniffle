using SheruBhai.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace SheruBhai.World
{
    public sealed class WorldEnvironment : MonoBehaviour
    {
        public Light sun;
        public WorldDefinition definition;
        public Renderer[] nightBulbs;
        private GameManager game;
        private Material sky, oldSky;
        private Light oldSun;
        private AudioSource day, night;
        private bool oldFog, applied;
        private float oldFogDensity, nextUpdate;
        private Color oldFogColor, oldAmbientSky, oldAmbientEquator, oldAmbientGround;
        private FogMode oldFogMode;
        private AmbientMode oldAmbientMode;
        public WeatherModel Weather { get; private set; }
        private void Start()
        {
            game = GameManager.Instance;
            if (game == null || definition == null || sun == null) { Debug.LogError("World environment is not wired.", this); enabled = false; return; }
            oldSun = RenderSettings.sun; RenderSettings.sun = sun;
            oldSky = RenderSettings.skybox; oldFog = RenderSettings.fog; oldFogDensity = RenderSettings.fogDensity;
            oldFogColor = RenderSettings.fogColor; oldFogMode = RenderSettings.fogMode; oldAmbientMode = RenderSettings.ambientMode;
            oldAmbientSky = RenderSettings.ambientSkyColor; oldAmbientEquator = RenderSettings.ambientEquatorColor; oldAmbientGround = RenderSettings.ambientGroundColor;
            sky = new Material(definition.sky); RenderSettings.skybox = sky;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Weather = new WeatherModel(definition.seed);
            day = Loop(definition.dayAmbience); night = Loop(definition.nightAmbience);
            applied = true; Apply(game.World.Hour);
        }
        private AudioSource Loop(AudioClip clip)
        {
            var source = gameObject.AddComponent<AudioSource>(); source.clip = clip; source.loop = true;
            source.playOnAwake = false; source.spatialBlend = 0f; source.volume = 0f;
            if (clip != null) source.Play(); return source;
        }
        private void Update()
        {
            if (!applied || game == null || game.State != GameState.Playing) return;
            Weather.Tick(Time.deltaTime);
            if (Time.time < nextUpdate) return;
            nextUpdate = Time.time + 0.1f; Apply(game.World.Hour);
        }
        public void Apply(float hour)
        {
            if (!applied) return;
            float daylight = WeatherModel.Daylight(hour), cloud = Weather.Cloudiness;
            bool isNight = daylight < 0.12f;
            float solarAngle = hour * 15f - 90f;
            sun.transform.rotation = Quaternion.Euler(solarAngle + (isNight ? 180f : 0f), -32, 0);
            sun.intensity = Mathf.Lerp(0.07f, 1.4f, daylight) * (1f - cloud * 0.45f);
            sun.color = Color.Lerp(new Color(0.45f, 0.58f, 0.85f), new Color(1f, 0.91f, 0.74f), daylight);
            sun.shadows = isNight ? LightShadows.None : LightShadows.Hard;
            var zenith = Color.Lerp(new Color(0.012f, 0.025f, 0.065f), new Color(0.18f, 0.42f, 0.65f), daylight);
            var horizon = Color.Lerp(new Color(0.055f, 0.065f, 0.11f), new Color(0.75f, 0.72f, 0.58f), daylight);
            horizon = Color.Lerp(horizon, new Color(0.43f, 0.46f, 0.47f), cloud * daylight * 0.65f);
            sky.SetColor("_Zenith", zenith); sky.SetColor("_Horizon", horizon);
            Vector3 direction = -sun.transform.forward;
            sky.SetVector("_SunDirection", new Vector4(direction.x, direction.y, direction.z, isNight ? 0.2f : daylight));
            sky.SetVector("_Night", new Vector4(1f - daylight, cloud, hour * 0.04f, 0));
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.10f, 0.12f, 0.19f), new Color(0.64f, 0.68f, 0.72f), daylight);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.09f, 0.10f, 0.13f), new Color(0.48f, 0.44f, 0.37f), daylight);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.06f, 0.06f, 0.08f), new Color(0.25f, 0.23f, 0.18f), daylight);
            RenderSettings.fogColor = horizon; RenderSettings.fogDensity = Mathf.Lerp(0.002f, 0.007f, cloud);
            if (nightBulbs != null) foreach (var bulb in nightBulbs) if (bulb != null) bulb.enabled = isNight;
            float musicScale = game != null && game.Audio != null ? game.Audio.MusicVolume : 0.7f;
            day.volume = 0.34f * daylight * musicScale; night.volume = 0.28f * (1f - daylight) * musicScale;
        }
        private void OnDestroy()
        {
            if (!applied) return;
            // Do not overwrite another scene's newly installed environment during an unload.
            if (RenderSettings.skybox == sky)
            {
                RenderSettings.sun = oldSun != null ? oldSun : null;
                RenderSettings.skybox = oldSky; RenderSettings.fog = oldFog; RenderSettings.fogDensity = oldFogDensity;
                RenderSettings.fogColor = oldFogColor; RenderSettings.fogMode = oldFogMode; RenderSettings.ambientMode = oldAmbientMode;
                RenderSettings.ambientSkyColor = oldAmbientSky; RenderSettings.ambientEquatorColor = oldAmbientEquator; RenderSettings.ambientGroundColor = oldAmbientGround;
            }
            if (sky != null) Destroy(sky);
        }
    }
}
