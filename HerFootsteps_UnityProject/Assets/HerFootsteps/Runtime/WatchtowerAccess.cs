using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace HerFootsteps
{
    public sealed class WatchtowerAccess : Interactable
    {
        public Transform lookout;
        public HuntController hunt;
        public HallucinationDirector director;
        public Image curtain;
        [Min(.1f)] public float reach = 2.6f;
        [Min(.05f)] public float fadeSeconds = .32f;
        [Range(.01f,.08f)] public float lookoutFog = .028f;
        public bool Aloft { get; private set; }
        public bool InTransit { get; private set; }
        FirstPersonMotor motor;
        Vector3 returnPoint;
        float returnYaw, fog;
        bool Blocked => hunt.State == HuntState.Warning || hunt.State == HuntState.Active ||
            hunt.State == HuntState.Failed || director.EncounterActive;
        public override bool CanInteract => base.CanInteract && !InTransit && (Aloft || !Blocked);
        public override string Prompt => Aloft ? "Return to the trail" : "Climb watchtower";
        public bool InReach(Transform player) => CanInteract && (Aloft ||
            Vector3.Distance(player.position, transform.position) <= reach);

        public override void Interact(PlayerInteractor actor)
        {
            if (!actor || !InReach(actor.transform)) return;
            motor = actor.GetComponent<FirstPersonMotor>();
            if (!motor || (!Aloft && (motor.MovementLocked || !motor.GetComponent<CharacterController>().isGrounded))) return;
            StartCoroutine(Travel(!Aloft));
        }

        IEnumerator Travel(bool up)
        {
            InTransit = true;
            motor.SetMovementLocked(true);
            yield return Fade(1);
            if (up && !Blocked)
            {
                returnPoint = motor.transform.position;
                returnYaw = motor.transform.eulerAngles.y;
                fog = RenderSettings.fogDensity;
                RenderSettings.fogDensity = lookoutFog;
                motor.Teleport(lookout.position);
                motor.Face(lookout.eulerAngles.y, lookout.eulerAngles.x);
                Aloft = true;
            }
            else if (Aloft) Return();
            yield return Fade(0);
            motor.SetMovementLocked(Aloft);
            InTransit = false;
        }

        IEnumerator Fade(float target)
        {
            while (curtain.color.a != target)
            {
                curtain.color = new Color(0, 0, 0, Mathf.MoveTowards(curtain.color.a, target,
                    Time.unscaledDeltaTime / Mathf.Max(.05f, fadeSeconds)));
                yield return null;
            }
        }

        void Return()
        {
            RenderSettings.fogDensity = fog;
            motor.Teleport(returnPoint);
            motor.Face(returnYaw, 0);
            Aloft = false;
        }

        void Update()
        {
            if (Aloft && !InTransit && Blocked) StartCoroutine(Travel(false));
        }

        void OnDisable()
        {
            if (!Aloft && !InTransit) return;
            StopAllCoroutines();
            if (Aloft && motor) Return();
            if (motor && (InTransit || motor.MovementLocked)) motor.SetMovementLocked(false);
            if (curtain) curtain.color = Color.clear;
            InTransit = false;
        }
    }
}
