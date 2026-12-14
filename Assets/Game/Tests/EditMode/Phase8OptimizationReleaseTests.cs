using NUnit.Framework;
using SheruBhai.Core;
using UnityEngine;

namespace SheruBhai.Tests
{
    public sealed class Phase8OptimizationReleaseTests
    {
        [Test]
        public void ObjectPoolReusesReleasedInstancesAndRespectsCapacityCap()
        {
            int created = 0, destroyed = 0;
            var pool = new ObjectPool<object>(
                factory: () => { created++; return new object(); },
                onDestroy: _ => destroyed++,
                maxCapacity: 2);

            var a = pool.Acquire();
            var b = pool.Acquire();
            var c = pool.Acquire();
            Assert.AreEqual(3, created);
            Assert.AreEqual(3, pool.ActiveCount);

            pool.Release(a);
            pool.Release(b);
            pool.Release(c); // Exceeds maxCapacity 2 -> destroyed
            Assert.AreEqual(2, pool.AvailableCount);
            Assert.AreEqual(1, destroyed);
            Assert.AreEqual(0, pool.ActiveCount);

            var reused = pool.Acquire();
            Assert.AreSame(b, reused);
            Assert.AreEqual(3, created, "Acquire should reuse pooled instance without new allocation.");
            pool.Clear();
            Assert.AreEqual(2, destroyed);
        }

        [Test]
        public void PerformanceMonitorComputesRollingAverageAndIgnoresInvalidSamples()
        {
            var monitor = new PerformanceMonitor();
            monitor.RecordFrame(float.NaN);
            monitor.RecordFrame(-0.02f);
            monitor.RecordFrame(0f);
            Assert.AreEqual(0, monitor.SampleCount);

            for (int i = 0; i < 30; i++) monitor.RecordFrame(1f / 30f);
            Assert.AreEqual(30, monitor.SampleCount);
            Assert.That(monitor.AverageFps, Is.EqualTo(30f).Within(0.2f));
            Assert.That(monitor.AverageFrameTimeMs, Is.EqualTo(33.33f).Within(0.5f));

            monitor.RecordFrame(1f / 20f);
            Assert.That(monitor.MinFps, Is.EqualTo(20f).Within(0.2f));
            StringAssert.Contains("FPS:", monitor.Summary());
        }

        [Test]
        public void GraphicsSettingsSupportAllThreeTiersWithLowEndAdjustments()
        {
            var settings = new GameSettings();
            settings.SetGraphicsQuality(GraphicsQualityPreset.Low);
            Assert.AreEqual(GraphicsQualityPreset.Low, settings.GraphicsQuality);
            Assert.LessOrEqual(QualitySettings.shadowDistance, 20f);
            Assert.Less(QualitySettings.lodBias, 0.8f);
            Assert.AreEqual(1, QualitySettings.globalTextureMipmapLimit);

            settings.SetGraphicsQuality(GraphicsQualityPreset.Medium);
            Assert.AreEqual(GraphicsQualityPreset.Medium, settings.GraphicsQuality);
            Assert.AreEqual(0, QualitySettings.globalTextureMipmapLimit);

            settings.SetGraphicsQuality(GraphicsQualityPreset.High);
            Assert.AreEqual(GraphicsQualityPreset.High, settings.GraphicsQuality);
            Assert.Greater(QualitySettings.lodBias, 1.1f);

            // Restore medium default
            settings.SetGraphicsQuality(GraphicsQualityPreset.Medium);
        }
    }
}
