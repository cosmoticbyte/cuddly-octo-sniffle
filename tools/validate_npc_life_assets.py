#!/usr/bin/env python3
"""Real NPC, dialogue, shop and life-simulation asset/data tests (not Unity compilation or PlayMode)."""
from pathlib import Path
import math
import re
import unittest

import yaml

ROOT = Path(__file__).resolve().parents[1]


def load_yaml(rel_path: str):
    text = (ROOT / rel_path).read_text()
    text = re.sub(r'^%.*\n', '', text, flags=re.M)
    text = re.sub(r'^--- !u!\d+ &\d+', '---', text, flags=re.M)
    return yaml.safe_load(text)['MonoBehaviour']


class NpcAndLifeAssets(unittest.TestCase):
    def test_all_five_npc_roles_exist_with_unique_identities_dialogue_and_routines(self):
        npc_files = sorted((ROOT / 'Assets/Game/Resources/NPCs').glob('*.asset'))
        self.assertGreaterEqual(len(npc_files), 5)

        roles = set()
        ids = set()
        names = set()
        distinct_morning_anchors = set()

        for path in npc_files:
            npc = load_yaml(path.relative_to(ROOT).as_posix())
            self.assertTrue(npc['id'])
            self.assertTrue(npc['npcName'])
            self.assertNotIn(npc['id'], ids)
            self.assertNotIn(npc['npcName'], names)
            ids.add(npc['id'])
            names.add(npc['npcName'])
            roles.add(npc['role'])

            self.assertGreaterEqual(npc['interactionRange'], 1.5)
            self.assertLessEqual(npc['interactionRange'], 4.5)
            self.assertGreaterEqual(len(npc['greetingLines']), 2)
            self.assertGreaterEqual(len(npc['schedule']), 3)

            positions = set()
            for slot in npc['schedule']:
                p = slot['position']
                self.assertTrue(all(math.isfinite(p[k]) for k in ('x', 'y', 'z')))
                self.assertLess(abs(p['x']), 100)
                self.assertLess(abs(p['z']), 130)
                # Keep NPC anchor points off the central x=0 road strip so vehicle/route traffic stays clear
                self.assertGreater(abs(p['x']), 4.5, f'{npc["id"]} slot {slot["activityLabel"]} too close to road center')
                positions.add((p['x'], p['z']))

            self.assertGreaterEqual(len(positions), 2, f'{npc["id"]} must have moving routine across day')
            first = npc['schedule'][0]['position']
            distinct_morning_anchors.add((first['x'], first['z']))

        self.assertEqual(roles, {0, 1, 2, 3, 4}, 'Must cover Shopkeeper, Mechanic, VillageResident, Farmer, MissionGiver')
        self.assertGreaterEqual(len(distinct_morning_anchors), 5)

    def test_mission_giver_and_shop_catalog_references_are_wired(self):
        sarpanch = load_yaml('Assets/Game/Resources/NPCs/SarpanchMeeraDevi.asset')
        self.assertEqual(sarpanch['role'], 4)
        self.assertNotEqual(sarpanch['mission'].get('guid', ''), '')
        self.assertGreaterEqual(len(sarpanch['missionOfferLines']), 2)
        self.assertGreaterEqual(len(sarpanch['missionCompleteLines']), 1)

        ramesh = load_yaml('Assets/Game/Resources/NPCs/RameshKirana.asset')
        self.assertEqual(ramesh['role'], 0)
        self.assertNotEqual(ramesh['shopCatalog'].get('guid', ''), '')

        rafiq = load_yaml('Assets/Game/Resources/NPCs/UstadRafiq.asset')
        self.assertEqual(rafiq['role'], 1)
        self.assertNotEqual(rafiq['shopCatalog'].get('guid', ''), '')

    def test_shop_catalogs_have_affordable_unique_items(self):
        for rel in ('Assets/Game/Resources/Shops/KiranaShop.asset', 'Assets/Game/Resources/Shops/GarageShop.asset'):
            shop = load_yaml(rel)
            self.assertTrue(shop['shopId'])
            self.assertTrue(shop['shopName'])
            self.assertGreaterEqual(len(shop['items']), 4)
            seen = set()
            for item in shop['items']:
                self.assertNotIn(item['id'], seen)
                seen.add(item['id'])
                self.assertTrue(item['displayName'])
                self.assertGreater(item['price'], 0)
                self.assertGreaterEqual(item['energyRestore'], 0)
                self.assertGreaterEqual(item['hungerRestore'], 0)
                self.assertGreaterEqual(item['thirstRestore'], 0)

    def test_life_simulation_settings_are_configurable_and_bounded(self):
        cfg = load_yaml('Assets/Game/Resources/LifeSimulationSettings.asset')
        for key in ('startingEnergy', 'startingHunger', 'startingThirst', 'sleepEnergyRestore', 'lowEnergyThreshold'):
            self.assertGreaterEqual(cfg[key], 0)
            self.assertLessEqual(cfg[key], 100)
        self.assertGreater(cfg['sleepDurationHours'], 0)
        self.assertLessEqual(cfg['sleepDurationHours'], 12)
        self.assertGreater(cfg['energyDrainPerGameHour'], 0)
        self.assertGreater(cfg['lowEnergySpeedMultiplier'], 0.4)
        self.assertLess(cfg['lowEnergySpeedMultiplier'], 1.0)

    def test_world_definition_wires_kirana_shop_and_all_five_npcs(self):
        world = load_yaml('Assets/Game/Resources/World/SaanjhValley.asset')
        self.assertNotEqual(world['kiranaShop'].get('guid', ''), '')
        self.assertGreaterEqual(len(world['npcs']), 5)
        self.assertEqual(len({n['guid'] for n in world['npcs']}), len(world['npcs']))


if __name__ == '__main__':
    unittest.main(verbosity=2)
