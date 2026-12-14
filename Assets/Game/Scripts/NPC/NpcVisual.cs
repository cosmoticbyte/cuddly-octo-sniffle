using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai.NPC
{
    // Original articulated NPC placeholder with per-role outfit tinting and procedural walk/idle/look/talk animations.
    public sealed class NpcVisual : MonoBehaviour
    {
        private readonly List<Material> materials = new List<Material>();
        private Transform hips, torso, head, leftArm, rightArm, leftElbow, rightElbow, leftLeg, rightLeg, leftKnee, rightKnee;
        private float phase;
        private bool built;

        public void Build(NpcDefinition def)
        {
            if (built) return;
            var template = Resources.Load<Material>("FoundationLit");
            if (template == null) throw new System.InvalidOperationException("Missing FoundationLit material for NPC.");

            var skin = Mat(template, def != null ? def.skinColor : new Color(0.50f, 0.31f, 0.19f));
            var shirt = Mat(template, def != null ? def.shirtColor : new Color(0.45f, 0.25f, 0.15f));
            var trousers = Mat(template, def != null ? def.trouserColor : new Color(0.22f, 0.20f, 0.17f));
            var accent = Mat(template, def != null ? def.accentColor : new Color(0.85f, 0.72f, 0.35f));
            var dark = Mat(template, new Color(0.05f, 0.04f, 0.03f));

            hips = Joint("Hips", transform, new Vector3(0, 0.86f, 0));
            torso = Joint("Torso", hips, new Vector3(0, 0.12f, 0));
            Mesh("Body", torso, PrimitiveType.Cube, new Vector3(0, 0.20f, 0), new Vector3(0.46f, 0.50f, 0.26f), shirt);
            Mesh("Role scarf/trim", torso, PrimitiveType.Cube, new Vector3(0, 0.38f, 0.135f), new Vector3(0.30f, 0.11f, 0.03f), accent);
            Mesh("Neck", torso, PrimitiveType.Cylinder, new Vector3(0, 0.48f, 0), new Vector3(0.10f, 0.07f, 0.10f), skin);

            head = Joint("Head", torso, new Vector3(0, 0.64f, 0));
            Mesh("Face", head, PrimitiveType.Sphere, Vector3.zero, new Vector3(0.28f, 0.34f, 0.27f), skin);
            if (def != null && (def.role == NpcRole.Farmer || def.role == NpcRole.Shopkeeper))
                Mesh("Headwrap", head, PrimitiveType.Cylinder, new Vector3(0, 0.12f, 0), new Vector3(0.32f, 0.08f, 0.32f), accent);
            else
                Mesh("Hair", head, PrimitiveType.Sphere, new Vector3(0, 0.11f, -0.015f), new Vector3(0.29f, 0.16f, 0.26f), dark);
            foreach (float side in new[] { -1f, 1f })
                Mesh("Eye", head, PrimitiveType.Sphere, new Vector3(side * 0.06f, 0.04f, 0.12f), new Vector3(0.024f, 0.020f, 0.015f), dark);

            Arm("Left", -1, shirt, skin, out leftArm, out leftElbow);
            Arm("Right", 1, shirt, skin, out rightArm, out rightElbow);
            Leg("Left", -1, trousers, dark, out leftLeg, out leftKnee);
            Leg("Right", 1, trousers, dark, out rightLeg, out rightKnee);
            built = true;
        }

        public void Animate(NpcBehaviorState state, float speed, float lookYawDeg, float dt)
        {
            if (!built || dt <= 0f) return;
            float w = 1f - Mathf.Exp(-14f * dt);
            bool walking = state == NpcBehaviorState.Walking && speed > 0.12f;
            phase += dt * (walking ? 4.2f + speed * 2.2f : state == NpcBehaviorState.Talking ? 5.0f : 1.6f);

            float legSwing = walking ? Mathf.Sin(phase) * 26f : 0f;
            float kneeBendL = walking ? Mathf.Max(0f, Mathf.Cos(phase)) * 34f : 0f;
            float kneeBendR = walking ? Mathf.Max(0f, -Mathf.Cos(phase)) * 34f : 0f;
            Rotate(leftLeg, new Vector3(legSwing, 0, 0), w);
            Rotate(rightLeg, new Vector3(-legSwing, 0, 0), w);
            Rotate(leftKnee, new Vector3(kneeBendL, 0, 0), w);
            Rotate(rightKnee, new Vector3(kneeBendR, 0, 0), w);

            if (state == NpcBehaviorState.Talking)
            {
                float gesture = Mathf.Sin(phase) * 14f;
                Rotate(leftArm, new Vector3(-30f + gesture, 0, 12f), w);
                Rotate(rightArm, new Vector3(-36f - gesture, 0, -12f), w);
                Rotate(leftElbow, new Vector3(-48f, 0, 0), w);
                Rotate(rightElbow, new Vector3(-52f, 0, 0), w);
                Rotate(torso, new Vector3(4f, Mathf.Sin(phase * 0.5f) * 5f, 0), w);
                Rotate(head, new Vector3(Mathf.Sin(phase) * 6f, 0, 0), w);
            }
            else if (walking)
            {
                float armSwing = Mathf.Sin(phase) * 20f;
                Rotate(leftArm, new Vector3(-armSwing, 0, 6f), w);
                Rotate(rightArm, new Vector3(armSwing, 0, -6f), w);
                Rotate(leftElbow, new Vector3(-22f, 0, 0), w);
                Rotate(rightElbow, new Vector3(-22f, 0, 0), w);
                Rotate(torso, new Vector3(4f, 0, 0), w);
                Rotate(head, Vector3.zero, w);
            }
            else
            {
                float breath = Mathf.Sin(phase) * 1.4f;
                float armPitch = state == NpcBehaviorState.Standing ? -12f : 0f;
                Rotate(leftArm, new Vector3(armPitch, 0, 5f), w);
                Rotate(rightArm, new Vector3(armPitch, 0, -5f), w);
                Rotate(leftElbow, new Vector3(state == NpcBehaviorState.Standing ? -18f : -8f, 0, 0), w);
                Rotate(rightElbow, new Vector3(state == NpcBehaviorState.Standing ? -18f : -8f, 0, 0), w);
                Rotate(torso, new Vector3(breath, 0, 0), w);
                float yaw = state == NpcBehaviorState.LookingAround ? lookYawDeg : 0f;
                Rotate(head, new Vector3(0, yaw, 0), w);
            }
        }

        private Material Mat(Material template, Color color)
        {
            var m = new Material(template) { color = color, enableInstancing = true };
            materials.Add(m);
            return m;
        }

        private static Transform Joint(string name, Transform parent, Vector3 pos)
        {
            var t = new GameObject(name).transform; t.SetParent(parent, false); t.localPosition = pos; return t;
        }

        private static void Mesh(string name, Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = pos; go.transform.localScale = scale;
            var col = go.GetComponent<Collider>(); if (col != null) { col.enabled = false; Destroy(col); }
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void Arm(string label, float side, Material shirt, Material skin, out Transform shoulder, out Transform elbow)
        {
            shoulder = Joint(label + " Shoulder", torso, new Vector3(side * 0.28f, 0.35f, 0));
            Mesh("Sleeve", shoulder, PrimitiveType.Capsule, new Vector3(0, -0.13f, 0), new Vector3(0.14f, 0.14f, 0.14f), shirt);
            elbow = Joint(label + " Elbow", shoulder, new Vector3(0, -0.26f, 0));
            Mesh("Forearm", elbow, PrimitiveType.Capsule, new Vector3(0, -0.12f, 0), new Vector3(0.10f, 0.14f, 0.10f), skin);
        }

        private void Leg(string label, float side, Material trousers, Material shoe, out Transform thigh, out Transform knee)
        {
            thigh = Joint(label + " Hip", hips, new Vector3(side * 0.12f, 0, 0));
            Mesh("Upper", thigh, PrimitiveType.Capsule, new Vector3(0, -0.21f, 0), new Vector3(0.17f, 0.22f, 0.17f), trousers);
            knee = Joint(label + " Knee", thigh, new Vector3(0, -0.42f, 0));
            Mesh("Lower", knee, PrimitiveType.Capsule, new Vector3(0, -0.21f, 0), new Vector3(0.14f, 0.22f, 0.14f), trousers);
            Mesh("Shoe", knee, PrimitiveType.Cube, new Vector3(0, -0.42f, 0.05f), new Vector3(0.16f, 0.09f, 0.26f), shoe);
        }

        private static void Rotate(Transform joint, Vector3 euler, float w) =>
            joint.localRotation = Quaternion.Slerp(joint.localRotation, Quaternion.Euler(euler), w);

        private void OnDestroy()
        {
            foreach (var mat in materials) if (mat != null) Destroy(mat);
            materials.Clear();
        }
    }
}
