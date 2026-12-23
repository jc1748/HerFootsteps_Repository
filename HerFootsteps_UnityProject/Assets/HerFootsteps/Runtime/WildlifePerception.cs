using UnityEngine;

namespace HerFootsteps
{
    public sealed class WildlifePerception : MonoBehaviour
    {
        public WildlifeProfile profile;
        public PlayerComposure player;
        public Camera view;
        [Tooltip("Visual child roots only. Keep shared animator, AI and collision on the parent.")]
        public Transform[] variants;
        [Min(1)] public float interval = 14;
        public int Current { get; private set; } = -1;
        Renderer[][] meshes;
        readonly Plane[] planes = new Plane[6];
        float next;

        void Start()
        {
            if (!view || !profile || !player || variants == null || variants.Length == 0) { enabled = false; return; }
            meshes = new Renderer[variants.Length][];
            for (int i = 0; i < variants.Length; i++)
            {
                if (!variants[i] || variants[i] == transform || !variants[i].IsChildOf(transform))
                {
                    Debug.LogWarning("Expected a visual child for each wildlife variant", this);
                    enabled = false;
                    return;
                }
                meshes[i] = variants[i].GetComponentsInChildren<Renderer>(true);
            }
            Choose();
        }

        void LateUpdate()
        {
            if (Time.time < next) return;
            next = Time.time + 1;
            GeometryUtility.CalculateFrustumPlanes(view, planes);
            foreach (var group in meshes)
                foreach (var mesh in group)
                    if (GeometryUtility.TestPlanesAABB(planes, mesh.bounds)) return;
            Choose();
        }

        void Choose()
        {
            Current = profile.Select(100 * player.Current / player.Capacity, Random.value, meshes.Length);
            for (int i = 0; i < meshes.Length; i++)
                foreach (var mesh in meshes[i]) mesh.forceRenderingOff = i != Current;
            next = Time.time + Mathf.Max(1, interval) * Random.Range(.9f, 1.1f);
        }
    }
}
