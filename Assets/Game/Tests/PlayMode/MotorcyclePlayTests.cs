using System.Collections;
using NUnit.Framework;
using SheruBhai.CameraSystem;
using SheruBhai.Core;
using SheruBhai.Interaction;
using SheruBhai.Player;
using SheruBhai.UI;
using SheruBhai.Vehicle;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SheruBhai.Tests
{
    public sealed class MotorcyclePlayTests
    {
        private GameManager game;
        private MotorcycleController bike;
        private PlayerMotor motor;
        private ThirdPersonCamera followCamera;

        [UnitySetUp]
        public IEnumerator Setup()
        {
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            yield return null;
            yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return WaitFor("MainMenu");
            game = GameManager.Instance;
            game.NewGame();
            yield return WaitFor("SaanjhValley");
            yield return null;
            bike = Object.FindFirstObjectByType<MotorcycleController>();
            Assert.NotNull(bike, "SaanjhValley must contain the drivable Raahi 125 motorcycle.");
            motor = game.Players.Current.GetComponent<PlayerMotor>();
            followCamera = UnityEngine.Camera.main.GetComponent<ThirdPersonCamera>();
            yield return new WaitForSeconds(0.25f);
        }

        private IEnumerator MountBike()
        {
            Vector3 beside = bike.transform.TransformPoint(new Vector3(-1.35f, 0.12f, 0f));
            game.Players.Teleport(beside, Quaternion.LookRotation(bike.transform.position - beside, Vector3.up));
            Physics.SyncTransforms();
            yield return null;
            var interactor = motor.GetComponent<PlayerInteractor>();
            interactor.Scan();
            Assert.IsInstanceOf<MotorcycleInteractable>(interactor.Target);
            Assert.IsTrue(interactor.TryInteract());
            Assert.AreEqual(RiderState.Mounting, bike.Rider);

            float limit = Time.realtimeSinceStartup + 3f;
            while ((bike.Rider != RiderState.Riding || bike.Engine != EngineState.Running) && Time.realtimeSinceStartup < limit)
                yield return null;
            Assert.AreEqual(RiderState.Riding, bike.Rider);
            Assert.AreEqual(EngineState.Running, bike.Engine);
        }

        [UnityTest]
        public IEnumerator EnterEngineStartStopAccelerateBrakeReverseAndExitWorkEndToEnd()
        {
            yield return MountBike();
            Assert.IsTrue(game.Input.InVehicle);
            Assert.AreSame(bike, game.Players.ActiveVehicle);
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(1, Object.FindObjectsByType<UnityEngine.Camera>(FindObjectsSortMode.None).Length);

            // Engine Stop prevents forward acceleration
            bike.StopEngine();
            Assert.AreEqual(EngineState.Off, bike.Engine);
            float startZ = bike.transform.position.z;
            game.Input.SetMobileThrottle(true);
            yield return new WaitForSeconds(0.35f);
            game.Input.SetMobileThrottle(false);
            Assert.Less(Mathf.Abs(bike.transform.position.z - startZ), 0.3f);

            // Engine Start allows acceleration & spins wheels
            bike.StartEngine();
            yield return new WaitForSeconds(0.7f);
            Assert.AreEqual(EngineState.Running, bike.Engine);
            Quaternion wheelBefore = bike.Visuals.RearWheelSpin.localRotation;
            game.Input.SetMobileThrottle(true);
            yield return new WaitForSeconds(1.2f);
            float forwardSpeed = bike.ForwardSpeed;
            Assert.Greater(forwardSpeed, 4.5f, "Motorcycle should accelerate forward with throttle held.");
            Assert.Greater(bike.SpeedKmh, 15f);
            Assert.Greater(Quaternion.Angle(wheelBefore, bike.Visuals.RearWheelSpin.localRotation), 10f);

            // Braking slows bike down
            game.Input.SetMobileThrottle(false);
            game.Input.SetMobileBrake(true);
            yield return new WaitForSeconds(0.9f);
            Assert.Less(bike.ForwardSpeed, forwardSpeed * 0.45f);

            // Holding brake after stopping engages slow reverse
            yield return new WaitForSeconds(0.9f);
            Assert.Less(bike.ForwardSpeed, -0.35f, "Holding brake while stopped should engage reverse.");
            Assert.IsTrue(bike.IsReversing);
            game.Input.SetMobileBrake(false);
            yield return new WaitForSeconds(0.5f);

            // Dismount returns player safely to ground and restores on-foot mode
            Assert.IsTrue(bike.TryDismount());
            Assert.AreEqual(RiderState.Dismounting, bike.Rider);
            yield return new WaitForSeconds(0.6f);
            Assert.AreEqual(RiderState.Vacant, bike.Rider);
            Assert.AreEqual(EngineState.Off, bike.Engine);
            Assert.IsFalse(game.Input.InVehicle);
            Assert.IsNull(game.Players.ActiveVehicle);
            Assert.IsTrue(motor.GetComponent<CharacterController>().enabled);
            Assert.Greater(motor.transform.position.y, -0.1f);
        }

        [UnityTest]
        public IEnumerator SteeringTurnsHeadingLeansChassisAndAnimatesRider()
        {
            yield return MountBike();
            var character = motor.GetComponentInChildren<ProceduralCharacter>();
            float initialYaw = bike.transform.eulerAngles.y;

            game.Input.SetMobileThrottle(true);
            yield return new WaitForSeconds(0.6f);
            game.Input.SetMobileSteerRight(true);
            yield return new WaitForSeconds(0.8f);

            float rightDelta = Mathf.DeltaAngle(initialYaw, bike.transform.eulerAngles.y);
            Assert.Greater(rightDelta, 12f, "Right steering while moving must turn heading clockwise.");
            Assert.Greater(bike.CurrentSteerAngle, 10f);
            Assert.Less(bike.CurrentLeanAngle, -3f, "Right turn should lean chassis to the right.");
            Assert.AreEqual(CharacterMotion.SteerBike, character.Motion);

            game.Input.SetMobileSteerRight(false);
            game.Input.SetMobileSteerLeft(true);
            float yawAfterRight = bike.transform.eulerAngles.y;
            yield return new WaitForSeconds(1.0f);

            float leftDelta = Mathf.DeltaAngle(yawAfterRight, bike.transform.eulerAngles.y);
            Assert.Less(leftDelta, -12f, "Left steering while moving must turn heading counter-clockwise.");
            Assert.Less(bike.CurrentSteerAngle, -10f);
            Assert.Greater(bike.CurrentLeanAngle, 3f);

            game.Input.SetMobileThrottle(false);
            game.Input.SetMobileSteerLeft(false);
        }

        [UnityTest]
        public IEnumerator VehicleCollisionStopsAtWallWithoutFallingOrFlipping()
        {
            yield return MountBike();
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                Vector3 ahead = bike.transform.position + bike.transform.forward * 7f + Vector3.up * 1.5f;
                wall.transform.SetPositionAndRotation(ahead, bike.transform.rotation);
                wall.transform.localScale = new Vector3(8f, 3f, 0.8f);
                Physics.SyncTransforms();

                game.Input.SetMobileThrottle(true);
                yield return new WaitForSeconds(1.5f);
                game.Input.SetMobileThrottle(false);

                Assert.Greater(bike.CollisionCount, 0, "Motorcycle Rigidbody must register real collision with obstacle.");
                Assert.Greater(bike.transform.position.y, -0.1f, "Bike must not fall through terrain on impact.");
                Assert.Greater(bike.transform.up.y, 0.7f, "Bike must stay upright/stabilized after wall collision.");
            }
            finally { Object.Destroy(wall); }
        }

        [UnityTest]
        public IEnumerator VehicleCameraFollowsSmoothlyAndRetractsBeforeObstacle()
        {
            yield return MountBike();
            Assert.IsTrue(followCamera.IsVehicleMode);
            Vector3 startCam = followCamera.transform.position;

            game.Input.SetMobileThrottle(true);
            yield return new WaitForSeconds(0.9f);
            game.Input.SetMobileThrottle(false);
            Assert.Greater(Vector3.Distance(startCam, followCamera.transform.position), 2.5f);

            var rearWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                Vector3 behind = bike.transform.position - bike.transform.forward * 2.0f + Vector3.up * 1.5f;
                rearWall.transform.SetPositionAndRotation(behind, bike.transform.rotation);
                rearWall.transform.localScale = new Vector3(8f, 3f, 0.3f);
                Physics.SyncTransforms();
                followCamera.Snap();
                Assert.Less(followCamera.CurrentDistance, 2.2f, "Vehicle camera must retract before blocking wall.");
            }
            finally { Object.Destroy(rearWall); }
        }

        [UnityTest]
        public IEnumerator MobileTouchDrivingControlsSupportMultiTouchAndPauseSafety()
        {
            yield return MountBike();
            TouchControlSurface gas = null, brake = null, left = null, right = null, exitBtn = null, engineBtn = null, look = null;
            foreach (var surface in Object.FindObjectsByType<TouchControlSurface>(FindObjectsSortMode.None))
            {
                if (surface.name == "Accelerator") gas = surface;
                if (surface.name == "Brake") brake = surface;
                if (surface.name == "Steer Left") left = surface;
                if (surface.name == "Steer Right") right = surface;
                if (surface.name == "Exit Vehicle") exitBtn = surface;
                if (surface.name == "Engine Toggle") engineBtn = surface;
                if (surface.name == "Look area") look = surface;
            }
            Assert.NotNull(gas); Assert.NotNull(brake); Assert.NotNull(left); Assert.NotNull(right);
            Assert.NotNull(exitBtn); Assert.NotNull(engineBtn); Assert.NotNull(look);

            var pGas = new PointerEventData(EventSystem.current) { pointerId = 31 };
            var pLeft = new PointerEventData(EventSystem.current) { pointerId = 32 };
            var pLook = new PointerEventData(EventSystem.current) { pointerId = 33, position = new Vector2(Screen.width * 0.6f, Screen.height * 0.6f) };
            gas.OnPointerDown(pGas);
            left.OnPointerDown(pLeft);
            look.OnPointerDown(pLook); pLook.position += new Vector2(30, 0); look.OnDrag(pLook);

            Assert.AreEqual(1f, game.Input.VehicleThrottle);
            Assert.AreEqual(-1f, game.Input.VehicleSteer);
            Assert.Greater(game.Input.Look.sqrMagnitude, 0f);
            Assert.AreEqual(Vector2.zero, game.Input.Move, "On-foot Move must stay zero while driving.");

            game.TogglePause();
            Assert.AreEqual(0f, game.Input.VehicleThrottle);
            Assert.AreEqual(0f, game.Input.VehicleSteer);
            Vector3 pausedPos = bike.transform.position;
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.AreEqual(pausedPos, bike.transform.position);
            game.TogglePause();
        }

        [UnityTest]
        public IEnumerator BlockedLeftSideDismountsSafelyOnAlternateSide()
        {
            yield return MountBike();
            var leftBlocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                leftBlocker.transform.SetPositionAndRotation(
                    bike.transform.TransformPoint(new Vector3(-1.15f, 1.0f, 0f)),
                    bike.transform.rotation);
                leftBlocker.transform.localScale = new Vector3(0.9f, 2.5f, 3.0f);
                Physics.SyncTransforms();

                Assert.IsTrue(bike.TryDismount());
                yield return new WaitForSeconds(0.6f);
                Assert.AreEqual(RiderState.Vacant, bike.Rider);
                // Rider must not end up inside the left blocker
                Assert.IsFalse(leftBlocker.GetComponent<Collider>().bounds.Contains(motor.transform.position + Vector3.up));
            }
            finally { Object.Destroy(leftBlocker); }
        }

        private static IEnumerator WaitFor(string name)
        {
            float limit = Time.realtimeSinceStartup + 25f;
            while ((SceneManager.GetActiveScene().name != name || (GameManager.Instance != null && GameManager.Instance.Scenes.IsLoading)) && Time.realtimeSinceStartup < limit)
                yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
        }
    }
}
