using SheruBhai.Interaction;
using SheruBhai.Mission;
using SheruBhai.Player;
using UnityEngine;

namespace SheruBhai.World
{
    // Bounded collision/interaction course, not the final Indian village map.
    public sealed class PlayerTestYard : MonoBehaviour
    {
        private Material ground, accent;
        public void Build(Material groundMaterial, Material accentMaterial)
        {
            ground = groundMaterial; accent = accentMaterial;
            Block("North boundary", new Vector3(0, 2, 20), new Vector3(41, 4, 1));
            Block("South boundary", new Vector3(0, 2, -20), new Vector3(41, 4, 1));
            Block("East boundary", new Vector3(20, 2, 0), new Vector3(1, 4, 40));
            Block("West boundary", new Vector3(-20, 2, 0), new Vector3(1, 4, 40));
            var ramp = Block("18 degree walkable ramp", new Vector3(-8, 1.12f, 0), new Vector3(3, 0.25f, 6));
            ramp.transform.rotation = Quaternion.Euler(-18, 0, 0);
            Block("Raised platform", new Vector3(-8, 1.99f, 4.25f), new Vector3(3, 0.3f, 2.5f));
            for (int i = 0; i < 5; i++)
                Block("Step " + i, new Vector3(8, (i + 1) * 0.09f, -2 + i * 0.7f), new Vector3(3, (i + 1) * 0.18f, 0.72f));
            Block("Camera obstruction wall", new Vector3(0, 1.7f, 10), new Vector3(10, 3.4f, 0.3f));
            Block("Jump head-clearance beam", new Vector3(0, 2.6f, 5), new Vector3(4, 0.3f, 1));
            Door();
            var npc = new GameObject("Mohan — practice guide"); npc.transform.SetParent(transform, false); npc.transform.position = new Vector3(3, 0, -1);
            var npcCollider = npc.AddComponent<CapsuleCollider>(); npcCollider.center = Vector3.up * 0.95f; npcCollider.height = 1.9f; npcCollider.radius = 0.28f;
            npc.AddComponent<ProceduralCharacter>().Build(null);
            var dialogue = npc.AddComponent<InfoInteractable>(); dialogue.displayName = "Mohan"; dialogue.kind = InformationKind.NPC;
            dialogue.lines = new[] { "Namaste! Try the ramp and steps. Hold SPRINT to move faster.", "The practice marker rewards a real jump. The counter sells water for Rs 20." };
            var shop = Block("Nukkad water counter", new Vector3(6, 0.55f, 6), new Vector3(2, 1.1f, 0.8f)).AddComponent<ShopInteractable>();
            shop.displayName = "Nukkad water counter"; shop.localPromptPoint = new Vector3(0, 0.6f, 0); // local scale applies; keep within reach
            var pickup = Block("Notebook pickup", new Vector3(2, 0.12f, -5), new Vector3(0.4f, 0.2f, 0.3f)).AddComponent<PickupInteractable>();
            pickup.displayName = "notebook"; pickup.localPromptPoint = Vector3.zero;
            var point = Block("Controls practice marker", new Vector3(-5, 0.5f, -6), new Vector3(0.7f, 1, 0.7f)).AddComponent<MissionPointInteractable>();
            point.displayName = "Jump and return"; point.localPromptPoint = new Vector3(0, 0.4f, 0);
            point.definition = Resources.Load<MissionDefinition>("Missions/ControlsPractice");
            Vehicle();
        }
        private GameObject Block(string name, Vector3 position, Vector3 scale)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name;
            obj.transform.SetParent(transform, false); obj.transform.position = position; obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = accent; return obj;
        }
        private void Door()
        {
            Block("Door post left", new Vector3(-3.75f, 1.1f, -1), new Vector3(0.25f, 2.2f, 0.3f));
            Block("Door post right", new Vector3(-2.25f, 1.1f, -1), new Vector3(0.25f, 2.2f, 0.3f));
            Block("Door lintel", new Vector3(-3, 2.25f, -1), new Vector3(1.8f, 0.25f, 0.3f));
            var hinge = new GameObject("Practice house door"); hinge.transform.SetParent(transform, false); hinge.transform.position = new Vector3(-3.6f, 0, -1);
            var pivot = new GameObject("Leaf pivot").transform; pivot.SetParent(hinge.transform, false);
            var leaf = Block("Door leaf", new Vector3(-3, 1, -1), new Vector3(1.2f, 2, 0.14f)); leaf.transform.SetParent(pivot, true);
            var door = hinge.AddComponent<DoorInteractable>(); door.leaf = pivot; door.displayName = "practice door";
            door.localPromptPoint = new Vector3(0.6f, 1, 0);
        }
        private void Vehicle()
        {
            var bike = new GameObject("Original motorcycle inspection placeholder"); bike.transform.SetParent(transform, false); bike.transform.position = new Vector3(-6, 0, 7);
            var frame = Block("Bike frame", new Vector3(-6, 0.65f, 7), new Vector3(0.35f, 0.4f, 1.35f)); frame.transform.SetParent(bike.transform, true);
            var seat = Block("Bike seat", new Vector3(-6, 0.94f, 6.85f), new Vector3(0.45f, 0.12f, 0.85f)); seat.transform.SetParent(bike.transform, true);
            for (int i = -1; i <= 1; i += 2)
            {
                var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder); wheel.name = "Wheel"; wheel.transform.SetParent(bike.transform, false);
                wheel.transform.localPosition = new Vector3(0, 0.34f, i * 0.72f); wheel.transform.localRotation = Quaternion.Euler(0, 0, 90);
                wheel.transform.localScale = new Vector3(0.68f, 0.08f, 0.68f); wheel.GetComponent<Renderer>().sharedMaterial = ground;
            }
            var inspect = bike.AddComponent<InfoInteractable>(); inspect.kind = InformationKind.Vehicle; inspect.displayName = "Raahi prototype";
            inspect.localPromptPoint = new Vector3(0, 0.8f, 0);
            inspect.lines = new[] { "An original motorcycle placeholder. Inspection works; riding comes in Phase 4." };
        }
    }
}
