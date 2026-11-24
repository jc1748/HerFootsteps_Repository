using UnityEngine;
using UnityEngine.UI;

namespace HerFootsteps
{
    public sealed class FlashlightIndicator : MaskableGraphic
    {
        [SerializeField] private PlayerFlashlight flashlight;
        protected override void OnEnable() { base.OnEnable(); raycastTarget = false; }
        private void Update() => SetVerticesDirty();
        public static Color BatteryColor(float percent) => percent <= 0 ? new Color(.15f,.18f,.18f) :
            percent <= 25 ? new Color(.78f,.18f,.12f) : percent <= 50 ? new Color(.9f,.43f,.12f) :
            percent <= 75 ? new Color(.85f,.73f,.22f) : new Color(.35f,.72f,.46f);
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); if (flashlight == null) return;
            float fraction = flashlight.Battery / flashlight.Capacity;
            var tint = BatteryColor(fraction * 100);
            var outline=new Color(.65f,.72f,.69f,.95f);
            Quad(vh,.08f,.22f,.88f,.28f,outline); Quad(vh,.08f,.72f,.88f,.78f,outline);
            Quad(vh,.08f,.28f,.12f,.72f,outline); Quad(vh,.84f,.28f,.88f,.72f,outline);
            Quad(vh,.88f,.39f,.94f,.61f,outline);
            for(int i=0;i<4;i++)
            {
                float start=.16f+i*.16f;
                Quad(vh,start,.34f,start+.12f,.66f,new Color(.1f,.13f,.12f,.95f));
                float charge=Mathf.Clamp01(fraction*4-i);
                if(charge>0)Quad(vh,start,.34f,start+.12f*charge,.66f,tint);
            }
        }
        private void Quad(VertexHelper vh,float x0,float y0,float x1,float y1,Color tint)
        {
            var r=GetPixelAdjustedRect(); int n=vh.currentVertCount;
            vh.AddVert(new Vector3(r.xMin+x0*r.width,r.yMin+y0*r.height),tint,Vector2.zero);
            vh.AddVert(new Vector3(r.xMin+x0*r.width,r.yMin+y1*r.height),tint,Vector2.zero);
            vh.AddVert(new Vector3(r.xMin+x1*r.width,r.yMin+y1*r.height),tint,Vector2.zero);
            vh.AddVert(new Vector3(r.xMin+x1*r.width,r.yMin+y0*r.height),tint,Vector2.zero);
            vh.AddTriangle(n,n+1,n+2);vh.AddTriangle(n,n+2,n+3);
        }
    }
}
