using System.Collections;
using NUnit.Framework;
using SheruBhai.CameraSystem;
using SheruBhai.Core;
using SheruBhai.Interaction;
using SheruBhai.Inventory;
using SheruBhai.Player;
using SheruBhai.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SheruBhai.Tests
{
    public sealed class PlayerControllerTests
    {
        private GameManager game;
        private PlayerMotor motor;
        private ThirdPersonCamera camera;
        [UnitySetUp] public IEnumerator Setup()
        {
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            float deadline = Time.realtimeSinceStartup + 15f;
            while ((SceneManager.GetActiveScene().name != "MainMenu" || (GameManager.Instance != null && GameManager.Instance.Scenes.IsLoading)) && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            game = GameManager.Instance;
            game.Input.LookSensitivity = 1f;
            yield return game.Scenes.Load("TestArea");
            deadline = Time.realtimeSinceStartup + 15f;
            while (SceneManager.GetActiveScene().name != "TestArea" && Time.realtimeSinceStartup < deadline) yield return null;
            yield return null;
            Assert.NotNull(game.Players.Current);
            motor = game.Players.Current.GetComponent<PlayerMotor>();
            camera = UnityEngine.Camera.main.GetComponent<ThirdPersonCamera>();
            // Deterministic motor stepping exercises real Physics queries/CharacterController.Move.
            motor.enabled = false;
            Physics.SyncTransforms(); Step(20);
        }
        private void Step(int count)
        {
            for (int i = 0; i < count; i++) { Physics.SyncTransforms(); motor.Simulate(0.02f); game.Input.EndFrame(); }
        }
        [UnityTest] public IEnumerator WalkRunSprintStopAndPauseAreDistinct()
        {
            Assert.IsTrue(motor.Grounded); Assert.That(motor.transform.position.y, Is.InRange(-0.02f, 0.10f));
            game.Input.SetMobileMove(Vector2.up * 0.5f); Step(20); float walking = motor.Speed;
            game.Input.SetMobileMove(Vector2.up); Step(20); float running = motor.Speed;
            game.Input.SetMobileSprint(true); Step(20); float sprinting = motor.Speed;
            Assert.Greater(running, walking + 1f); Assert.Greater(sprinting, running + 1f);
            game.SetState(GameState.Paused); Vector3 paused = motor.transform.position; Step(10);
            Assert.AreEqual(paused, motor.transform.position);
            game.SetState(GameState.Playing); Step(30); Assert.Less(motor.Speed, 0.05f);
            Assert.IsTrue(motor.Grounded); yield return null;
        }
        [UnityTest] public IEnumerator JumpCannotRepeatInAirAndLandsBackOnGround()
        {
            float floor = motor.transform.position.y;
            game.Input.QueueMobileJump(); Step(1); Assert.AreEqual(1, motor.JumpCount); Assert.Greater(motor.VerticalSpeed, 0f);
            Step(8); float airborne = motor.transform.position.y;
            game.Input.QueueMobileJump(); Step(1);
            Assert.AreEqual(1, motor.JumpCount); Assert.Greater(airborne, floor + 0.2f);
            Step(70); Assert.IsTrue(motor.Grounded);
            Assert.That(motor.transform.position.y, Is.EqualTo(floor).Within(0.07f));
            game.Input.QueueMobileJump(); Step(1); Assert.AreEqual(2, motor.JumpCount);
            yield return null;
        }
        [UnityTest] public IEnumerator JumpFallLandAndIdleTurningTransitionsOccur()
        {
            bool jumped = false, fell = false, landed = false;
            motor.Landed += () => landed = true;
            game.Input.QueueMobileJump();
            for (int i = 0; i < 110; i++)
            {
                Step(1);
                var state = ProceduralCharacter.ResolveMotion(motor.Grounded, motor.Speed, motor.VerticalSpeed, motor.LandingTime, motor.TurnRate, motor.IsSprinting);
                jumped |= state == CharacterMotion.Jump; fell |= state == CharacterMotion.Fall;
            }
            Assert.IsTrue(jumped); Assert.IsTrue(fell); Assert.IsTrue(landed);
            game.Input.AddMobileLook(new Vector2(120, 0)); camera.Tick(0.02f); game.Input.EndFrame(); Step(1);
            Assert.Greater(motor.TurnRate, 25f); Step(20);
            game.Input.AddMobileLook(new Vector2(-120, 0)); camera.Tick(0.02f); game.Input.EndFrame(); Step(1);
            Assert.Less(motor.TurnRate, -25f);
            yield return null;
        }
        [UnityTest] public IEnumerator WallBlocksMovementAndDoesNotProvideAirborneSupport()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                wall.transform.position = new Vector3(0, 2, -6.5f); wall.transform.localScale = new Vector3(4, 4, 0.15f);
                game.Input.SetMobileMove(Vector2.up); Step(40);
                Assert.Less(motor.transform.position.z, -6.7f);
                game.Input.QueueMobileJump(); Step(1); Step(8);
                game.Input.QueueMobileJump(); Step(1); Assert.AreEqual(1, motor.JumpCount);
                Assert.IsFalse(motor.Grounded);
            }
            finally { Object.Destroy(wall); }
            yield return null;
        }
        [UnityTest] public IEnumerator CameraRetractsBeforeWallAndTouchDeltaIsAvailableToCamera()
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                wall.transform.position = new Vector3(0, 2, -9.2f); wall.transform.localScale = new Vector3(8, 4, 0.15f);
                Physics.SyncTransforms(); camera.Snap(); Assert.Less(camera.CurrentDistance, 1.5f);
                foreach (var collider in Physics.OverlapSphere(camera.transform.position, 0.15f))
                    Assert.AreNotEqual(wall.GetComponent<Collider>(), collider, "Camera sphere must stay outside the wall.");
                float yaw = camera.transform.eulerAngles.y;
                game.Input.AddMobileLook(new Vector2(35, 0)); camera.Tick(0.02f);
                Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(yaw, camera.transform.eulerAngles.y)), 25f);
                game.Input.EndFrame();
            }
            finally { Object.Destroy(wall); }
            yield return null; Physics.SyncTransforms();
            for (int i = 0; i < 30; i++) camera.Tick(0.02f);
            Assert.Greater(camera.CurrentDistance, 3f);
        }
        [UnityTest] public IEnumerator TouchOwnershipRejectsSecondFingerAndDisableReleasesSprint()
        {
            var obj = new GameObject("Synthetic sprint touch", typeof(RectTransform));
            var surface = obj.AddComponent<TouchControlSurface>(); surface.Bind(game.Input, TouchControlKind.Sprint);
            var first = new PointerEventData(EventSystem.current) { pointerId = 11, position = Vector2.zero };
            var second = new PointerEventData(EventSystem.current) { pointerId = 12, position = Vector2.one };
            surface.OnPointerDown(first); surface.OnPointerDown(second); Assert.AreEqual(11, surface.OwnerId);
            surface.OnPointerUp(second); Assert.IsTrue(game.Input.SprintHeld);
            obj.SetActive(false); Assert.IsFalse(game.Input.SprintHeld);
            Object.Destroy(obj); yield return null;
        }
        [UnityTest] public IEnumerator InteractionChecksOcclusionAndShopChangesInventoryAndWallet()
        {
            var shop = Object.FindFirstObjectByType<ShopInteractable>();
            var actor = motor.transform;
            game.Players.Teleport(new Vector3(6, 0.05f, 4), Quaternion.identity); Physics.SyncTransforms(); Step(5);
            var interaction = actor.GetComponent<PlayerInteractor>();
            interaction.Scan(); Assert.AreSame(shop, interaction.Target);
            int balance = game.Economy.Balance;
            Assert.IsTrue(interaction.TryInteract());
            Assert.AreEqual(balance - shop.price, game.Economy.Balance);
            Assert.AreEqual(1, actor.GetComponent<PlayerInventory>().Count(shop.itemId));
            var barrier = GameObject.CreatePrimitive(PrimitiveType.Cube);
            barrier.transform.position = new Vector3(6, 1, 5); barrier.transform.localScale = new Vector3(4, 3, 0.1f);
            Physics.SyncTransforms(); interaction.Scan(); Assert.IsNull(interaction.Target);
            Assert.IsFalse(interaction.TryInteract()); Object.Destroy(barrier); yield return null;
        }
        [UnityTest] public IEnumerator JoystickLookJumpAndSprintCanBeHeldByDifferentPointers()
        {
            TouchControlSurface joystick = null, look = null, jump = null, sprint = null;
            foreach (var surface in Object.FindObjectsByType<TouchControlSurface>(FindObjectsSortMode.None))
            {
                if (surface.name == "Move joystick") joystick = surface;
                if (surface.name == "Look area") look = surface;
                if (surface.name == "Jump") jump = surface;
                if (surface.name == "Sprint") sprint = surface;
            }
            Assert.NotNull(joystick); Assert.NotNull(look); Assert.NotNull(jump); Assert.NotNull(sprint);
            Canvas.ForceUpdateCanvases();
            Vector2 center = RectTransformUtility.WorldToScreenPoint(null, joystick.transform.position);
            var move = new PointerEventData(EventSystem.current) { pointerId = 21, position = center };
            var view = new PointerEventData(EventSystem.current) { pointerId = 22, position = new Vector2(Screen.width * 0.75f, Screen.height * 0.5f) };
            var leap = new PointerEventData(EventSystem.current) { pointerId = 23 };
            var fast = new PointerEventData(EventSystem.current) { pointerId = 24 };
            joystick.OnPointerDown(move); move.position = center + Vector2.up * Screen.height; joystick.OnDrag(move);
            look.OnPointerDown(view); view.position += new Vector2(40, 20); look.OnDrag(view);
            jump.OnPointerDown(leap); sprint.OnPointerDown(fast);
            Assert.Greater(game.Input.Move.magnitude, 0.95f); Assert.Greater(game.Input.Look.sqrMagnitude, 0f);
            Assert.IsTrue(game.Input.JumpPressed); Assert.IsTrue(game.Input.SprintHeld);
            Step(1); Assert.AreEqual(1, motor.JumpCount);
            game.TogglePause(); Assert.AreEqual(int.MinValue, joystick.OwnerId); Assert.AreEqual(int.MinValue, look.OwnerId);
            game.TogglePause(); Assert.AreEqual(Vector2.zero, game.Input.Move); Assert.IsFalse(game.Input.SprintHeld);
            yield return null;
        }
        [UnityTest] public IEnumerator WalkableRampAndStepsHaveSupportWithoutFallingThrough()
        {
            game.Players.Teleport(new Vector3(-8, 0.07f, -4), Quaternion.identity); Step(15);
            game.Input.SetMobileMove(Vector2.up * 0.6f); Step(240);
            Assert.Greater(motor.transform.position.y, 1f); Assert.IsTrue(motor.Grounded);
            game.Players.Teleport(new Vector3(8, 0.06f, -3.2f), Quaternion.identity); Step(15);
            game.Input.SetMobileMove(Vector2.up * 0.6f); Step(160);
            Assert.Greater(motor.transform.position.y, 0.6f); Assert.IsTrue(motor.Grounded);
            Assert.Less(motor.transform.position.y, 1.2f);
            yield return null;
        }
        [UnityTest] public IEnumerator SampleDoorDialoguePickupShopAndJumpPracticeHaveRealEffects()
        {
            string feedback = null;
            var context = new InteractionContext(motor.transform, game.Economy, game.Missions, text => feedback = text);
            var door = Object.FindFirstObjectByType<DoorInteractable>();
            Assert.IsTrue(door.Interact(context)); Assert.IsTrue(door.IsOpen);
            yield return new WaitForSeconds(0.65f);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, door.leaf.localRotation), 90f);
            Assert.IsTrue(door.Interact(context)); yield return new WaitForSeconds(0.65f);
            Assert.Less(Quaternion.Angle(Quaternion.identity, door.leaf.localRotation), 1f);
            foreach (var info in Object.FindObjectsByType<InfoInteractable>(FindObjectsSortMode.None))
            { Assert.IsTrue(info.Interact(context)); Assert.IsFalse(string.IsNullOrEmpty(feedback)); }
            var pickup = Object.FindFirstObjectByType<PickupInteractable>();
            Assert.IsTrue(pickup.Interact(context)); Assert.IsFalse(pickup.Interact(context));
            Assert.AreEqual(1, motor.GetComponent<PlayerInventory>().Count(pickup.itemId));
            game.Economy.Restore(0);
            var shop = Object.FindFirstObjectByType<ShopInteractable>();
            Assert.IsFalse(shop.Interact(context)); Assert.AreEqual(0, motor.GetComponent<PlayerInventory>().Count(shop.itemId));
            var practice = Object.FindFirstObjectByType<MissionPointInteractable>();
            Assert.IsTrue(practice.Interact(context)); Assert.IsFalse(practice.Interact(context));
            game.Input.QueueMobileJump(); Step(1);
            Assert.IsTrue(practice.Interact(context)); Assert.AreEqual(practice.definition.reward, game.Economy.Balance);
            Assert.IsFalse(practice.Interact(context)); Assert.AreEqual(practice.definition.reward, game.Economy.Balance);
        }
        [UnityTest] public IEnumerator FallingBelowCourseRecoversAndResetsVelocity()
        {
            game.Players.Teleport(new Vector3(30, -20, 30), Quaternion.identity); Step(1);
            Assert.That(motor.transform.position.z, Is.EqualTo(-8f).Within(0.1f));
            Assert.AreEqual(0f, motor.VerticalSpeed); Step(20); Assert.IsTrue(motor.Grounded);
            yield return null;
        }
    }
}
