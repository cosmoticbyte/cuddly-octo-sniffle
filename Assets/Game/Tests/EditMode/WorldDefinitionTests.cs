using System.Collections.Generic;
using NUnit.Framework;
using SheruBhai.World;
using UnityEngine;

namespace SheruBhai.Tests
{
    public sealed class WorldDefinitionTests
    {
        [Test] public void WorldCatalogHasEveryRequestedLandmarkAndUniqueStableIds()
        {
            var world = Resources.Load<WorldDefinition>("World/SaanjhValley"); Assert.NotNull(world);
            Assert.DoesNotThrow(world.Validate);
            var ids = new HashSet<string>(); var types = new HashSet<SiteKind>();
            foreach (var site in world.sites) { Assert.IsTrue(ids.Add(site.id)); types.Add(site.kind); }
            foreach (SiteKind type in System.Enum.GetValues(typeof(SiteKind))) Assert.IsTrue(types.Contains(type), type.ToString());
            Assert.AreEqual("Peepalgaon village", WorldDefinition.RegionAt(world.spawn));
        }
        [Test] public void RoadAndBuildingFootprintsAreFlatAndFinite()
        {
            for (int z = -125; z <= 125; z++) for (int x = -8; x <= 8; x++)
                Assert.AreEqual(0f, WorldDefinition.HeightAt(x, z));
            var world = Resources.Load<WorldDefinition>("World/SaanjhValley");
            foreach (var site in world.sites)
            {
                Assert.AreEqual(0f, WorldDefinition.HeightAt(site.position.x, site.position.z));
                Assert.Less(Mathf.Abs(site.position.z), 130);
            }
            Assert.Greater(WorldDefinition.HeightAt(150, 0), 3f);
        }
        [Test] public void DayNightCurveAndWeatherTransitionAreBoundedAndDeterministic()
        {
            Assert.Less(WeatherModel.Daylight(0), 0.01f); Assert.Greater(WeatherModel.Daylight(12), 0.99f);
            Assert.That(WeatherModel.Daylight(6), Is.InRange(0f, 0.3f));
            var model = new WeatherModel(7319); model.SetWeather(WeatherKind.Overcast); model.Tick(35);
            Assert.That(model.Cloudiness, Is.EqualTo(0.85f).Within(0.001f));
            model.SetWeather(WeatherKind.Clear); model.Tick(35); Assert.That(model.Cloudiness, Is.EqualTo(0.05f).Within(0.001f));
            float previous = model.Cloudiness; model.Tick(float.NaN); model.Tick(-10); Assert.AreEqual(previous, model.Cloudiness);
            var first = new WeatherModel(7319); var second = new WeatherModel(7319);
            for (int i = 0; i < 800; i++) { first.Tick(1); second.Tick(1); }
            Assert.AreEqual(first.Target, second.Target); Assert.AreEqual(first.Cloudiness, second.Cloudiness);
        }
    }
}
