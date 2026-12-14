using System.Collections;
using NUnit.Framework;
using SheruBhai.Core;
using SheruBhai.Interaction;
using SheruBhai.Player;
using SheruBhai.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SheruBhai.Tests
{
    public sealed class WorldRouteTests
    {
        private GameManager game;
        private WorldBootstrap world;
        private PlayerMotor motor;
        [UnitySetUp] public IEnumerator Setup()
        {
            if (GameManager.Instance != null) Object.Destroy(GameManager.Instance.gameObject);
            yield return null; yield return SceneManager.LoadSceneAsync("Bootstrap");
            yield return WaitFor("MainMenu"); game = GameManager.Instance; game.NewGame();
            yield return WaitFor("SaanjhValley"); yield return null;
            world = Object.FindFirstObjectByType<WorldBootstrap>(); Assert.NotNull(world);
            motor = game.Players.Current.GetComponent<PlayerMotor>(); motor.enabled = false;
            game.Input.LookSensitivity = 1f; Physics.SyncTransforms(); Step(12);
        }
        private void Step(int count)
        {
            for (int i = 0; i < count; i++) { Physics.SyncTransforms(); motor.Simulate(0.05f); game.Input.EndFrame(); }
        }
        [UnityTest] public IEnumerator NewGameSpawnsOnNativeTerrainAndBuildIsIdempotent()
        {
            Assert.AreEqual("Peepalgaon village", WorldDefinition.RegionAt(motor.transform.position));
            Assert.NotNull(world.Terrain); Assert.AreEqual(129, world.Terrain.terrainData.heightmapResolution);
            Assert.AreSame(world.Terrain.terrainData, world.Terrain.GetComponent<TerrainCollider>().terrainData);
            Assert.IsTrue(motor.Grounded); Assert.That(motor.transform.position.y, Is.InRange(-0.02f, 0.3f));
            int count = world.Content.childCount; world.Build(); Assert.AreEqual(count, world.Content.childCount);
            Assert.Greater(Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Length, 40);
            Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
            yield return null;
        }
        [UnityTest] public IEnumerator ActualControllerCanWalkVillageRoadToTownAndCompleteErrandOnce()
        {
            TravelMissionInteractable start = null, finish = null;
            foreach (var board in Object.FindObjectsByType<TravelMissionInteractable>(FindObjectsSortMode.None))
                if (board.startsRoute) start = board; else finish = board;
            Assert.NotNull(start); Assert.NotNull(finish);
            var first = start.InteractionPoint; first.y = 0.18f; first.z -= 1.8f;
            game.Players.Teleport(first, Quaternion.identity); Step(10);
            var interactor = motor.GetComponent<PlayerInteractor>(); interactor.Scan(); Assert.AreSame(start, interactor.Target);
            Assert.IsTrue(interactor.TryInteract());
            int wallet = game.Economy.Balance;
            yield return WalkTo(new Vector3(0, 0, first.z));
            yield return WalkTo(new Vector3(0, 0, finish.InteractionPoint.z - 1.8f));
            yield return WalkTo(new Vector3(finish.InteractionPoint.x, 0, finish.InteractionPoint.z - 1.8f));
            Assert.AreEqual("Saanjh Bazaar", WorldDefinition.RegionAt(motor.transform.position));
            game.Input.SetMobileMove(Vector2.zero); Step(12);
            interactor.Scan(); Assert.AreSame(finish, interactor.Target); Assert.IsTrue(interactor.TryInteract());
            Assert.AreEqual(wallet + finish.definition.reward, game.Economy.Balance);
            Assert.IsFalse(interactor.TryInteract()); Assert.AreEqual(wallet + finish.definition.reward, game.Economy.Balance);
        }
        private IEnumerator WalkTo(Vector3 destination)
        {
            int iterations = 0;
            while (iterations++ < 4000)
            {
                Vector3 delta = destination - motor.transform.position; delta.y = 0;
                if (delta.magnitude < 0.35f) yield break;
                // Spawn camera heading is north; no look input is supplied by this route test.
                game.Input.SetMobileMove(new Vector2(delta.x, delta.z).normalized * 0.6f); Step(1);
                Assert.Greater(motor.transform.position.y, -0.1f, "Route must not fall through terrain.");
                if (iterations % 30 == 0) yield return null;
            }
            Assert.Fail("Blocked route near " + motor.transform.position + " toward " + destination);
        }
        [UnityTest] public IEnumerator HouseEntranceActuallyOpensAndIsWalkable()
        {
            var house = Object.FindFirstObjectByType<ModularBuilding>(); Assert.NotNull(house);
            var door = house.GetComponentInChildren<DoorInteractable>();
            game.Players.Teleport(house.transform.TransformPoint(new Vector3(0, 0.18f, -6)), Quaternion.LookRotation(house.transform.forward));
            Step(10); var interactor = motor.GetComponent<PlayerInteractor>(); interactor.Scan();
            Assert.AreSame(door, interactor.Target); Assert.IsTrue(interactor.TryInteract());
            yield return new WaitForSeconds(0.7f);
            game.Input.SetMobileMove(Vector2.up * 0.6f); Step(60); game.Input.SetMobileMove(Vector2.zero); Step(15);
            Assert.Greater(house.transform.InverseTransformPoint(motor.transform.position).z, -3.5f);
            Assert.IsTrue(motor.Grounded);
        }
        [UnityTest] public IEnumerator SunSkyWeatherAndAmbienceFollowClockAndPause()
        {
            var environment = Object.FindFirstObjectByType<WorldEnvironment>(); Assert.NotNull(environment);
            game.World.Restore(12); environment.Apply(12); float midday = environment.sun.intensity;
            game.World.Restore(0); environment.Apply(0); Assert.Less(environment.sun.intensity, midday);
            Assert.NotNull(RenderSettings.skybox); Assert.IsTrue(RenderSettings.fog);
            foreach (var bulb in environment.nightBulbs) Assert.IsTrue(bulb.enabled);
            Assert.AreEqual(2, environment.GetComponents<AudioSource>().Length);
            environment.Weather.SetWeather(WeatherKind.Overcast);
            game.TogglePause(); float cloud = environment.Weather.Cloudiness, hour = game.World.Hour;
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.AreEqual(cloud, environment.Weather.Cloudiness); Assert.AreEqual(hour, game.World.Hour);
            game.TogglePause();
        }
        private static IEnumerator WaitFor(string name)
        {
            float limit = Time.realtimeSinceStartup + 25;
            while ((SceneManager.GetActiveScene().name != name || (GameManager.Instance != null && GameManager.Instance.Scenes.IsLoading)) && Time.realtimeSinceStartup < limit) yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
        }
    }
}
