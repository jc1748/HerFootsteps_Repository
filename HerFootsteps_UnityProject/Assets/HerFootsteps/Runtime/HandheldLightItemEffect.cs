using UnityEngine;
namespace HerFootsteps
{
    [CreateAssetMenu(menuName="Her Footsteps/Handheld Light Effect")]
    public sealed class HandheldLightItemEffect : ItemUseEffect
    {
        [SerializeField] private HandheldLightKind kind;
        public override bool TryUse(GameObject owner)
        { var lights=owner.GetComponent<HandheldLights>();return lights!=null && lights.Use(kind); }
    }
}
