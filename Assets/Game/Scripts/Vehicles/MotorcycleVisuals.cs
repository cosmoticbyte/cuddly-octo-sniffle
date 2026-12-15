using System.Collections.Generic;
using UnityEngine;

namespace SheruBhai.Vehicle
{
    // Original Indian commuter motorcycle placeholder ("Raahi 125") with articulated forks, wheels, kickstand, lights & LOD.
    public sealed class MotorcycleVisuals : MonoBehaviour
    {
        private readonly List<Material> ownedMaterials = new List<Material>();
        private Material headlightMat, taillightMat;
        private bool built;

        public Transform LeanPivot { get; private set; }
        public Transform FrontForkPivot { get; private set; }
        public Transform FrontWheelSpin { get; private set; }
        public Transform RearWheelSpin { get; private set; }
        public Transform KickstandPivot { get; private set; }
        public Transform SeatAnchor { get; private set; }
        public Transform LeftGripAnchor { get; private set; }
        public Transform RightGripAnchor { get; private set; }
        public Transform LeftPegAnchor { get; private set; }
        public Transform RightPegAnchor { get; private set; }
        public Transform LeftMountPoint { get; private set; }
        public Transform RightMountPoint { get; private set; }

        public void EnsureBuilt()
        {
            if (built && LeanPivot != null) return;
            var existing = transform.Find("Visuals");
            if (existing != null) Destroy(existing.gameObject);

            var template = Resources.Load<Material>("FoundationLit");
            if (template == null) throw new System.InvalidOperationException("Missing FoundationLit material for motorcycle.");

            var paint = CreateMat(template, new Color(0.52f, 0.09f, 0.09f), 0.55f, 0.25f);       // Deep commuter maroon
            var stripe = CreateMat(template, new Color(0.90f, 0.72f, 0.30f), 0.45f, 0.2f);       // Warm gold trim
            var frame = CreateMat(template, new Color(0.11f, 0.12f, 0.13f), 0.35f, 0.2f);        // Matte charcoal frame
            var chrome = CreateMat(template, new Color(0.76f, 0.78f, 0.80f), 0.78f, 0.85f);      // Forks/exhaust/mirrors
            var rubber = CreateMat(template, new Color(0.06f, 0.06f, 0.07f), 0.15f, 0.0f);       // Tyres/grips/seat
            var engine = CreateMat(template, new Color(0.36f, 0.37f, 0.39f), 0.5f, 0.65f);       // Alloy engine block
            var indicator = CreateMat(template, new Color(0.88f, 0.46f, 0.06f), 0.5f, 0.1f);     // Amber turn lights
            var plate = CreateMat(template, new Color(0.92f, 0.92f, 0.90f), 0.25f, 0.0f);        // Number plate
            headlightMat = CreateMat(template, new Color(0.92f, 0.90f, 0.78f), 0.6f, 0.1f);
            taillightMat = CreateMat(template, new Color(0.55f, 0.06f, 0.06f), 0.45f, 0.05f);

            var root = new GameObject("Visuals").transform;
            root.SetParent(transform, false);

            // Pivot at ground line so chassis banking leans naturally around the tyre contact patch.
            LeanPivot = Node("LeanPivot", root, Vector3.zero);
            var detailed = Node("LOD0_Detailed", LeanPivot, Vector3.zero);

            // Tubular frame & lower cradle
            Part("Main spine", detailed, PrimitiveType.Cube, new Vector3(0, 0.68f, 0.04f), new Vector3(0.14f, 0.14f, 1.05f), frame, new Vector3(10, 0, 0));
            Part("Lower cradle", detailed, PrimitiveType.Cube, new Vector3(0, 0.38f, 0.05f), new Vector3(0.20f, 0.10f, 0.72f), frame);
            Part("Rear swingarm L", detailed, PrimitiveType.Cube, new Vector3(-0.12f, 0.33f, -0.34f), new Vector3(0.045f, 0.065f, 0.64f), frame);
            Part("Rear swingarm R", detailed, PrimitiveType.Cube, new Vector3(0.12f, 0.33f, -0.34f), new Vector3(0.045f, 0.065f, 0.64f), frame);

            // 125cc air-cooled single-cylinder engine & chrome commuter exhaust
            Part("Crankcase", detailed, PrimitiveType.Cylinder, new Vector3(0, 0.38f, -0.02f), new Vector3(0.28f, 0.15f, 0.28f), engine, new Vector3(0, 0, 90));
            Part("Cylinder block", detailed, PrimitiveType.Cube, new Vector3(0, 0.56f, 0.10f), new Vector3(0.22f, 0.24f, 0.20f), engine, new Vector3(14, 0, 0));
            Part("Exhaust header", detailed, PrimitiveType.Cylinder, new Vector3(0.15f, 0.34f, 0.12f), new Vector3(0.055f, 0.20f, 0.055f), chrome, new Vector3(72, 0, 0));
            Part("Exhaust muffler", detailed, PrimitiveType.Cylinder, new Vector3(0.18f, 0.32f, -0.36f), new Vector3(0.095f, 0.44f, 0.095f), chrome, new Vector3(84, 0, 0));
            Part("Chain guard", detailed, PrimitiveType.Cube, new Vector3(-0.15f, 0.34f, -0.36f), new Vector3(0.04f, 0.14f, 0.62f), frame);

            // Sculpted commuter fuel tank + side panels + trim stripes
            Part("Fuel tank", detailed, PrimitiveType.Capsule, new Vector3(0, 0.85f, 0.22f), new Vector3(0.32f, 0.32f, 0.24f), paint, new Vector3(82, 0, 0));
            Part("Tank stripe", detailed, PrimitiveType.Cube, new Vector3(0, 0.87f, 0.22f), new Vector3(0.33f, 0.035f, 0.42f), stripe, new Vector3(-8, 0, 0));
            Part("Fuel cap", detailed, PrimitiveType.Cylinder, new Vector3(0, 0.96f, 0.28f), new Vector3(0.09f, 0.015f, 0.09f), chrome);
            Part("Side panel L", detailed, PrimitiveType.Cube, new Vector3(-0.15f, 0.66f, -0.14f), new Vector3(0.05f, 0.20f, 0.34f), paint);
            Part("Side panel R", detailed, PrimitiveType.Cube, new Vector3(0.15f, 0.66f, -0.14f), new Vector3(0.05f, 0.20f, 0.34f), paint);

            // Flat Indian commuter bench seat + chrome pillion grab rail + saree guard
            Part("Commuter seat", detailed, PrimitiveType.Cube, new Vector3(0, 0.79f, -0.28f), new Vector3(0.30f, 0.12f, 0.68f), rubber, new Vector3(-2, 0, 0));
            Part("Seat tail cowl", detailed, PrimitiveType.Cube, new Vector3(0, 0.75f, -0.68f), new Vector3(0.24f, 0.11f, 0.24f), paint);
            Part("Grab rail", detailed, PrimitiveType.Cube, new Vector3(0, 0.84f, -0.70f), new Vector3(0.30f, 0.035f, 0.22f), chrome);
            Part("Saree guard", detailed, PrimitiveType.Cube, new Vector3(-0.17f, 0.48f, -0.52f), new Vector3(0.02f, 0.24f, 0.34f), frame);

            // Rear twin shocks, rear mudguard, tail lamp & plate
            foreach (float side in new[] { -1f, 1f })
                Part("Rear shock", detailed, PrimitiveType.Cylinder, new Vector3(side * 0.14f, 0.54f, -0.52f), new Vector3(0.05f, 0.22f, 0.05f), chrome, new Vector3(-16, 0, 0));
            Part("Rear mudguard", detailed, PrimitiveType.Cube, new Vector3(0, 0.59f, -0.78f), new Vector3(0.18f, 0.06f, 0.34f), frame, new Vector3(28, 0, 0));
            Part("Taillight lens", detailed, PrimitiveType.Cube, new Vector3(0, 0.74f, -0.82f), new Vector3(0.14f, 0.09f, 0.05f), taillightMat);
            Part("Rear indicator L", detailed, PrimitiveType.Sphere, new Vector3(-0.13f, 0.72f, -0.81f), new Vector3(0.05f, 0.05f, 0.06f), indicator);
            Part("Rear indicator R", detailed, PrimitiveType.Sphere, new Vector3(0.13f, 0.72f, -0.81f), new Vector3(0.05f, 0.05f, 0.06f), indicator);
            Part("Rear number plate", detailed, PrimitiveType.Cube, new Vector3(0, 0.56f, -0.88f), new Vector3(0.20f, 0.10f, 0.02f), plate, new Vector3(14, 0, 0));

            // Rider footpegs
            Part("Footpeg bar", detailed, PrimitiveType.Cylinder, new Vector3(0, 0.29f, -0.04f), new Vector3(0.035f, 0.24f, 0.035f), rubber, new Vector3(0, 0, 90));

            // Kickstand pivot (deployed when parked, retracted while riding)
            KickstandPivot = Node("KickstandPivot", detailed, new Vector3(-0.14f, 0.28f, -0.14f));
            Part("Kickstand leg", KickstandPivot, PrimitiveType.Cube, new Vector3(-0.07f, -0.14f, -0.02f), new Vector3(0.035f, 0.30f, 0.035f), frame, new Vector3(0, 0, -24));

            // Rear wheel assembly (z = -0.64, radius = 0.31)
            RearWheelSpin = BuildWheel("RearWheel", detailed, new Vector3(0, 0.31f, -0.64f), rubber, chrome);

            // Articulated front steering assembly (headstock at z = +0.46, y = 0.86)
            FrontForkPivot = Node("FrontForkPivot", detailed, new Vector3(0, 0.86f, 0.46f));
            foreach (float side in new[] { -1f, 1f })
            {
                Part("Front fork tube", FrontForkPivot, PrimitiveType.Cylinder, new Vector3(side * 0.10f, -0.26f, 0.09f), new Vector3(0.042f, 0.34f, 0.042f), chrome, new Vector3(-20, 0, 0));
                Part("Mirror stem", FrontForkPivot, PrimitiveType.Cylinder, new Vector3(side * 0.22f, 0.21f, -0.04f), new Vector3(0.015f, 0.09f, 0.015f), chrome, new Vector3(0, 0, -side * 22));
                Part("Mirror head", FrontForkPivot, PrimitiveType.Cube, new Vector3(side * 0.27f, 0.29f, -0.05f), new Vector3(0.11f, 0.065f, 0.03f), frame);
                Part("Front indicator", FrontForkPivot, PrimitiveType.Sphere, new Vector3(side * 0.16f, -0.02f, 0.14f), new Vector3(0.055f, 0.055f, 0.07f), indicator);
            }
            Part("Handlebar", FrontForkPivot, PrimitiveType.Cylinder, new Vector3(0, 0.13f, -0.05f), new Vector3(0.032f, 0.36f, 0.032f), chrome, new Vector3(0, 0, 90));
            Part("Grip L", FrontForkPivot, PrimitiveType.Cylinder, new Vector3(-0.31f, 0.13f, -0.05f), new Vector3(0.042f, 0.08f, 0.042f), rubber, new Vector3(0, 0, 90));
            Part("Grip R", FrontForkPivot, PrimitiveType.Cylinder, new Vector3(0.31f, 0.13f, -0.05f), new Vector3(0.042f, 0.08f, 0.042f), rubber, new Vector3(0, 0, 90));
            Part("Instrument pod", FrontForkPivot, PrimitiveType.Cube, new Vector3(0, 0.11f, 0.05f), new Vector3(0.17f, 0.08f, 0.11f), frame, new Vector3(24, 0, 0));
            Part("Headlight housing", FrontForkPivot, PrimitiveType.Cylinder, new Vector3(0, -0.01f, 0.14f), new Vector3(0.20f, 0.08f, 0.20f), chrome, new Vector3(90, 0, 0));
            Part("Headlight lens", FrontForkPivot, PrimitiveType.Cylinder, new Vector3(0, -0.01f, 0.20f), new Vector3(0.18f, 0.015f, 0.18f), headlightMat, new Vector3(90, 0, 0));
            Part("Front visor", FrontForkPivot, PrimitiveType.Cube, new Vector3(0, 0.10f, 0.14f), new Vector3(0.22f, 0.14f, 0.05f), paint, new Vector3(-28, 0, 0));
            Part("Front mudguard", FrontForkPivot, PrimitiveType.Cube, new Vector3(0, -0.25f, 0.18f), new Vector3(0.15f, 0.05f, 0.34f), paint, new Vector3(-12, 0, 0));
            Part("Front number plate", FrontForkPivot, PrimitiveType.Cube, new Vector3(0, -0.17f, 0.22f), new Vector3(0.18f, 0.06f, 0.02f), plate, new Vector3(-18, 0, 0));

            // Front wheel relative to FrontForkPivot -> sits at (0, 0.31, +0.64) in bike space
            FrontWheelSpin = BuildWheel("FrontWheel", FrontForkPivot, new Vector3(0, -0.55f, 0.18f), rubber, chrome);

            // Rider pose & mount anchors
            SeatAnchor = Node("SeatAnchor", LeanPivot, new Vector3(0, 0.84f, -0.20f));
            LeftGripAnchor = Node("LeftGripAnchor", FrontForkPivot, new Vector3(-0.31f, 0.13f, -0.05f));
            RightGripAnchor = Node("RightGripAnchor", FrontForkPivot, new Vector3(0.31f, 0.13f, -0.05f));
            LeftPegAnchor = Node("LeftPegAnchor", LeanPivot, new Vector3(-0.24f, 0.29f, -0.04f));
            RightPegAnchor = Node("RightPegAnchor", LeanPivot, new Vector3(0.24f, 0.29f, -0.04f));
            LeftMountPoint = Node("LeftMountPoint", transform, new Vector3(-1.05f, 0f, -0.15f));
            RightMountPoint = Node("RightMountPoint", transform, new Vector3(1.05f, 0f, -0.15f));

            // Simplified far LOD1 proxy (non-colliding) for mobile performance
            var proxy = Node("LOD1_Proxy", LeanPivot, Vector3.zero);
            Part("Proxy chassis", proxy, PrimitiveType.Cube, new Vector3(0, 0.62f, 0), new Vector3(0.38f, 0.52f, 1.75f), paint);
            Part("Proxy wheels", proxy, PrimitiveType.Cube, new Vector3(0, 0.31f, 0), new Vector3(0.18f, 0.62f, 1.88f), rubber);

            var lod = root.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[]
            {
                new LOD(0.08f, detailed.GetComponentsInChildren<Renderer>()),
                new LOD(0.015f, proxy.GetComponentsInChildren<Renderer>())
            });
            lod.RecalculateBounds();
            SetKickstand(true);
            SetLights(false, false);
            built = true;
        }

        private static Transform BuildWheel(string name, Transform parent, Vector3 localPos, Material rubber, Material chrome)
        {
            var pivot = Node(name, parent, localPos);
            // Outer tyre
            Part("Tyre", pivot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.62f, 0.065f, 0.62f), rubber, new Vector3(0, 0, 90));
            // Inner rim
            Part("Rim", pivot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.42f, 0.072f, 0.42f), chrome, new Vector3(0, 0, 90));
            // Visible spokes so wheel rotation is obvious at any speed
            Part("Spoke A", pivot, PrimitiveType.Cube, Vector3.zero, new Vector3(0.085f, 0.40f, 0.035f), rubber);
            Part("Spoke B", pivot, PrimitiveType.Cube, Vector3.zero, new Vector3(0.085f, 0.035f, 0.40f), rubber);
            Part("Axle hub", pivot, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.12f, 0.095f, 0.12f), chrome, new Vector3(0, 0, 90));
            return pivot;
        }

        public void ApplyVisuals(float leanAngleDeg, float steerAngleDeg, float wheelSpinDeltaDeg, bool engineRunning, bool braking, bool parked)
        {
            if (!built) return;
            if (LeanPivot != null) LeanPivot.localRotation = Quaternion.Euler(0f, 0f, leanAngleDeg);
            if (FrontForkPivot != null) FrontForkPivot.localRotation = Quaternion.Euler(0f, steerAngleDeg, 0f);
            if (FrontWheelSpin != null) FrontWheelSpin.Rotate(wheelSpinDeltaDeg, 0f, 0f, Space.Self);
            if (RearWheelSpin != null) RearWheelSpin.Rotate(wheelSpinDeltaDeg, 0f, 0f, Space.Self);
            SetKickstand(parked);
            SetLights(engineRunning, braking);
        }

        public void SetKickstand(bool deployed)
        {
            if (KickstandPivot == null) return;
            KickstandPivot.localRotation = deployed ? Quaternion.Euler(0f, 0f, 0f) : Quaternion.Euler(82f, 0f, 0f);
        }

        public void SetLights(bool engineRunning, bool braking)
        {
            if (headlightMat != null)
            {
                Color head = engineRunning ? new Color(1f, 0.96f, 0.80f) : new Color(0.62f, 0.62f, 0.58f);
                headlightMat.color = head;
                if (headlightMat.HasProperty("_EmissionColor"))
                {
                    headlightMat.EnableKeyword("_EMISSION");
                    headlightMat.SetColor("_EmissionColor", engineRunning ? head * 1.4f : Color.black);
                }
            }
            if (taillightMat != null)
            {
                Color tail = braking ? new Color(1f, 0.12f, 0.08f) : engineRunning ? new Color(0.75f, 0.08f, 0.06f) : new Color(0.38f, 0.05f, 0.05f);
                taillightMat.color = tail;
                if (taillightMat.HasProperty("_EmissionColor"))
                {
                    taillightMat.EnableKeyword("_EMISSION");
                    taillightMat.SetColor("_EmissionColor", braking ? tail * 1.8f : engineRunning ? tail * 0.45f : Color.black);
                }
            }
        }

        private Material CreateMat(Material template, Color color, float smoothness, float metallic)
        {
            var mat = new Material(template) { color = color, enableInstancing = true };
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            ownedMaterials.Add(mat);
            return mat;
        }

        private static Transform Node(string name, Transform parent, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go.transform;
        }

        private static GameObject Part(string name, Transform parent, PrimitiveType shape, Vector3 localPos, Vector3 scale, Material mat, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) { col.enabled = false; Destroy(col); }
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private void OnDestroy()
        {
            foreach (var mat in ownedMaterials) if (mat != null) Destroy(mat);
            ownedMaterials.Clear();
        }
    }
}
