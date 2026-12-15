#!/usr/bin/env python3
"""Real Phase 6 mission, economy and progression asset/data tests (not Unity compilation or PlayMode)."""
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


class MissionsEconomyAssets(unittest.TestCase):
    def test_three_core_missions_exist_with_valid_objectives_rewards_and_unlocks(self):
        expected = {
            'Assets/Game/Resources/Missions/VillageDelivery.asset': ('saanjh.mission.village_delivery', 'npc.shopkeeper.ramesh', 1, 'unlock.kirana_discount'),
            'Assets/Game/Resources/Missions/MechanicJob.asset': ('saanjh.mission.mechanic_job', 'npc.mechanic.rafiq', 2, 'unlock.garage_tuning'),
            'Assets/Game/Resources/Missions/TownErrand.asset': ('saanjh.mission.town_errand', 'npc.resident.kamla', 2, 'unlock.bazaar_courier'),
        }
        seen_ids = set()
        for rel, (mid, giver, steps, unlock) in expected.items():
            m = load_yaml(rel)
            self.assertEqual(m['id'], mid)
            self.assertNotIn(mid, seen_ids)
            seen_ids.add(mid)
            self.assertTrue(m['title'])
            self.assertTrue(m['description'])
            self.assertEqual(m['giverNpcId'], giver)
            self.assertEqual(m['requiredProgress'], steps)
            self.assertGreater(m['reward'], 0)
            self.assertEqual(m['unlockActivityId'], unlock)
            self.assertTrue(m['unlockActivityTitle'])

            objs = m['objectives']
            self.assertEqual(len(objs), steps)
            obj_ids = set()
            for obj in objs:
                self.assertTrue(obj['objectiveId'])
                self.assertNotIn(obj['objectiveId'], obj_ids)
                obj_ids.add(obj['objectiveId'])
                self.assertTrue(obj['description'])
                p = obj['markerPosition']
                self.assertTrue(all(math.isfinite(p[k]) for k in ('x', 'y', 'z')))
                self.assertLess(abs(p['x']), 100)
                self.assertLess(abs(p['z']), 130)
                # Keep mission objective markers clear of x=0 centre road strip
                self.assertGreater(abs(p['x']), 4.5, f'{mid}/{obj["objectiveId"]} too close to road centerline')

    def test_npcs_wire_all_three_phase6_missions_with_complete_dialogue_states(self):
        pairs = [
            ('Assets/Game/Resources/NPCs/RameshKirana.asset', 'Assets/Game/Resources/Missions/VillageDelivery.asset'),
            ('Assets/Game/Resources/NPCs/UstadRafiq.asset', 'Assets/Game/Resources/Missions/MechanicJob.asset'),
            ('Assets/Game/Resources/NPCs/KamlaChachi.asset', 'Assets/Game/Resources/Missions/TownErrand.asset'),
        ]
        for npc_rel, mission_rel in pairs:
            npc = load_yaml(npc_rel)
            mission_meta = (ROOT / (mission_rel + '.meta')).read_text()
            guid = re.search(r'guid:\s*([0-9a-f]{32})', mission_meta).group(1)
            self.assertEqual(npc['offeredMission'].get('guid'), guid)
            self.assertGreaterEqual(len(npc['missionOfferLines']), 2)
            self.assertGreaterEqual(len(npc['missionActiveLines']), 1)
            self.assertGreaterEqual(len(npc['missionCompleteLines']), 1)
            self.assertGreaterEqual(len(npc['missionFailedLines']), 1)

        kamla = load_yaml('Assets/Game/Resources/NPCs/KamlaChachi.asset')
        self.assertGreaterEqual(len(kamla['missionReturnLines']), 1)

    def test_world_bootstrap_spawns_all_world_objective_interactables(self):
        src = (ROOT / 'Assets/Game/Scripts/World/WorldBootstrap.cs').read_text()
        for pair in (
            ('saanjh.mission.village_delivery', 'deliver_ration'),
            ('saanjh.mission.mechanic_job', 'collect_parts'),
            ('saanjh.mission.mechanic_job', 'repair_workbench'),
            ('saanjh.mission.town_errand', 'collect_spices'),
        ):
            self.assertIn(pair[0], src)
            self.assertIn(pair[1], src)

    def test_economy_uses_indian_rupee_symbol_and_single_payout_guard(self):
        econ = (ROOT / 'Assets/Game/Scripts/Economy/EconomyManager.cs').read_text()
        self.assertIn('\\u20B9', econ)
        self.assertIn('CalculateReward', econ)
        mm = (ROOT / 'Assets/Game/Scripts/Missions/MissionManager.cs').read_text()
        self.assertIn('rewardPaid', mm)
        self.assertIn('TryCompleteObjective', mm)


if __name__ == '__main__':
    unittest.main(verbosity=2)
