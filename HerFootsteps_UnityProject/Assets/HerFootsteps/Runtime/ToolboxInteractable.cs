using UnityEngine;

namespace HerFootsteps
{
    public enum ToolboxReward { Battery, Flare, Clue }

    public sealed class ToolboxInteractable : Interactable
    {
        [SerializeField] private NoiseChannel noise;
        [SerializeField] private ItemDefinition battery, flare;
        [Tooltip("Optional discoveries only. Never put mandatory route clues in this pool.")]
        [SerializeField] private ClueDiscovery[] optionalClues;
        [Header("Relative weights, normalized at use")]
        [SerializeField, Min(0)] private float batteryWeight = 89, flareWeight = 8, clueWeight = 3;
        [Header("Tap E when the marker enters the highlighted window")]
        [SerializeField, Min(.5f)] private float searchSeconds = 1.8f;
        [SerializeField, Range(.1f,.5f)] private float successWindow = .25f;
        [SerializeField, Min(1)] private float cancelDistance = 3;
        [SerializeField, Min(0)] private float failureIntensity = 1, failureRange = 22;
        [SerializeField] private AudioSource feedback;
        [SerializeField] private AudioClip failureClip, successClip, searchClip;
        private PlayerInteractor actor;
        private PlayerInputReader input;
        private float elapsed, windowStart;
        private int startedFrame;
        private bool spent;
        private ItemDefinition pending;
        public bool Searching { get; private set; }
        public float SearchSeconds => searchSeconds;
        public float Progress => Mathf.Clamp01(elapsed / Mathf.Max(.5f, searchSeconds));
        public float WindowStart => windowStart;
        public float WindowWidth => successWindow;
        public override bool CanInteract => base.CanInteract && !Searching && (!spent || pending != null);
        public override string Prompt => pending != null ? "Collect " + pending.DisplayName : "Search toolbox";
        public ToolboxReward RollReward(float unitRoll)
        {
            float total = Mathf.Max(0,batteryWeight)+Mathf.Max(0,flareWeight)+Mathf.Max(0,clueWeight);
            float roll = Mathf.Clamp(unitRoll,0,.999999f)*total;
            return total <= 0 || roll < batteryWeight ? ToolboxReward.Battery : roll < batteryWeight+flareWeight ? ToolboxReward.Flare : ToolboxReward.Clue;
        }
        public override void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract || interactor == null) return;
            actor = interactor;
            if (pending != null) { Collect(); return; }
            if (feedback != null && searchClip != null) { feedback.clip = searchClip; feedback.Play(); }
            spent = true; Searching = true; elapsed = 0; windowStart = Random.Range(.3f, .7f-successWindow*.5f);
            startedFrame = Time.frameCount; input = actor.GetComponent<PlayerInputReader>();
        }
        private void Update()
        {
            if (!Searching || Time.frameCount <= startedFrame) return;
            TickSearch(input != null && input.InteractPressed, Time.deltaTime,
                input != null && input.HasControl && actor != null && Vector3.Distance(actor.transform.position,transform.position) <= cancelDistance);
        }
        public void TickSearch(bool pressed,float dt,bool hasControl = true)
        {
            if (!Searching || dt <= 0) return;
            elapsed += dt;
            if (!hasControl) { Complete(false); return; }
            if (pressed) Complete(Progress >= windowStart && Progress <= windowStart+successWindow);
            else if (elapsed >= searchSeconds) Complete(false);
        }
        private void Complete(bool success)
        {
            Searching = false;
            if (feedback != null) feedback.Stop();
            if (actor == null) return;
            var hud = actor.GetComponent<PresentationHud>();
            if (!success)
            {
                if (feedback != null && failureClip != null) feedback.PlayOneShot(failureClip);
                noise?.Emit(NoiseKind.Environment,transform.position,failureIntensity,failureRange,gameObject,actor.gameObject);
                hud?.Notify("The lid slams. That was loud!",4); return;
            }
            if (feedback != null && successClip != null) feedback.PlayOneShot(successClip, .25f);
            var reward = RollReward(Random.value);
            if (reward == ToolboxReward.Clue && optionalClues != null)
                foreach (var clue in optionalClues)
                    if (clue != null && !clue.IsDiscovered && clue.TryDiscover(actor.GetComponent<PlayerComposure>(),hud)) return;
            // Exhausted optional pool falls back to a battery without advancing mandatory narrative.
            pending = reward == ToolboxReward.Flare ? flare : battery;
            if (pending == null) { hud?.Notify("The toolbox is empty."); return; }
            Collect();
        }
        private void Collect()
        {
            var inventory = actor.GetComponent<PlayerInventory>();
            if (inventory != null && inventory.TryAdd(pending)) pending = null;
            else actor.GetComponent<PresentationHud>()?.Notify("Make room, then collect the supply from the toolbox.",4);
        }
        private void OnDisable() { Searching = false; actor = null; input = null; }
    }
}
