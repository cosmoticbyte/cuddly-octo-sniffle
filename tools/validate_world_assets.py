#!/usr/bin/env python3
"""Real file/data tests, not Unity physics, shader compilation or device tests."""
from pathlib import Path
import math
import re
import struct
import unittest
import wave
import zlib

import yaml

ROOT = Path(__file__).resolve().parents[1]

def definition():
    text=(ROOT/'Assets/Game/Resources/World/SaanjhValley.asset').read_text()
    text=re.sub(r'^%.*\n','',text,flags=re.M)
    text=re.sub(r'^--- !u!\d+ &\d+','---',text,flags=re.M)
    return yaml.safe_load(text)['MonoBehaviour']

class WorldAssets(unittest.TestCase):
    def test_all_original_texture_png_chunks_and_pixels_are_valid(self):
        files=list((ROOT/'Assets/Game/Art/Textures/World').glob('*.png'))
        self.assertEqual(len(files),6)
        for path in files:
            raw=path.read_bytes();self.assertEqual(raw[:8],b'\x89PNG\r\n\x1a\n');offset=8;image=b''
            while offset < len(raw):
                size=struct.unpack('!I',raw[offset:offset+4])[0];tag=raw[offset+4:offset+8]
                data=raw[offset+8:offset+8+size];crc=struct.unpack('!I',raw[offset+8+size:offset+12+size])[0]
                self.assertEqual(crc,zlib.crc32(tag+data)&0xffffffff)
                if tag==b'IHDR': self.assertEqual(struct.unpack('!2I5B',data),(256,256,8,2,0,0,0))
                if tag==b'IDAT': image+=data
                offset+=12+size
            self.assertEqual(len(zlib.decompress(image)),256*(1+256*3))
    def test_original_audio_is_small_mono_loopable_pcm(self):
        for name in ['SaanjhDay','SaanjhNight']:
            with wave.open(str(ROOT/f'Assets/Game/Audio/Environment/{name}.wav'),'rb') as audio:
                self.assertEqual((audio.getnchannels(),audio.getsampwidth(),audio.getframerate(),audio.getnframes()),(1,2,16000,128000))
                samples=struct.unpack('<128000h',audio.readframes(128000))
                self.assertEqual(samples[0],0);self.assertEqual(samples[-1],0)
                self.assertGreater(max(abs(s) for s in samples),100)
                self.assertLess(max(abs(s) for s in samples),32767)
    def test_layout_footprints_leave_connected_centre_road_clear(self):
        # Conservative authored footprint radii, not a simulation of generated colliders.
        radii={0:4.3,1:3.5,2:4.3,3:8,4:4,5:8,6:8,7:4.5,8:1.5,9:11}
        for site in definition()['sites']:
            self.assertGreater(abs(site['position']['x'])-radii[site['kind']],4.5,site['id'])
    def test_all_location_categories_exist_on_both_settlements(self):
        sites=definition()['sites'];self.assertEqual({s['kind'] for s in sites},set(range(10)))
        self.assertGreaterEqual(len([s for s in sites if s['position']['z'] < -45]),10)
        self.assertGreaterEqual(len([s for s in sites if s['position']['z'] > 45]),8)
        self.assertEqual(len({s['id'] for s in sites}),len(sites))
    def test_texture_imports_use_mipmaps_and_android_etc2(self):
        for path in (ROOT/'Assets/Game/Art/Textures/World').glob('*.png.meta'):
            data=yaml.safe_load(path.read_text())['TextureImporter']
            self.assertEqual(data['mipmaps']['enableMipMap'],1);self.assertEqual(data['isReadable'],0)
            platform=data['platformSettings'][0];self.assertEqual(platform['textureFormat'],45);self.assertEqual(platform['maxTextureSize'],256)
    def test_bundled_environment_assets_are_bounded(self):
        paths=[*(ROOT/'Assets/Game/Art/Textures/World').glob('*.png'),*(ROOT/'Assets/Game/Audio/Environment').glob('*.wav')]
        self.assertLess(sum(p.stat().st_size for p in paths),2*1024*1024)
        spawn=definition()['spawn'];self.assertTrue(all(math.isfinite(spawn[k]) for k in ['x','y','z']))
        self.assertLess(spawn['z'],-45)

if __name__=='__main__':unittest.main(verbosity=2)
