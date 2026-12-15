using SheruBhai.Core;
using SheruBhai.NPC;
using UnityEngine;

namespace SheruBhai.Mission
{
    public sealed class MissionMarkerHost : MonoBehaviour
    {
        private GameObject beaconRoot;
        private Transform diamond;
        private Vector3 currentPosition;
        private bool visible;
        private string trackedNpcId;
        private NpcController cachedNpc;

        public bool IsMarkerVisible => visible && beaconRoot != null && beaconRoot.activeSelf;
        public Vector3 MarkerPosition => currentPosition;

        public void Initialize(Material emissiveMaterial)
        {
            if (beaconRoot != null) return;
            beaconRoot = new GameObject("Active Mission Marker");
            beaconRoot.transform.SetParent(transform, false);

            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Marker Beam";
            pillar.transform.SetParent(beaconRoot.transform, false);
            pillar.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            pillar.transform.localScale = new Vector3(0.22f, 3.2f, 0.22f);
            StripCollider(pillar);

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "Marker Ground Ring";
            ring.transform.SetParent(beaconRoot.transform, false);
            ring.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            ring.transform.localScale = new Vector3(1.8f, 0.04f, 1.8f);
            StripCollider(ring);

            var gem = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gem.name = "Marker Diamond";
            gem.transform.SetParent(beaconRoot.transform, false);
            gem.transform.localPosition = new Vector3(0f, 2.3f, 0f);
            gem.transform.localScale = Vector3.one * 0.52f;
            gem.transform.localRotation = Quaternion.Euler(45f, 0f, 45f);
            StripCollider(gem);
            diamond = gem.transform;

            if (emissiveMaterial != null)
            {
                pillar.GetComponent<Renderer>().sharedMaterial = emissiveMaterial;
                ring.GetComponent<Renderer>().sharedMaterial = emissiveMaterial;
                gem.GetComponent<Renderer>().sharedMaterial = emissiveMaterial;
            }

            beaconRoot.SetActive(false);
            RefreshTarget();
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null && GameManager.Instance.Missions != null)
                GameManager.Instance.Missions.Changed += RefreshTarget;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null && GameManager.Instance.Missions != null)
                GameManager.Instance.Missions.Changed -= RefreshTarget;
        }

        public void RefreshTarget()
        {
            if (beaconRoot == null) return;
            var game = GameManager.Instance;
            if (game == null || game.Missions == null)
            {
                SetVisible(false);
                return;
            }

            var obj = game.Missions.GetTrackedObjective();
            if (obj == null || !obj.hasMarker)
            {
                trackedNpcId = null;
                cachedNpc = null;
                SetVisible(false);
                return;
            }

            trackedNpcId = obj.targetNpcId;
            cachedNpc = FindNpc(trackedNpcId);
            currentPosition = cachedNpc != null ? cachedNpc.transform.position : obj.markerPosition;
            beaconRoot.transform.position = currentPosition;
            SetVisible(true);
        }

        private void Update()
        {
            if (!visible || beaconRoot == null) return;
            if (!string.IsNullOrWhiteSpace(trackedNpcId))
            {
                if (cachedNpc == null) cachedNpc = FindNpc(trackedNpcId);
                if (cachedNpc != null)
                {
                    currentPosition = cachedNpc.transform.position;
                    beaconRoot.transform.position = currentPosition;
                }
            }
            if (diamond != null)
            {
                diamond.Rotate(0f, 75f * Time.deltaTime, 0f, Space.World);
                float bob = 2.35f + Mathf.Sin(Time.time * 3f) * 0.25f;
                diamond.localPosition = new Vector3(0f, bob, 0f);
            }
        }

        private void SetVisible(bool show)
        {
            visible = show;
            if (beaconRoot != null && beaconRoot.activeSelf != show)
                beaconRoot.SetActive(show);
        }

        private static NpcController FindNpc(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId)) return null;
            foreach (var npc in FindObjectsByType<NpcController>(FindObjectsSortMode.None))
                if (npc.Definition != null && npc.Definition.id == npcId) return npc;
            return null;
        }

        private static void StripCollider(GameObject obj)
        {
            var col = obj.GetComponent<Collider>();
            if (col != null) Destroy(col);
        }
    }
}
