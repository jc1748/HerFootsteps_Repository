using UnityEngine;
using UnityEngine.UI;

namespace HerFootsteps
{
    // A transparent edge gradient below the HUD. No camera transform or projection changes.
    public sealed class ComposureFeedback : MaskableGraphic
    {
        public PlayerComposure player;
        public PresentationDebugMode debugMode;
        public ComposureIndicator dial;
        public Text percent;
        public bool showMeter = true;
        public AudioSource source;
        public AudioClip downwardCue;
        [Range(0,.4f)] public float edgeOpacity = .19f;
        [Range(0,.35f)] public float fogTint = .16f;
        [Min(.1f)] public float easeSeconds = 4;
        public float Severity { get; private set; }
        float target, ripple;
        Color original;

        protected override void OnEnable()
        {
            base.OnEnable();
            if (!Application.isPlaying || !player) return;
            original = RenderSettings.fogColor;
            player.StateChanged += Changed;
            target = (int)player.State / 3f;
        }

        protected override void OnDisable()
        {
            if (player) player.StateChanged -= Changed;
            if (Application.isPlaying && player)
            {
                RenderSettings.fogColor = original;
                if (dial) dial.enabled = true;
                if (percent) percent.enabled = true;
            }
            base.OnDisable();
        }

        void Changed(ComposureChange change)
        {
            target = (int)change.State / 3f;
            if (change.State <= change.PreviousState) return;
            ripple = 1;
            if (downwardCue && source) source.PlayOneShot(downwardCue);
        }

        void LateUpdate()
        {
            if (!Application.isPlaying || !player) return;
            bool visible = showMeter || (debugMode && debugMode.Visible);
            if (dial) dial.enabled = visible;
            if (percent) percent.enabled = visible;
            float before = Severity;
            Severity = Mathf.MoveTowards(Severity, target, Time.deltaTime / Mathf.Max(.1f, easeSeconds));
            if (before == Severity && ripple <= 0) return;
            ripple = Mathf.MoveTowards(ripple, 0, Time.deltaTime * .45f);
            RenderSettings.fogColor = Color.Lerp(original, new Color(.16f,.12f,.16f), Severity * fogTint);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            Color edge = new Color(.055f,.018f,.048f,edgeOpacity * (Severity + ripple * .45f));
            for (int side = 0; side < 2; side++)
            {
                float x = side == 0 ? rect.xMin : rect.xMax;
                float inset = rect.width * (.15f + .04f * ripple * Mathf.Sin(6 * ripple)) * (1 - side * 2);
                int first = vh.currentVertCount;
                vh.AddVert(new Vector2(x,rect.yMin),edge,Vector2.zero);
                vh.AddVert(new Vector2(x,rect.yMax),edge,Vector2.zero);
                vh.AddVert(new Vector2(x+inset,rect.yMax),Color.clear,Vector2.zero);
                vh.AddVert(new Vector2(x+inset,rect.yMin),Color.clear,Vector2.zero);
                vh.AddTriangle(first,first+1,first+2);
                vh.AddTriangle(first,first+2,first+3);
            }
        }
    }
}
