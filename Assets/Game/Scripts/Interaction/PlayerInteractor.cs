using SheruBhai.Core;
using UnityEngine;

namespace SheruBhai.Interaction
{
    [DefaultExecutionOrder(120)]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [SerializeField, Range(1f, 4f)] private float range = 2.6f;
        private readonly Collider[] candidates = new Collider[32];
        private readonly RaycastHit[] blockers = new RaycastHit[32];
        private InputManager input;
        private InteractionContext context;
        private float nextScan;
        private string cachedPrompt = "";
        public Interactable Target { get; private set; }
        public string Prompt => Target != null && Target.isActiveAndEnabled ? cachedPrompt : "";
        public void Bind(InputManager source, InteractionContext interactionContext) { input = source; context = interactionContext; }
        private void Update()
        {
            if (input == null || !input.GameplayEnabled) { Target = null; return; }
            if (Time.time >= nextScan) { Scan(); nextScan = Time.time + 0.08f; }
            if (input.InteractPressed) { Scan(); TryInteract(); }
        }
        public void Scan()
        {
            if (context == null) return;
            Target = null;
            Vector3 origin = transform.position + Vector3.up;
            float scanRadius = Mathf.Max(range, 3.6f);
            int count = Physics.OverlapSphereNonAlloc(origin, scanRadius, candidates, ~0, QueryTriggerInteraction.Ignore);
            var found = count == candidates.Length ? Physics.OverlapSphere(origin, scanRadius, ~0, QueryTriggerInteraction.Ignore) : candidates;
            if (found != candidates) count = found.Length;
            float best = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                var candidate = found[i].GetComponentInParent<Interactable>();
                if (candidate == null || !InReach(candidate) || !candidate.CanInteract(context)) continue;
                Vector3 delta = candidate.InteractionPoint - origin;
                float score = delta.sqrMagnitude + (1f - Vector3.Dot(transform.forward, delta.normalized)) * 0.6f;
                if (score >= best || !HasLineOfSight(candidate)) continue;
                best = score; Target = candidate;
            }
            cachedPrompt = Target != null ? Target.Prompt : "";
        }
        public bool TryInteract()
        {
            if (input == null || !input.GameplayEnabled || Target == null || !InReach(Target)
                || !Target.CanInteract(context) || !HasLineOfSight(Target)) return false;
            bool result = Target.Interact(context);
            Scan();
            return result;
        }
        private bool InReach(Interactable target)
        {
            float effective = target.CustomRange > 0f ? target.CustomRange : range;
            return (target.InteractionPoint - (transform.position + Vector3.up)).sqrMagnitude <= effective * effective;
        }
        private bool HasLineOfSight(Interactable candidate)
        {
            Vector3 origin = transform.position + Vector3.up * 1.25f;
            Vector3 delta = candidate.InteractionPoint - origin;
            int count = Physics.RaycastNonAlloc(origin, delta.normalized, blockers, delta.magnitude, ~0, QueryTriggerInteraction.Ignore);
            var hits = count == blockers.Length ? Physics.RaycastAll(origin, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore) : blockers;
            if (hits != blockers) count = hits.Length;
            for (int i = 0; i < count; i++)
            {
                Transform other = hits[i].collider.transform;
                if (!other.IsChildOf(transform) && !other.IsChildOf(candidate.transform)) return false;
            }
            return true;
        }
        private void OnDisable() => Target = null;
    }
}
