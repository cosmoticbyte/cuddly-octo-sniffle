#!/usr/bin/env python3
"""Phase 8 Android release configuration, optimization and static bug audit validator."""
from pathlib import Path
import re
import struct
import unittest
import xml.etree.ElementTree as ET
import zlib

import yaml

ROOT = Path(__file__).resolve().parents[1]


def load_unity_yaml(rel: str):
    text = (ROOT / rel).read_text()
    text = re.sub(r'^%.*\n', '', text, flags=re.M)
    text = re.sub(r'^--- !u!\d+ &\d+', '---', text, flags=re.M)
    return yaml.safe_load(text)


def verify_png(path: Path, expected_w: int, expected_h: int):
    raw = path.read_bytes()
    assert raw[:8] == b'\x89PNG\r\n\x1a\n', f'{path} invalid PNG header'
    w, h = struct.unpack('>II', raw[16:24])
    assert (w, h) == (expected_w, expected_h), f'{path} expected {expected_w}x{expected_h}, got {w}x{h}'
    # Verify IDAT decompresses cleanly
    idx = 8
    idat = bytearray()
    while idx < len(raw):
        length = struct.unpack('>I', raw[idx:idx + 4])[0]
        tag = raw[idx + 4:idx + 8]
        data = raw[idx + 8:idx + 8 + length]
        if tag == b'IDAT':
            idat.extend(data)
        idx += 12 + length
    out = zlib.decompress(bytes(idat))
    assert len(out) == expected_h * (1 + expected_w * 4)


class AndroidReleaseAudit(unittest.TestCase):
    def test_android_player_settings_and_branding_assets(self):
        ps = load_unity_yaml('ProjectSettings/ProjectSettings.asset')['PlayerSettings']
        self.assertEqual(ps['productName'], 'Sheru Bhai')
        self.assertEqual(ps['companyName'], 'Sheru Bhai Studio')
        self.assertEqual(ps['applicationIdentifier']['Android'], 'com.sherubhai.game')
        self.assertEqual(ps['defaultScreenOrientation'], 4)
        self.assertEqual(ps['allowedAutorotateToPortrait'], 0)
        self.assertEqual(ps['allowedAutorotateToPortraitUpsideDown'], 0)
        self.assertEqual(ps['allowedAutorotateToLandscapeLeft'], 1)
        self.assertEqual(ps['allowedAutorotateToLandscapeRight'], 1)
        self.assertEqual(ps['activeInputHandler'], 1)
        self.assertEqual(ps['scriptingBackend']['Android'], 1)  # IL2CPP
        self.assertEqual(ps['AndroidTargetArchitectures'], 2)   # ARM64
        self.assertGreaterEqual(ps['AndroidMinSdkVersion'], 26)
        self.assertGreaterEqual(ps['AndroidTargetSdkVersion'], 34)
        self.assertEqual(ps['AndroidOptimizedFramePacing'], 1)
        self.assertEqual(ps['stripEngineCode'], 1)
        self.assertEqual(ps['forceInternetPermission'], 0)
        self.assertEqual(ps['forceSDCardPermission'], 0)

        icon_path = ROOT / 'Assets/Game/Art/Icons/SheruBhaiIcon.png'
        splash_path = ROOT / 'Assets/Game/Art/Icons/SheruBhaiSplash.png'
        verify_png(icon_path, 512, 512)
        verify_png(splash_path, 1024, 512)

        icon_guid = re.search(r'guid:\s*([0-9a-f]{32})', (ROOT / 'Assets/Game/Art/Icons/SheruBhaiIcon.png.meta').read_text()).group(1)
        splash_guid = re.search(r'guid:\s*([0-9a-f]{32})', (ROOT / 'Assets/Game/Art/Icons/SheruBhaiSplash.png.meta').read_text()).group(1)
        self.assertEqual(ps['m_BuildTargetIcons'][0]['m_Icons'][0]['m_Textures'][0]['guid'], icon_guid)
        self.assertEqual(ps['m_SplashScreenLogos'][0]['logo']['guid'], splash_guid)

    def test_android_manifest_is_valid_landscape_and_permission_minimal(self):
        manifest_path = ROOT / 'Assets/Plugins/Android/AndroidManifest.xml'
        self.assertTrue(manifest_path.exists())
        tree = ET.parse(manifest_path)
        root = tree.getroot()
        self.assertEqual(root.attrib.get('package'), 'com.sherubhai.game')
        # Zero unnecessary permissions requested
        perms = root.findall('uses-permission')
        self.assertEqual(len(perms), 0, f'Unexpected Android permissions: {[p.attrib for p in perms]}')
        text = manifest_path.read_text()
        self.assertIn('sensorLandscape', text)
        self.assertIn('android.hardware.touchscreen', text)

    def test_three_graphics_quality_tiers_and_urp_assets_are_configured(self):
        qs = load_unity_yaml('ProjectSettings/QualitySettings.asset')['QualitySettings']['m_QualitySettings']
        self.assertEqual(len(qs), 3)
        self.assertEqual([q['name'] for q in qs], ['Mobile Low', 'Mobile Medium', 'Mobile High'])
        # Low-end device budget checks
        self.assertEqual(qs[0]['antiAliasing'], 0)
        self.assertEqual(qs[0]['globalTextureMipmapLimit'], 1)
        self.assertLessEqual(qs[0]['shadowDistance'], 20)
        self.assertLess(qs[0]['lodBias'], 0.8)

        low_urp = load_unity_yaml('Assets/Game/Settings/MobileLowURP.asset')['MonoBehaviour']
        med_urp = load_unity_yaml('Assets/Game/Settings/MobileURP.asset')['MonoBehaviour']
        high_urp = load_unity_yaml('Assets/Game/Settings/MobileHighURP.asset')['MonoBehaviour']
        self.assertEqual(low_urp['m_MSAA'], 1)
        self.assertLessEqual(low_urp['m_RenderScale'], 0.8)
        self.assertEqual(low_urp['m_MainLightShadowmapResolution'], 512)
        self.assertEqual(med_urp['m_UseSRPBatcher'], 1)
        self.assertEqual(high_urp['m_UseSRPBatcher'], 1)
        self.assertEqual(high_urp['m_RenderScale'], 1.0)

    def test_runtime_scripts_pass_performance_and_bug_audit(self):
        scripts = sorted((ROOT / 'Assets/Game/Scripts').rglob('*.cs'))
        self.assertGreaterEqual(len(scripts), 60)
        for path in scripts:
            src = path.read_text()
            self.assertNotIn('FindObjectOfType', src, f'Deprecated FindObjectOfType in {path}')
            # Ensure Update() does not invoke scene-wide FindObjectsByType
            m = re.search(r'void\s+Update\s*\(\s*\)\s*\{([\s\S]*?)\n        \}', src)
            if m:
                self.assertNotIn('FindObjectsByType', m.group(1), f'FindObjectsByType inside Update() in {path}')

        self.assertIn('StaticBatchingUtility.Combine(staticBatch.gameObject)', (ROOT / 'Assets/Game/Scripts/World/WorldBootstrap.cs').read_text())
        self.assertIn('ObjectPool<', (ROOT / 'Assets/Game/Scripts/UI/ShopPanel.cs').read_text())
        self.assertIn('ObjectPool<', (ROOT / 'Assets/Game/Scripts/UI/MissionPanel.cs').read_text())
        self.assertTrue((ROOT / 'Assets/Game/Editor/AndroidReleaseBuilder.cs').exists())


if __name__ == '__main__':
    unittest.main(verbosity=2)
