using NUnit.Framework;
using SheruBhai.Player;
using UnityEngine;

namespace SheruBhai.Tests
{
    public sealed class PlayerStateTests
    {
        [TestCase(true, 0f, 0f, 0f, 0f, false, CharacterMotion.Idle)]
        [TestCase(true, 1.2f, 0f, 0f, 0f, false, CharacterMotion.Walk)]
        [TestCase(true, 4f, 0f, 0f, 0f, false, CharacterMotion.Run)]
        [TestCase(true, 6f, 0f, 0f, 0f, true, CharacterMotion.Sprint)]
        [TestCase(true, 0f, 0f, 0f, -50f, false, CharacterMotion.TurnLeft)]
        [TestCase(true, 0f, 0f, 0f, 50f, false, CharacterMotion.TurnRight)]
        [TestCase(false, 2f, 3f, 0f, 0f, false, CharacterMotion.Jump)]
        [TestCase(false, 2f, -3f, 0f, 0f, false, CharacterMotion.Fall)]
        [TestCase(true, 2f, 0f, 0.1f, 0f, false, CharacterMotion.Land)]
        public void ResolvesAllAnimationStates(bool grounded, float speed, float vertical, float landing, float turn, bool sprint, CharacterMotion expected)
        { Assert.AreEqual(expected, ProceduralCharacter.ResolveMotion(grounded, speed, vertical, landing, turn, sprint)); }

        [Test] public void WallsAndSteepSlopesAreNotGround()
        {
            float threshold = Mathf.Cos(45f * Mathf.Deg2Rad);
            Assert.IsTrue(PlayerMotor.IsWalkable(Vector3.up, threshold));
            Assert.IsTrue(PlayerMotor.IsWalkable(new Vector3(0, 0.94f, 0.34f).normalized, threshold));
            Assert.IsFalse(PlayerMotor.IsWalkable(Vector3.right, threshold));
            Assert.IsFalse(PlayerMotor.IsWalkable(Vector3.down, threshold));
            Assert.IsFalse(PlayerMotor.IsWalkable(new Vector3(0, 0.5f, 0.866f), threshold));
        }

        [Test] public void CameraDistanceRangeClampsAndAlwaysContainsTheConfiguredDistance()
        {
            var settings = ScriptableObject.CreateInstance<PlayerControllerSettings>();
            try
            {
                Assert.That(settings.cameraDistance, Is.InRange(settings.minCameraDistance, settings.maxCameraDistance));
                Assert.That(settings.ClampCameraDistance(settings.cameraDistance), Is.EqualTo(settings.cameraDistance).Within(0.001f));
                Assert.That(settings.ClampCameraDistance(-50f), Is.EqualTo(settings.minCameraDistance).Within(0.001f));
                Assert.That(settings.ClampCameraDistance(50f), Is.EqualTo(settings.maxCameraDistance).Within(0.001f));
                // Misconfigured ranges never make the configured distance unreachable.
                settings.cameraDistance = 7f; settings.minCameraDistance = 3f; settings.maxCameraDistance = 6f;
                Assert.That(settings.ClampCameraDistance(99f), Is.EqualTo(7f).Within(0.001f));
                Assert.That(settings.ClampCameraDistance(0f), Is.EqualTo(3f).Within(0.001f));
            }
            finally { Object.DestroyImmediate(settings); }
        }
    }
}
