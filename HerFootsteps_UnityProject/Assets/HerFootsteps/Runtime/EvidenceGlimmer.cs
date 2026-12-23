using UnityEngine;

namespace HerFootsteps
{
    [RequireComponent(typeof(ClueDiscovery))]
    public sealed class EvidenceGlimmer : MonoBehaviour
    {
        public Light glint;
        public Camera view;
        [Min(1)] public float distance = 6;
        [Min(0)] public float peak = .32f;
        ClueDiscovery clue;

        void Awake() => clue = GetComponent<ClueDiscovery>();
        void OnDisable() { if (glint) glint.enabled = false; }

        void Update()
        {
            if (!glint) return;
            glint.enabled = false;
            if (!view || !clue.CanInteract) return;
            var origin = view.transform.position;
            float fade = Mathf.Clamp01((distance - Vector3.Distance(origin, glint.transform.position)) / 2);
            if (fade <= 0) return;
            if (Physics.Linecast(origin, glint.transform.position, out var hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(transform)) return;
            glint.intensity = peak * fade * (.75f + .25f * Mathf.Sin(Time.time * 2));
            glint.enabled = true;
        }
    }
}
