using System;
using UnityEngine;

namespace SheruBhai.Vehicle
{
    [CreateAssetMenu(menuName = "Sheru Bhai/Motorcycle Definition")]
    public sealed class MotorcycleDefinition : ScriptableObject
    {
        public string id = "raahi.125";
        public string vehicleName = "Raahi 125";
        public GameObject prefab;
        public float mass = 135f;
        public Vector3 centerOfMass = new Vector3(0f, 0.28f, 0f);
        public float maxForwardSpeed = 19f;      // ~68.4 km/h
        public float maxReverseSpeed = 1.8f;     // ~6.5 km/h walk-back reverse
        public float acceleration = 7.8f;
        public float brakeDeceleration = 13.5f;
        public float reverseAcceleration = 3.2f;
        public float coastDeceleration = 2.2f;
        public float lateralGrip = 14f;
        public float maxSteerAngle = 32f;
        public float maxTurnRate = 95f;
        public float minTurnSpeed = 0.35f;
        public float wheelRadius = 0.31f;
        public float wheelbase = 1.28f;
        public float suspensionRestLength = 0.38f;
        public float suspensionSpring = 4200f;
        public float suspensionDamper = 460f;
        public float maxLeanAngle = 26f;
        public float leanSpeed = 7.5f;
        public float engineStartDuration = 0.55f;
        public float mountDuration = 0.42f;
        public float dismountDuration = 0.38f;
        public float maxExitSpeed = 3.5f;
        public float recoveryHeight = -15f;
        public LayerMask groundMask = ~0;
        public AudioClip engineLoopClip;
        public AudioClip engineStartClip;
        public AudioClip impactClip;

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(vehicleName)
                || mass <= 10f || maxForwardSpeed <= 1f || maxReverseSpeed <= 0f
                || acceleration <= 0f || brakeDeceleration <= 0f || reverseAcceleration <= 0f
                || coastDeceleration < 0f || lateralGrip <= 0f || maxSteerAngle <= 0f
                || maxTurnRate <= 0f || wheelRadius <= 0.05f || wheelbase <= 0.4f
                || suspensionRestLength <= 0.05f || suspensionSpring <= 0f || suspensionDamper < 0f
                || maxLeanAngle < 0f || maxLeanAngle > 45f || leanSpeed <= 0f
                || engineStartDuration <= 0f || mountDuration <= 0f || dismountDuration <= 0f
                || maxExitSpeed < 0f)
                throw new InvalidOperationException("MotorcycleDefinition contains invalid tuning values.");
        }
    }
}
