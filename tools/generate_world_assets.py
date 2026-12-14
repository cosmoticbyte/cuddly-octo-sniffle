#!/usr/bin/env python3
"""Small original deterministic texture/audio sources, no external downloads."""
from pathlib import Path
import math
import random
import struct
import wave
import zlib

ROOT = Path(__file__).resolve().parents[1]

def png(path, palette, pattern):
    rng = random.Random(7319)
    rows = []
    for y in range(256):
        row = bytearray([0])
        for x in range(256):
            noise = rng.randrange(-12, 13)
            mortar = pattern == 'brick' and (y % 32 < 3 or (x + (y // 32 % 2) * 32) % 64 < 3)
            for channel in palette:
                row.append(max(0, min(255, int(channel * (0.65 if mortar else 1)) + noise)))
        rows.append(bytes(row))
    def chunk(tag, data):
        return struct.pack('!I',len(data)) + tag + data + struct.pack('!I',zlib.crc32(tag+data)&0xffffffff)
    data = b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR',struct.pack('!2I5B',256,256,8,2,0,0,0))
    data += chunk(b'IDAT',zlib.compress(b''.join(rows),9)) + chunk(b'IEND',b'')
    path.write_bytes(data)

def ambience(path, night):
    rate = 16000; duration = 8; rng = random.Random(91 if night else 42); samples = bytearray(); filtered = 0
    for i in range(rate * duration):
        t = i/rate
        # Periodic envelope fades to silence at loop endpoints; quiet wind + original synthesized calls.
        envelope = math.sin(math.pi*t/duration)**2
        filtered = filtered*0.97 + rng.uniform(-1,1)*0.03
        if night:
            chirp = max(0, math.sin(t*math.pi*10))**12 * math.sin(2*math.pi*3400*t) * 0.035
        else:
            phase = t % 2
            chirp = (math.sin(math.pi*phase/0.25)**2 * math.sin(2*math.pi*(2100*t + 230*math.sin(t*11))))*0.035 if phase < 0.25 else 0
        value = (filtered*0.65+chirp)*envelope
        samples += struct.pack('<h',int(max(-1,min(1,value))*32767))
    with wave.open(str(path),'wb') as f:
        f.setnchannels(1);f.setsampwidth(2);f.setframerate(rate);f.writeframes(samples)

def main():
    textures = ROOT/'Assets/Game/Art/Textures/World'; textures.mkdir(parents=True,exist_ok=True)
    for name,color,pattern in [('Plaster',(184,149,107),'noise'),('Brick',(153,81,52),'brick'),
        ('Grass',(87,109,54),'noise'),('Soil',(142,113,74),'noise'),('Road',(65,65,61),'noise'),('Wood',(105,72,40),'noise')]:
        png(textures/(name+'.png'),color,pattern)
    directory=ROOT/'Assets/Game/Audio/Environment';directory.mkdir(parents=True,exist_ok=True)
    ambience(directory/'SaanjhDay.wav',False);ambience(directory/'SaanjhNight.wav',True)

if __name__=='__main__': main()
