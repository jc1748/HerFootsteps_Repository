using UnityEngine;

namespace HerFootsteps
{
    public sealed class CryptidSightings : MonoBehaviour
    {
        public Transform[] silhouettes;
        public Camera view;
        public HuntController hunt;
        public PlayerHiding hiding;
        [Min(0)] public float interval = 65;
        [Min(.1f)] public float duration = 3.2f;
        public Vector2 distance = new(10, 23);
        public Transform Visible { get; private set; }
        bool[] seen;
        float next, end;

        void Awake()
        {
            seen = new bool[silhouettes.Length];
            foreach (var shape in silhouettes) if (shape) shape.gameObject.SetActive(false);
        }
        void OnEnable() => hunt.StateChanged += Changed;
        void OnDisable() { hunt.StateChanged -= Changed; Hide(); }
        void Changed(HuntState state) { if (state != HuntState.Exploration) Hide(); }
        void Hide()
        {
            if (Visible) Visible.gameObject.SetActive(false);
            Visible = null;
        }

        void LateUpdate()
        {
            if (Visible && (Time.time >= end || Vector3.Distance(view.transform.position, Visible.position) < distance.x * .7f)) Hide();
            if (Visible || Time.time < next || hunt.State != HuntState.Exploration || hiding.IsHidden) return;
            next = Time.time + .2f;
            for (int i = 0; i < silhouettes.Length; i++)
            {
                var shape = silhouettes[i];
                if (seen[i] || !shape) continue;
                var origin = view.transform.position;
                var target = shape.position + Vector3.up * 2;
                var point = view.WorldToViewportPoint(target);
                float range = Vector3.Distance(origin, target);
                if (range < distance.x || range > distance.y || point.z <= 0 || point.x < .04f ||
                    point.x > .96f || point.y < .15f || point.y > .85f ||
                    Physics.Linecast(origin, target, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                shape.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(origin - shape.position, Vector3.up));
                Visible = shape;
                seen[i] = true;
                shape.gameObject.SetActive(true);
                end = Time.time + duration;
                next = end + interval;
                break;
            }
        }
    }
}
