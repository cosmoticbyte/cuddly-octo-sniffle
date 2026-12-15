#!/usr/bin/env python3
"""Source/asset checks only. Does NOT compile C# or simulate Unity."""
import json
import re
from pathlib import Path

import tree_sitter_c_sharp
import yaml
from tree_sitter import Language, Parser

ROOT = Path(__file__).resolve().parents[1]
parser = Parser(Language(tree_sitter_c_sharp.language()))
errors = []
checks = 0

def check(ok, message):
    global checks
    checks += 1
    if not ok:
        errors.append(message)

def unity_yaml(path):
    text = path.read_text()
    text = re.sub(r'^%.*\n', '', text, flags=re.M)
    text = re.sub(r'^--- !u!\d+ &\d+', '---', text, flags=re.M)
    return list(yaml.safe_load_all(text))

scripts = sorted((ROOT / 'Assets').rglob('*.cs'))
for path in scripts:
    tree = parser.parse(path.read_bytes())
    check(not tree.root_node.has_error, f'C# syntax error: {path.relative_to(ROOT)}')
    if '/Scripts/' in str(path):
        check('using UnityEditor' not in path.read_text(), f'Editor dependency in runtime: {path}')

for path in [ROOT/'Packages/manifest.json', *(ROOT/'Assets').rglob('*.asmdef')]:
    try:
        json.loads(path.read_text())
        check(True, str(path))
    except ValueError:
        check(False, f'Invalid JSON: {path}')

metas = list((ROOT/'Assets').rglob('*.meta'))
guids = {}
for meta in metas:
    data = yaml.safe_load(meta.read_text())
    guid = data['guid']
    check(guid not in guids, f'Duplicate GUID in {meta}')
    guids[guid] = meta
for path in (ROOT/'Assets').rglob('*'):
    if path.name.startswith('.') or path.suffix == '.meta':
        continue
    check(Path(str(path)+'.meta').exists(), f'Missing .meta: {path}')

# Unity package-owned source GUIDs cross-checked against Unity Graphics 6000.0/staging.
external_guids = {'bf2edee5c58d82540a51f03df9d42094', 'de640fe3d0db1804a85f9fc8f5cadab6', '933532a4fcc9baf4fa0491de14d08ed7', '69c1f799e772cb6438f56c23efccb782', '0000000000000000e000000000000000', '0000000000000000f000000000000000'}
assets = [*(ROOT/'Assets').rglob('*.prefab'), *(ROOT/'Assets').rglob('*.unity'), *(ROOT/'Assets').rglob('*.asset'),
          *(ROOT/'Assets').rglob('*.terrainlayer'), *(ROOT/'Assets').rglob('*.mat'), *(ROOT/'ProjectSettings').glob('*.asset')]
for path in assets:
    try:
        unity_yaml(path)
        check(True, str(path))
    except yaml.YAMLError as exception:
        check(False, f'Invalid YAML {path}: {exception}')
    anchors = set(re.findall(r'^--- !u!\d+ &(-?\d+)', path.read_text(), flags=re.M))
    for file_id in re.findall(r'\{fileID: (-?\d+)\s*\}', path.read_text()):
        check(file_id == '0' or file_id in anchors, f'Unresolved internal fileID {file_id} in {path}')
    for guid in re.findall(r'guid: ([a-f0-9]{32})', path.read_text()):
        check(guid in guids or guid in external_guids, f'Unresolved GUID {guid} in {path}')

build = unity_yaml(ROOT/'ProjectSettings/EditorBuildSettings.asset')[0]['EditorBuildSettings']
check([Path(x['path']).stem for x in build['m_Scenes']] == ['Bootstrap','MainMenu','Loading','TestArea','SaanjhValley'], 'Wrong scene order')
for scene in build['m_Scenes']:
    check(scene['enabled'] == 1 and (ROOT/scene['path']).exists(), 'Disabled/missing scene')
settings = unity_yaml(ROOT/'ProjectSettings/ProjectSettings.asset')[0]['PlayerSettings']
check(settings['activeInputHandler'] == 1, 'Input System not selected')
check(settings['AndroidTargetArchitectures'] == 2, 'ARM64 not selected')
check(settings['scriptingBackend']['Android'] == 1, 'IL2CPP not selected')
check(settings['allowedAutorotateToPortrait'] == 0 and settings['allowedAutorotateToLandscapeLeft'] == 1, 'Orientation invalid')
runtime_assembly = json.loads((ROOT/'Assets/Game/Scripts/SheruBhai.Runtime.asmdef').read_text())
check('UnityEngine.UI' in runtime_assembly['references'], 'uGUI assembly must be UnityEngine.UI, not its package name')
prefab = ROOT/'Assets/Game/Prefabs/Player/SheruPlayer.prefab'
check(prefab.exists(), 'Missing integrated player prefab')
if prefab.exists():
    text = prefab.read_text()
    for path in ['Player/PlayerAvatar.cs', 'Player/PlayerMotor.cs', 'Player/PlayerRegistration.cs',
                 'Interaction/PlayerInteractor.cs', 'Inventory/PlayerInventory.cs']:
        meta = yaml.safe_load((ROOT/'Assets/Game/Scripts'/Path(path + '.meta')).read_text())
        check(text.count(meta['guid']) == 1, 'Player prefab component missing/duplicated: ' + path)
    check('m_Height: 1.9' in text and 'm_MinMoveDistance: 0' in text, 'Player collider geometry mismatch')
check('DefaultExecutionOrder(1000)' in (ROOT/'Assets/Game/Scripts/Input/InputFrameEnd.cs').read_text(), 'Transient input must survive camera LateUpdate')
# Phase 2 player controller & mobile camera pass: explicit run button, user camera distance adjustment,
# Animator generation path and placeholder fallback, plus their tests.
hud_text = (ROOT/'Assets/Game/Scripts/UI/MobileHud.cs').read_text()
touch_text = (ROOT/'Assets/Game/Scripts/UI/TouchControlSurface.cs').read_text()
input_text = (ROOT/'Assets/Game/Scripts/Input/InputManager.cs').read_text()
camera_text = (ROOT/'Assets/Game/Scripts/Camera/ThirdPersonCamera.cs').read_text()
player_settings_text = (ROOT/'Assets/Game/Scripts/Player/PlayerControllerSettings.cs').read_text()
controller_text = (ROOT/'Assets/Game/ScriptableObjects/PlayerControllerSettings.asset').read_text()
check('TouchControlKind.Run' in hud_text and '"Run"' in hud_text and 'SetMobileRun(true)' in touch_text,
      'Mobile HUD must expose an explicit RUN touch control')
check('SetMobileRun(false)' in touch_text and 'case TouchControlKind.Run' in touch_text and 'RunHeld' in input_text,
      'RUN touch control must be hold-to-run and reset on release')
check('AddMobileZoom' in touch_text and 'PinchZoomGain' in touch_text and 'AddMobileZoom(float delta)' in input_text,
      'Look surface must support two-finger pinch zoom into InputManager')
check('public float Zoom' in input_text and 'mobileZoom' in input_text and 'mobileZoom = 0f' in input_text,
      'InputManager must expose transient Zoom input cleared each frame')
check('ClampCameraDistance' in player_settings_text
      and 'minCameraDistance: 2.4' in controller_text and 'maxCameraDistance: 6.2' in controller_text and 'zoomStep: 1.2' in controller_text,
      'PlayerControllerSettings must define the camera distance range and zoom step')
check('ClampCameraDistance' in camera_text and 'input.Zoom' in camera_text and 'RequestedDistance' in camera_text,
      'ThirdPersonCamera must apply user distance adjustment through the settings range')
anim_setup = ROOT/'Assets/Game/Editor/PlayerAnimationSetup.cs'
driver = ROOT/'Assets/Game/Scripts/Player/PlayerAnimatorDriver.cs'
check(anim_setup.exists() and 'Build Player Animator' in anim_setup.read_text()
      and 'AnimatorController.CreateAnimatorControllerAtPath' in anim_setup.read_text()
      and 'AnimationUtility.SetEditorCurve' in anim_setup.read_text(),
      'Editor player animation generator must exist and generate clips/controller')
check(driver.exists() and 'class PlayerAnimatorDriver' in driver.read_text()
      and 'SpeedParameter' in driver.read_text() and 'LandTrigger' in driver.read_text(),
      'PlayerAnimatorDriver must drive the generated controller from PlayerMotor state')
check('UseAnimator' in (ROOT/'Assets/Game/Scripts/Player/ProceduralCharacter.cs').read_text()
      and 'animator.runtimeAnimatorController' in (ROOT/'Assets/Game/Scripts/Player/PlayerAvatar.cs').read_text(),
      'PlayerAvatar must wire an assigned Animator and defer procedural joints')
check('animatorController:' in (ROOT/'Assets/Game/Resources/PlayerDefinition.asset').read_text(),
      'PlayerDefinition must carry the optional animatorController field')
for symbol in ['defaultState', 'AddAnyStateTransition', 'AddTransition', 'AnimatorConditionMode', 'SetAnimationClipSettings',
               'm_LocalPosition']:
    check(symbol in anim_setup.read_text(), 'PlayerAnimationSetup relies on missing reference ' + symbol)
check('ProceduralCharacter' in anim_setup.read_text() and 'PlayerAnimatorDriver.IdleState' in anim_setup.read_text(),
      'Generator must share state names with the runtime driver')
edit_tests = (ROOT/'Assets/Game/Tests/EditMode/PlayerStateTests.cs').read_text()
play_tests = (ROOT/'Assets/Game/Tests/PlayMode/PlayerControllerTests.cs').read_text()
check('ClampCameraDistance' in edit_tests, 'EditMode camera distance range test missing')
for test_name in ['RunButtonRaisesSpeedOnTopOfJoystickWithoutReplacingIt', 'CameraDistanceZoomAdjustsWithinTunableRangeAndObeysInputGating',
                  'TouchControlsStayInsideSafeAreaAcrossAndroidResolutions']:
    check(test_name in play_tests, 'PlayMode Phase 2 test missing: ' + test_name)
# Phase 1 foundation: Bootstrap/GameBootstrap entry, Loading scene presenter, state controller, localization.
for name in ['GameBootstrap','GameStateController','SceneManagerController','Localization']:
    check(sum(bool(re.search(r'\bclass ' + name + r'\b', p.read_text())) for p in scripts) == 1, f'Phase 1 foundation class missing/duplicated: {name}')
bootstrap_text = (ROOT/'Assets/Game/Scenes/Bootstrap.unity').read_text()
game_bootstrap_guid = yaml.safe_load((ROOT/'Assets/Game/Scripts/Core/GameBootstrap.cs.meta').read_text())['guid']
check(game_bootstrap_guid in bootstrap_text, 'Bootstrap scene must reference the GameBootstrap component')
loading_text = (ROOT/'Assets/Game/Scenes/Loading.unity').read_text()
loading_guid = yaml.safe_load((ROOT/'Assets/Game/Scripts/UI/LoadingScreen.cs.meta').read_text())['guid']
check(loading_guid in loading_text, 'Loading scene must reference the LoadingScreen component')
check('loadingScene: Loading' in (ROOT/'Assets/Game/Resources/FoundationSettings.asset').read_text(), 'FoundationSettings must name the Loading scene')
setup_text = (ROOT/'Assets/Game/Editor/FoundationSetup.cs').read_text()
check('EditorApplication.delayCall += ReportConfigurationOnce' in setup_text and 'Configure();\n            SessionState' not in setup_text, 'FoundationSetup must not auto-apply configuration on Editor load')
builder_text = (ROOT/'Assets/Game/Editor/AndroidReleaseBuilder.cs').read_text()
check('Assets/Game/Scenes/Loading.unity' in builder_text and builder_text.index('Assets/Game/Scenes/TestArea.unity') < builder_text.index('Assets/Game/Scenes/SaanjhValley.unity'), 'AndroidReleaseBuilder build scene order drift')
world = unity_yaml(ROOT/'Assets/Game/Resources/World/SaanjhValley.asset')[0]['MonoBehaviour']
check(len(world['sites']) >= 16, 'World landmarks missing')
check(len({site['id'] for site in world['sites']}) == len(world['sites']), 'Duplicate landmark IDs')
check(set(range(10)) <= {site['kind'] for site in world['sites']}, 'A requested location category is missing')
check(world['spawn']['z'] < -45, 'Player must start in village')
check(all(abs(s['position']['x']) < 100 and abs(s['position']['z']) < 130 for s in world['sites']), 'Location outside flat playable area')
check('Terrain.CreateTerrainGameObject' in (ROOT/'Assets/Game/Scripts/World/WorldBootstrap.cs').read_text(), 'Native Terrain integration missing')
check('StaticOcclusionCulling.Compute()' in (ROOT/'Assets/Game/Editor/WorldSceneTools.cs').read_text(), 'Native occlusion bake tooling missing')
check((ROOT/'Assets/Game/Art/Shaders/SaanjhSky.shader').exists(), 'World sky shader missing')
bike_prefab = ROOT/'Assets/Game/Prefabs/Vehicles/Raahi125.prefab'
check(bike_prefab.exists(), 'Missing integrated motorcycle prefab')
if bike_prefab.exists():
    btext = bike_prefab.read_text()
    check('Rigidbody:' in btext and 'BoxCollider:' in btext and 'm_CollisionDetection: 2' in btext, 'Motorcycle Rigidbody/BoxCollider physics config mismatch')
    for path in ['Vehicles/MotorcycleController.cs', 'Vehicles/MotorcycleInteractable.cs',
                 'Vehicles/MotorcycleVisuals.cs', 'Vehicles/MotorcycleAudio.cs']:
        meta = yaml.safe_load((ROOT/'Assets/Game/Scripts'/Path(path + '.meta')).read_text())
        check(btext.count(meta['guid']) == 1, 'Motorcycle prefab component missing/duplicated: ' + path)
bike_asset = ROOT/'Assets/Game/Resources/Vehicles/Raahi125.asset'
check(bike_asset.exists(), 'Missing motorcycle definition asset')
check('motorcyclePrefab' in world and 'vehicleSpawn' in world, 'SaanjhValley missing drivable motorcycle reference/spawn')
check('kiranaShop' in world and len(world.get('npcs', [])) >= 5, 'SaanjhValley missing Phase 5 shop catalog or 5 NPC definitions')
check((ROOT/'Assets/Game/Resources/LifeSimulationSettings.asset').exists(), 'Missing LifeSimulationSettings asset')
check((ROOT/'Assets/Game/Resources/Shops/KiranaShop.asset').exists(), 'Missing KiranaShop asset')
check((ROOT/'Assets/Game/Resources/Missions/CommunityCheck.asset').exists(), 'Missing CommunityCheck mission asset')
check((ROOT/'Assets/Game/Resources/Missions/VillageDelivery.asset').exists(), 'Missing VillageDelivery mission asset')
check((ROOT/'Assets/Game/Resources/Missions/MechanicJob.asset').exists(), 'Missing MechanicJob mission asset')
check((ROOT/'Assets/Game/Resources/Missions/TownErrand.asset').exists(), 'Missing TownErrand mission asset')
check((ROOT/'Assets/Game/Scripts/UI/InventoryPanel.cs').exists(), 'Missing Phase 7 InventoryPanel')
check((ROOT/'Assets/Game/Scripts/UI/SettingsPanel.cs').exists(), 'Missing Phase 7 SettingsPanel')
check((ROOT/'Assets/Game/Scripts/UI/AboutPanel.cs').exists(), 'Missing Phase 7 AboutPanel')
check((ROOT/'Assets/Game/Scripts/UI/MiniMapWidget.cs').exists(), 'Missing Phase 7 MiniMapWidget')
check('NavMeshBuilder.BuildNavMeshData' in (ROOT/'Assets/Game/Scripts/World/WorldNavMesh.cs').read_text(), 'Runtime NavMeshBuilder integration missing')
required = ['GameManager','SceneManagerController','PlayerManager','InputManager','AudioManager','UIManager',
            'SaveManager','MissionManager','EconomyManager','WorldManager']
for name in required:
    check(sum(bool(re.search(r'\bclass '+name+r'\b', p.read_text())) for p in scripts) == 1, f'Manager missing/duplicated: {name}')
check(sum('public static GameManager Instance' in p.read_text() for p in scripts) == 1, 'Composition root singleton missing')

# Phase 1 C# cross-reference sanity (tree-sitter only, not a compiler): catch obvious
# breakages such as calling a method that no longer exists on a repository type.
declared_methods = {}
for path in scripts:
    src = path.read_text()
    methods = set(re.findall(r'\b(?:public|private|protected|internal)\s+(?:static\s+|sealed\s+|override\s+|virtual\s+)*[\w<>\[\],.?\s]+?\s+(\w+)\s*\(', src))
    methods.update(re.findall(r'\b(?:public|private|protected|internal)\s+(\w+)\s*\(', src))
    declared_methods[path.stem] = methods
for path in scripts:
    stem = path.stem
    if not stem.endswith('Tests'):
        continue
    text = path.read_text()
    for match in re.finditer(r'\b(?:game|GameManager\.Instance)\.([A-Z]\w*)\.(\w+)\s*\(', text):
        member, method = match.groups()
        if method in ('ToString', 'GetHashCode', 'Equals', 'GetType'):
            continue
        owner = {'UI': 'UIManager', 'Scenes': 'SceneManagerController', 'States': 'GameStateController',
                 'Saves': 'SaveManager', 'Missions': 'MissionManager', 'Players': 'PlayerManager',
                 'Progression': 'ProgressionManager', 'Economy': 'EconomyManager', 'World': 'WorldManager',
                 'Needs': 'PlayerNeeds', 'Input': 'InputManager', 'Audio': 'AudioManager',
                 'UserSettings': 'GameSettings', 'Settings': 'FoundationSettings'}.get(member, member)
        if owner in declared_methods:
            check(method in declared_methods[owner], f'Test calls unknown method {member}.{method}() in {path.relative_to(ROOT)}')

# EditMode Phase1FoundationTests drive Load() through IEnumerator.MoveNext() so iterator bodies run
# synchronously; the signature must stay a plain IEnumerator (not a Unity Coroutine).
check('public IEnumerator Load(string sceneName, Action completed = null)' in (ROOT/'Assets/Game/Scripts/Core/SceneManagerController.cs').read_text(), 'SceneManagerController.Load signature drifted')
print(f'{len(scripts)} C# files parsed; {len(assets)} serialized files checked; {checks} source/asset checks.')
if errors:
    raise SystemExit('\n'.join(errors))
print('PASS — syntax/structure only. Unity compilation, PlayMode, Android build/device tests NOT RUN.')
