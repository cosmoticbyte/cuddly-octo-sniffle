#!/usr/bin/env python3
"""Real Phase 7 UI, Inventory, Settings and Save/Load static checks (not Unity compilation or PlayMode)."""
from pathlib import Path
import unittest

ROOT = Path(__file__).resolve().parents[1]


class UiInventorySaveChecks(unittest.TestCase):
    def test_main_menu_and_pause_menu_expose_all_required_buttons(self):
        ui = (ROOT / 'Assets/Game/Scripts/UI/UIManager.cs').read_text()
        for label in ('"Play"', '"Continue"', '"Settings"', '"About"', '"Exit"',
                      '"Resume"', '"Save Game"', '"Load Save"', '"Main Menu"'):
            self.assertIn(label, ui)
        self.assertIn('ApplySafeArea', ui)

    def test_hud_has_minimap_inventory_missions_pause_money_objective_and_time(self):
        hud = (ROOT / 'Assets/Game/Scripts/UI/MobileHud.cs').read_text()
        for symbol in ('MiniMapWidget', 'InventoryButton', 'MissionsButton', 'UpdateObjectiveTracker', 'FormatRupees', '"BAG"', '"MISSIONS"', '"II"'):
            self.assertIn(symbol, hud)

    def test_inventory_supports_slots_icons_descriptions_add_remove_use(self):
        inv = (ROOT / 'Assets/Game/Scripts/Inventory/PlayerInventory.cs').read_text()
        for method in ('TryAdd', 'TryRemove', 'TryUse', 'Capture', 'Restore'):
            self.assertIn(method, inv)
        panel = (ROOT / 'Assets/Game/Scripts/UI/InventoryPanel.cs').read_text()
        for symbol in ('SlotCapacity', 'CreateIconTexture', 'UseSelected', 'RemoveSelected', 'USE ITEM', 'REMOVE 1'):
            self.assertIn(symbol, panel)

    def test_settings_cover_all_five_options(self):
        gs = (ROOT / 'Assets/Game/Scripts/Core/GameSettings.cs').read_text()
        for prop in ('GraphicsQuality', 'AudioVolume', 'MusicVolume', 'CameraSensitivity', 'ControlSensitivity'):
            self.assertIn(prop, gs)
        sp = (ROOT / 'Assets/Game/Scripts/UI/SettingsPanel.cs').read_text()
        for label in ('Graphics Quality', 'Audio Volume', 'Music Volume', 'Camera Sensitivity', 'Control Sensitivity'):
            self.assertIn(label, sp)

    def test_save_data_persists_all_required_fields_and_avoids_sensitive_info(self):
        sm = (ROOT / 'Assets/Game/Scripts/SaveSystem/SaveManager.cs').read_text()
        for field in ('playerPosition', 'playerYaw', 'balance', 'inventory', 'missions', 'hour', 'trackedMissionId', 'HasValidSave', 'DeleteSave'):
            self.assertIn(field, sm)
        low = sm.lower()
        for forbidden in ('password', 'deviceuniqueidentifier', 'imei', 'email'):
            self.assertNotIn(forbidden, low)


if __name__ == '__main__':
    unittest.main(verbosity=2)
