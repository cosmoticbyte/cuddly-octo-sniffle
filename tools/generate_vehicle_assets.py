#!/usr/bin/env python3
"""Generate original synthesized motorcycle audio WAV files (stdlib only, reproducible)."""
from pathlib import Path
import math
import random
import struct
import wave

ROOT = Path(__file__).resolve().parents[1]
AUDIO_DIR = ROOT / 'Assets/Game/Audio/Vehicles'
RATE = 16000


def write_wav(path: Path, samples):
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), 'wb') as audio:
        audio.setnchannels(1)
        audio.setsampwidth(2)
        audio.setframerate(RATE)
        clamped = [max(-32000, min(32000, int(s * 32000.0))) for s in samples]
        clamped[0] = 0
        clamped[-1] = 0
        audio.writeframes(struct.pack('<' + str(len(clamped)) + 'h', *clamped))


def generate_engine_loop():
    # 2.0 seconds exact integer cycle count for seamless looping at 16 kHz.
    # 28 Hz fundamental (~1680 RPM 4-stroke single-cylinder firing at 14 Hz / 28 Hz exhaust harmonics).
    count = RATE * 2
    rng = random.Random(4125)
    noise_lp = 0.0
    samples = []
    for i in range(count):
        t = i / RATE
        # Exact integer frequencies over 2.0s window -> periodic wrap with zero discontinuity.
        f0 = 28.0
        pulse = (
            0.40 * math.sin(2.0 * math.pi * f0 * t)
            + 0.28 * math.sin(2.0 * math.pi * (f0 * 2.0) * t + 0.4)
            + 0.16 * math.sin(2.0 * math.pi * (f0 * 3.0) * t + 1.1)
            + 0.09 * math.sin(2.0 * math.pi * (f0 * 4.0) * t + 0.2)
            + 0.05 * math.sin(2.0 * math.pi * (f0 * 6.0) * t)
        )
        # Subtle 14 Hz 4-stroke combustion envelope
        env = 0.78 + 0.22 * math.sin(2.0 * math.pi * 14.0 * t)
        # Gentle filtered exhaust air texture
        noise_lp = 0.88 * noise_lp + 0.12 * (rng.random() * 2.0 - 1.0)
        # Soft clip for warm commuter muffler character
        raw = math.tanh((pulse * env + noise_lp * 0.14) * 1.15) * 0.55
        # Short edge taper on first/last 8 samples guarantees zero-crossing loop endpoints
        edge = min(1.0, i / 8.0, (count - 1 - i) / 8.0)
        samples.append(raw * edge)
    write_wav(AUDIO_DIR / 'RaahiEngineLoop.wav', samples)


def generate_engine_start():
    # 0.65 seconds: electric starter motor cranking + initial combustion catch.
    count = int(RATE * 0.65)
    rng = random.Random(4126)
    phase = 0.0
    crank_phase = 0.0
    samples = []
    for i in range(count):
        t = i / RATE
        progress = i / (count - 1)
        # Starter motor whir (rises from 110 Hz to 195 Hz, fades as engine catches)
        starter_freq = 110.0 + 85.0 * min(1.0, progress * 1.3)
        crank_phase += 2.0 * math.pi * starter_freq / RATE
        starter_env = max(0.0, 1.0 - max(0.0, (progress - 0.55) / 0.35))
        chug = 0.55 + 0.45 * math.sin(2.0 * math.pi * 7.5 * t)
        starter = (0.35 * math.sin(crank_phase) + 0.18 * math.sin(crank_phase * 2.0)) * chug * starter_env

        # Combustion catch kicks in around progress 0.42 and settles toward idle
        catch_env = max(0.0, min(1.0, (progress - 0.38) / 0.18)) * (1.0 - max(0.0, (progress - 0.82) / 0.18))
        eng_freq = 24.0 + 20.0 * math.exp(-max(0.0, progress - 0.45) * 5.0)
        phase += 2.0 * math.pi * eng_freq / RATE
        engine = (0.50 * math.sin(phase) + 0.30 * math.sin(phase * 2.0) + 0.15 * math.sin(phase * 3.0)) * catch_env

        puff = (rng.random() * 2.0 - 1.0) * 0.08 * catch_env
        edge = min(1.0, i / 48.0, (count - 1 - i) / 96.0)
        samples.append(math.tanh((starter + engine + puff) * 1.2) * 0.62 * edge)
    write_wav(AUDIO_DIR / 'RaahiEngineStart.wav', samples)


def generate_impact():
    # 0.35 seconds: damped low thud + short metallic chassis rattle.
    count = int(RATE * 0.35)
    rng = random.Random(4127)
    lp = 0.0
    samples = []
    for i in range(count):
        t = i / RATE
        thud_env = math.exp(-t * 16.0)
        rattle_env = math.exp(-t * 28.0)
        thud = math.sin(2.0 * math.pi * (88.0 - 40.0 * min(1.0, t * 5.0)) * t) * thud_env
        clank = (0.5 * math.sin(2.0 * math.pi * 245.0 * t) + 0.3 * math.sin(2.0 * math.pi * 390.0 * t)) * rattle_env
        lp = 0.72 * lp + 0.28 * (rng.random() * 2.0 - 1.0)
        edge = min(1.0, i / 16.0, (count - 1 - i) / 64.0)
        samples.append(math.tanh((thud * 0.75 + clank * 0.28 + lp * 0.35 * rattle_env) * 1.3) * 0.68 * edge)
    write_wav(AUDIO_DIR / 'RaahiImpact.wav', samples)


if __name__ == '__main__':
    generate_engine_loop()
    generate_engine_start()
    generate_impact()
    print('Generated original motorcycle audio assets in', AUDIO_DIR.relative_to(ROOT))
