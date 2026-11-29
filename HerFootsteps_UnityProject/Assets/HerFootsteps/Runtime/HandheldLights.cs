using UnityEngine;

namespace HerFootsteps
{
    public enum HandheldLightKind { Flashlight, Lighter, Lantern, Flare }

    // Alternative lights share the existing inventory, F input, and NoiseChannel.
    public sealed class HandheldLights : MonoBehaviour
    {
        [SerializeField] private PlayerInputReader input;
        [SerializeField] private PlayerFlashlight flashlight;
        [SerializeField] private NoiseChannel noise;
        [SerializeField] private Light lighter, lantern, flare;
        [SerializeField] private GameObject lighterModel, lanternModel, flareModel;
        [SerializeField, Min(0)] private float lighterRange = 2.2f, lighterIntensity = 5;
        [SerializeField, Min(0)] private float lanternRange = 8, lanternIntensity = 12;
        [SerializeField, Min(0)] private float flareRange = 10, flareIntensity = 18, flareSeconds = 25;
        [SerializeField, Min(.1f)] private float lanternNoiseInterval = 1.7f;
        [SerializeField, Min(0)] private float lanternNoiseIntensity = .45f, lanternNoiseRange = 15;
        [SerializeField] private AudioSource rattle;
        public HandheldLightKind Selected { get; private set; }
        public bool FlashlightSelected => Selected == HandheldLightKind.Flashlight;
        public bool AlternateActive => !FlashlightSelected && on;
        private bool on;
        private float noiseTime, flareRemaining;
        private Vector3 previousPosition;
        private void OnEnable() { previousPosition = transform.position; Sync(); }
        private void OnDisable()
        { on = false; if(lighter!=null)lighter.enabled=false;if(lantern!=null)lantern.enabled=false;if(flare!=null)flare.enabled=false; }
        public bool Use(HandheldLightKind kind)
        {
            if (kind == HandheldLightKind.Lighter || kind == HandheldLightKind.Lantern) return false;
            if (kind == HandheldLightKind.Flare && Selected == kind && flareRemaining > 0) return false;
            if (kind != HandheldLightKind.Flashlight) flashlight?.SwitchOff();
            Selected = kind; on = true; noiseTime = 0;
            if (kind == HandheldLightKind.Flare) flareRemaining = flareSeconds;
            else if (kind == HandheldLightKind.Flashlight && flashlight != null && !flashlight.IsActive) flashlight.Toggle();
            Sync(); return true;
        }
        private void Update()
        {
            if (!FlashlightSelected && input != null && input.FlashlightPressed) on = !on;
            bool carried = (transform.position-previousPosition).sqrMagnitude > .0001f;
            previousPosition=transform.position; Tick(Time.deltaTime,carried);
        }
        public void Tick(float dt,bool moving)
        {
            if (dt <= 0) return;
            if (Selected == HandheldLightKind.Flare)
            { flareRemaining=Mathf.Max(0,flareRemaining-dt); if(flareRemaining<=0)on=false; }
            if (Selected == HandheldLightKind.Lantern && (on || moving))
            {
                noiseTime-=dt;
                if(noiseTime<=0)
                {
                    noiseTime=Mathf.Max(.1f,lanternNoiseInterval);
                    noise?.Emit(NoiseKind.Lantern,transform.position,lanternNoiseIntensity,lanternNoiseRange,gameObject,gameObject);
                    if(rattle!=null && rattle.clip!=null)rattle.Play();
                }
            }
            else noiseTime=0;
            Sync();
        }
        private void Sync()
        {
            Apply(lighter,lighterModel,HandheldLightKind.Lighter,lighterRange,lighterIntensity);
            Apply(lantern,lanternModel,HandheldLightKind.Lantern,lanternRange,lanternIntensity);
            Apply(flare,flareModel,HandheldLightKind.Flare,flareRange,flareIntensity);
        }
        private void Apply(Light light,GameObject model,HandheldLightKind kind,float range,float intensity)
        {
            if(model!=null)model.SetActive(Selected==kind);
            if(light==null)return;
            light.range=range;light.intensity=intensity;light.enabled=isActiveAndEnabled && Selected==kind && on;
        }
    }
}
