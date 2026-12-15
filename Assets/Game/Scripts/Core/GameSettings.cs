using System;
using SheruBhai.Audio;
using UnityEngine;

namespace SheruBhai.Core
{
    public enum GraphicsQualityPreset { Low = 0, Medium = 1, High = 2 }

    public sealed class GameSettings
    {
        private const string KeyQuality = "SheruBhai.GraphicsQuality";
        private const string KeyAudio = "SheruBhai.AudioVolume";
        private const string KeyMusic = "SheruBhai.MusicVolume";
        private const string KeyCamera = "CameraSensitivity";
        private const string KeyControl = "SheruBhai.ControlSensitivity";
        private const string KeyLanguage = "SheruBhai.Language";

        public GraphicsQualityPreset GraphicsQuality { get; private set; } = GraphicsQualityPreset.Medium;
        public float AudioVolume { get; private set; } = 0.8f;
        public float MusicVolume { get; private set; } = 0.7f;
        public float CameraSensitivity { get; private set; } = 1.0f;
        public float ControlSensitivity { get; private set; } = 1.0f;
        public GameLanguage Language { get; private set; } = GameLanguage.English;

        public event Action Changed;

        public void Load(float defaultVolume = 0.8f, GameLanguage defaultLanguage = GameLanguage.English)
        {
            int rawQuality = PlayerPrefs.GetInt(KeyQuality, (int)GraphicsQualityPreset.Medium);
            GraphicsQuality = (GraphicsQualityPreset)Mathf.Clamp(rawQuality, 0, 2);
            AudioVolume = ClampFinite(PlayerPrefs.GetFloat(KeyAudio, defaultVolume), 0f, 1f, defaultVolume);
            MusicVolume = ClampFinite(PlayerPrefs.GetFloat(KeyMusic, 0.7f), 0f, 1f, 0.7f);
            CameraSensitivity = ClampFinite(PlayerPrefs.GetFloat(KeyCamera, 1f), 0.3f, 3f, 1f);
            ControlSensitivity = ClampFinite(PlayerPrefs.GetFloat(KeyControl, 1f), 0.5f, 2f, 1f);
            int rawLanguage = PlayerPrefs.GetInt(KeyLanguage, (int)defaultLanguage);
            Language = (GameLanguage)Mathf.Clamp(rawLanguage, 0, 1);
            Localization.SetLanguage(Language);
        }

        public void SetGraphicsQuality(GraphicsQualityPreset preset)
        {
            GraphicsQuality = (GraphicsQualityPreset)Mathf.Clamp((int)preset, 0, 2);
            PlayerPrefs.SetInt(KeyQuality, (int)GraphicsQuality);
            PlayerPrefs.Save();
            ApplyGraphics();
            Changed?.Invoke();
        }

        public void SetAudioVolume(float volume, AudioManager audio = null)
        {
            AudioVolume = ClampFinite(volume, 0f, 1f, 0.8f);
            PlayerPrefs.SetFloat(KeyAudio, AudioVolume);
            PlayerPrefs.Save();
            audio?.SetVolume(AudioVolume);
            Changed?.Invoke();
        }

        public void SetMusicVolume(float volume, AudioManager audio = null)
        {
            MusicVolume = ClampFinite(volume, 0f, 1f, 0.7f);
            PlayerPrefs.SetFloat(KeyMusic, MusicVolume);
            PlayerPrefs.Save();
            audio?.SetMusicVolume(MusicVolume);
            Changed?.Invoke();
        }

        public void SetCameraSensitivity(float sensitivity, InputManager input = null)
        {
            CameraSensitivity = ClampFinite(sensitivity, 0.3f, 3f, 1f);
            PlayerPrefs.SetFloat(KeyCamera, CameraSensitivity);
            PlayerPrefs.Save();
            if (input != null) input.LookSensitivity = CameraSensitivity;
            Changed?.Invoke();
        }

        public void SetControlSensitivity(float sensitivity, InputManager input = null)
        {
            ControlSensitivity = ClampFinite(sensitivity, 0.5f, 2f, 1f);
            PlayerPrefs.SetFloat(KeyControl, ControlSensitivity);
            PlayerPrefs.Save();
            if (input != null) input.ControlSensitivity = ControlSensitivity;
            Changed?.Invoke();
        }

        public void SetLanguage(GameLanguage language)
        {
            Language = language == GameLanguage.Hindi ? GameLanguage.Hindi : GameLanguage.English;
            PlayerPrefs.SetInt(KeyLanguage, (int)Language);
            PlayerPrefs.Save();
            Localization.SetLanguage(Language);
            Changed?.Invoke();
        }

        public void ApplyAll(AudioManager audio, InputManager input)
        {
            ApplyGraphics();
            audio?.SetVolume(AudioVolume);
            audio?.SetMusicVolume(MusicVolume);
            Localization.SetLanguage(Language);
            if (input != null)
            {
                input.LookSensitivity = CameraSensitivity;
                input.ControlSensitivity = ControlSensitivity;
            }
        }

        public void ResetDefaults(AudioManager audio, InputManager input, float defaultVolume = 0.8f,
            GameLanguage defaultLanguage = GameLanguage.English)
        {
            GraphicsQuality = GraphicsQualityPreset.Medium;
            AudioVolume = Mathf.Clamp01(defaultVolume);
            MusicVolume = 0.7f;
            CameraSensitivity = 1f;
            ControlSensitivity = 1f;
            Language = defaultLanguage;

            PlayerPrefs.SetInt(KeyQuality, (int)GraphicsQuality);
            PlayerPrefs.SetFloat(KeyAudio, AudioVolume);
            PlayerPrefs.SetFloat(KeyMusic, MusicVolume);
            PlayerPrefs.SetFloat(KeyCamera, CameraSensitivity);
            PlayerPrefs.SetFloat(KeyControl, ControlSensitivity);
            PlayerPrefs.SetInt(KeyLanguage, (int)Language);
            PlayerPrefs.Save();

            ApplyAll(audio, input);
            Changed?.Invoke();
        }

        private void ApplyGraphics()
        {
            int count = QualitySettings.names != null ? QualitySettings.names.Length : 0;
            if (count > 0)
            {
                int target = Mathf.Clamp((int)GraphicsQuality, 0, count - 1);
                if (QualitySettings.GetQualityLevel() != target)
                    QualitySettings.SetQualityLevel(target, true);
            }
            QualitySettings.shadowDistance = GraphicsQuality == GraphicsQualityPreset.Low ? 18f
                : GraphicsQuality == GraphicsQualityPreset.High ? 50f : 35f;
            QualitySettings.lodBias = GraphicsQuality == GraphicsQualityPreset.Low ? 0.65f
                : GraphicsQuality == GraphicsQualityPreset.High ? 1.25f : 1.0f;
            QualitySettings.globalTextureMipmapLimit = GraphicsQuality == GraphicsQualityPreset.Low ? 1 : 0;
            ApplySceneGraphics();
        }

        public void ApplySceneGraphics()
        {
            var cam = UnityEngine.Camera.main;
            if (cam != null)
            {
                cam.farClipPlane = GraphicsQuality == GraphicsQualityPreset.Low ? 155f
                    : GraphicsQuality == GraphicsQualityPreset.High ? 245f : 200f;
            }
            var terrain = Terrain.activeTerrain;
            if (terrain != null)
            {
                terrain.heightmapPixelError = GraphicsQuality == GraphicsQualityPreset.Low ? 14f
                    : GraphicsQuality == GraphicsQualityPreset.High ? 5f : 8f;
                terrain.basemapDistance = GraphicsQuality == GraphicsQualityPreset.Low ? 55f
                    : GraphicsQuality == GraphicsQualityPreset.High ? 110f : 80f;
                terrain.detailObjectDensity = GraphicsQuality == GraphicsQualityPreset.Low ? 0.15f
                    : GraphicsQuality == GraphicsQualityPreset.High ? 0.5f : 0.35f;
            }
        }

        private static float ClampFinite(float value, float min, float max, float fallback)
            => float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
    }
}
