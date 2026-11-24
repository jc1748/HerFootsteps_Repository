using UnityEngine;
using UnityEngine.UI;
namespace HerFootsteps
{
    public sealed class SurvivalInteractionHud : MonoBehaviour
    {
        [SerializeField] private ToolboxInteractable[] toolboxes;
        [SerializeField] private PlayerBreath breath;
        [SerializeField] private PlayerHiding hiding;
        [SerializeField] private Text label;
        [SerializeField] private Image track, marker, target;
        private void Update()
        {
            ToolboxInteractable searching=null;
            if(toolboxes!=null)foreach(var box in toolboxes)if(box!=null && box.Searching){searching=box;break;}
            bool visible=searching!=null || (hiding!=null && hiding.IsHidden);
            label.enabled=track.enabled=marker.enabled=target.enabled=visible;
            if(!visible)return;
            float progress;
            if(searching!=null)
            {
                progress=searching.Progress; label.text="TOOLBOX  ·  Tap E in the highlighted window";
                Place(target.rectTransform,searching.WindowStart,searching.WindowWidth);
                target.color=new Color(.3f,.72f,.48f,.8f);
            }
            else
            {
                progress=breath.Breath/breath.Capacity;
                label.text=breath.IsForcedRecovery?"Recovering  ·  Release Ctrl":breath.ReleaseCue?"Breathe out gently  ·  Release Ctrl now":breath.IsHoldingBreath?"Hold steady…  ·  Watch for the release cue":"Hold Left Ctrl to quiet your breathing";
                target.enabled=breath.ReleaseCue;Place(target.rectTransform,0,1);
                target.color=new Color(.8f,.6f,.25f,.45f);
            }
            marker.color=breath!=null && searching==null && breath.ReleaseCue?new Color(1,.7f,.25f):Color.white;
            Place(marker.rectTransform,Mathf.Clamp01(progress)*.98f,.02f);
        }
        private static void Place(RectTransform rect,float start,float width)
        {rect.anchorMin=new Vector2(start,0);rect.anchorMax=new Vector2(Mathf.Min(1,start+width),1);rect.offsetMin=rect.offsetMax=Vector2.zero;}
    }
}
