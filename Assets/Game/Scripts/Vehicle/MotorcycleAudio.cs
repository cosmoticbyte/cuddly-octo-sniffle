using UnityEngine;

namespace SheruBhai.Vehicle
{
    public sealed class MotorcycleAudio : MonoBehaviour
    {
        private AudioSource engineLoop;
        private AudioSource oneShot;
        private MotorcycleDefinition definition;
        private float currentPitch = 0.72f;
        private float currentVolume;
        private float nextImpactTime;

        public void Initialize(MotorcycleDefinition def)
        {
            definition = def;
            if (engineLoop == null)
            {
                engineLoop = gameObject.AddComponent<AudioSource>();
                engineLoop.loop = true;
                engineLoop.playOnAwake = false;
                engineLoop.spatialBlend = 0.6f;
                engineLoop.minDistance = 2.5f;
                engineLoop.maxDistance = 28f;
                engineLoop.volume = 0f;
            }
            if (oneShot == null)
            {
                oneShot = gameObject.AddComponent<AudioSource>();
                oneShot.loop = false;
                oneShot.playOnAwake = false;
                oneShot.spatialBlend = 0.6f;
                oneShot.minDistance = 2.5f;
                oneShot.maxDistance = 28f;
            }
            if (definition != null && definition.engineLoopClip != null)
                engineLoop.clip = definition.engineLoopClip;
        }

        public void PlayEngineStart()
        {
            if (oneShot != null && definition != null && definition.engineStartClip != null)
                oneShot.PlayOneShot(definition.engineStartClip, 0.55f);
        }

        public void PlayImpact(float relativeSpeed)
        {
            if (oneShot == null || definition == null || definition.impactClip == null) return;
            if (relativeSpeed < 1.8f || Time.time < nextImpactTime) return;
            nextImpactTime = Time.time + 0.25f;
            float scale = Mathf.Clamp01((relativeSpeed - 1.5f) / 10f);
            oneShot.pitch = Mathf.Lerp(0.88f, 1.15f, scale);
            oneShot.PlayOneShot(definition.impactClip, Mathf.Lerp(0.18f, 0.7f, scale));
        }

        public void UpdateEngine(EngineState state, float rpmNormalized, float dt)
        {
            if (engineLoop == null || engineLoop.clip == null) return;
            bool active = state == EngineState.Running || state == EngineState.Starting;
            if (active && !engineLoop.isPlaying) engineLoop.Play();
            float targetPitch = Mathf.Lerp(0.74f, 1.95f, Mathf.Clamp01(rpmNormalized));
            float targetVolume = state == EngineState.Running
                ? Mathf.Lerp(0.18f, 0.42f, Mathf.Clamp01(rpmNormalized))
                : state == EngineState.Starting ? 0.14f : 0f;
            float blend = 1f - Mathf.Exp(-10f * Mathf.Max(0.001f, dt));
            currentPitch = Mathf.Lerp(currentPitch, targetPitch, blend);
            currentVolume = Mathf.Lerp(currentVolume, targetVolume, blend);
            engineLoop.pitch = currentPitch;
            engineLoop.volume = currentVolume;
            if (!active && currentVolume < 0.005f && engineLoop.isPlaying) engineLoop.Stop();
        }

        public void StopAll()
        {
            if (engineLoop != null && engineLoop.isPlaying) engineLoop.Stop();
            if (oneShot != null && oneShot.isPlaying) oneShot.Stop();
            currentVolume = 0f;
        }
    }
}
