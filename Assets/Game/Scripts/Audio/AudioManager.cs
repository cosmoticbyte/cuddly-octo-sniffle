using System;
using UnityEngine;

namespace SheruBhai.Audio
{
    public sealed class AudioManager : IDisposable
    {
        private readonly GameObject root;
        private readonly AudioSource music;
        private readonly AudioSource[] effects = new AudioSource[8];
        public float MasterVolume { get; private set; }
        public float MusicVolume { get; private set; } = 0.7f;
        public AudioManager(Transform parent, float volume)
        {
            root = new GameObject("Audio");
            root.transform.SetParent(parent, false);
            music = root.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            for (int i = 0; i < effects.Length; i++)
            {
                effects[i] = root.AddComponent<AudioSource>();
                effects[i].playOnAwake = false;
            }
            SetVolume(volume);
            SetMusicVolume(MusicVolume);
        }
        public void SetVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            AudioListener.volume = MasterVolume;
        }
        public void SetMusicVolume(float volume)
        {
            MusicVolume = Mathf.Clamp01(volume);
            if (music != null) music.volume = MusicVolume;
        }
        public void PlayMusic(AudioClip clip)
        {
            if (music.clip == clip && music.isPlaying) return;
            music.Stop(); music.clip = clip;
            if (clip != null) music.Play();
        }
        public bool PlayEffect(AudioClip clip)
        {
            if (clip == null) return false;
            foreach (var source in effects)
            {
                if (source.isPlaying) continue;
                source.clip = clip; source.Play(); return true;
            }
            return false; // A bounded pool, not unlimited AudioSource allocation.
        }
        public void SetPaused(bool paused) => AudioListener.pause = paused;
        public void Dispose()
        {
            AudioListener.pause = false;
            if (root != null) UnityEngine.Object.Destroy(root);
        }
    }
}
