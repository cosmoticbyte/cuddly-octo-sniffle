#!/usr/bin/env python3
"""Real vehicle asset/data checks, not Unity physics, compilation or device tests."""
from pathlib import Path
import math
import re
import struct
import unittest
import wave

import yaml

ROOT = Path(__file__).resolve().parents[1]


def load_yaml(rel_path: str):
    text = (ROOT / rel_path).read_text()
    text = re.sub(r'^%.*\n', '', text, flags=re.M)
    text = re.sub(r'^--- !u!\d+ &\d+', '---', text, flags=re.M)
    return list(yaml.safe_load_all(text))


class VehicleAssets(unittest.TestCase):
    def test_motorcycle_audio_clips_are_valid_mono_pcm(self):
        expected = {
            'RaahiEngineLoop.wav': 32000,   # 2.0s @ 16 kHz
            'RaahiEngineStart.wav': 10400,  # 0.65s @ 16 kHz
            'RaahiImpact.wav': 5600,        # 0.35s @ 16 kHz
        }
        for name, frames in expected.items():
            path = ROOT / 'Assets/Game/Audio/Vehicles' / name
            self.assertTrue(path.exists(), f'Missing {name}')
            with wave.open(str(path), 'rb') as audio:
                self.assertEqual(
                    (audio.getnchannels(), audio.getsampwidth(), audio.getframerate(), audio.getnframes()),
                    (1, 2, 16000, frames),
                )
                samples = struct.unpack(f'<{frames}h', audio.readframes(frames))
                self.assertEqual(samples[0], 0, f'{name} must start on zero crossing')
                self.assertEqual(samples[-1], 0, f'{name} must end on zero crossing')
                self.assertGreater(max(abs(s) for s in samples), 200)
                self.assertLess(max(abs(s) for s in samples), 32767)

    def test_motorcycle_definition_tuning_is_physically_sane(self):
        cfg = load_yaml('Assets/Game/Resources/Vehicles/Raahi125.asset')[0]['MonoBehaviour']
        self.assertEqual(cfg['id'], 'raahi.125')
        self.assertGreater(cfg['mass'], 80)
        self.assertLess(cfg['mass'], 250)
        self.assertGreater(cfg['maxForwardSpeed'], 10)
        self.assertLess(cfg['maxForwardSpeed'], 30)
        self.assertGreater(cfg['maxReverseSpeed'], 0.5)
        self.assertLess(cfg['maxReverseSpeed'], 4.0)
        self.assertGreater(cfg['brakeDeceleration'], cfg['acceleration'])
        self.assertGreater(cfg['wheelRadius'], 0.2)
        self.assertLess(cfg['maxLeanAngle'], 40)
        self.assertNotEqual(cfg['prefab']['guid'], '')
        self.assertNotEqual(cfg['engineLoopClip']['guid'], '')
        self.assertNotEqual(cfg['engineStartClip']['guid'], '')
        self.assertNotEqual(cfg['impactClip']['guid'], '')

    def test_motorcycle_prefab_has_rigidbody_collider_and_scripts(self):
        docs = load_yaml('Assets/Game/Prefabs/Vehicles/Raahi125.prefab')
        rb = next(d['Rigidbody'] for d in docs if 'Rigidbody' in d)
        box = next(d['BoxCollider'] for d in docs if 'BoxCollider' in d)
        self.assertEqual(rb['m_UseGravity'], 1)
        self.assertEqual(rb['m_IsKinematic'], 0)
        self.assertEqual(rb['m_CollisionDetection'], 2)  # ContinuousDynamic
        self.assertEqual(rb['m_Interpolate'], 1)
        self.assertEqual(box['m_IsTrigger'], 0)
        self.assertGreater(box['m_Size']['z'], 1.4)

    def test_world_vehicle_spawn_is_on_village_road_and_clear_of_centerline_and_sites(self):
        world = load_yaml('Assets/Game/Resources/World/SaanjhValley.asset')[0]['MonoBehaviour']
        vspawn = world['vehicleSpawn']
        pspawn = world['spawn']
        self.assertTrue(all(math.isfinite(vspawn[k]) for k in ('x', 'y', 'z')))
        self.assertLess(vspawn['z'], -45, 'Vehicle should spawn in Peepalgaon village')
        # Parked along right side of the 8 m road (-4..+4), leaving centerline x=0 clear for on-foot route tests
        self.assertGreater(abs(vspawn['x']), 2.0)
        self.assertLess(abs(vspawn['x']), 3.6)
        dist_from_player = math.hypot(vspawn['x'] - pspawn['x'], vspawn['z'] - pspawn['z'])
        self.assertGreater(dist_from_player, 2.5)
        self.assertLess(dist_from_player, 15.0)
        for site in world['sites']:
            d = math.hypot(vspawn['x'] - site['position']['x'], vspawn['z'] - site['position']['z'])
            self.assertGreater(d, 5.0, f'Vehicle spawn too close to {site["id"]}')

    def test_vehicle_audio_assets_stay_within_mobile_budget(self):
        wavs = list((ROOT / 'Assets/Game/Audio/Vehicles').glob('*.wav'))
        self.assertEqual(len(wavs), 3)
        self.assertLess(sum(p.stat().st_size for p in wavs), 256 * 1024)


if __name__ == '__main__':
    unittest.main(verbosity=2)
