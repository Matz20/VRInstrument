using UnityEngine;
using UnityEngine.UI;

namespace VRInstrument
{
    // Vector controller guide: stays crisp in the headset without texture assets.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ControllerDiagram : MaskableGraphic
    {
        public bool left;
        public Color accent = Color.cyan;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float side = left ? -1 : 1;
            void Disc(Vector2 c, float rx, float ry, Color tint)
            {
                int start = vh.currentVertCount;
                vh.AddVert(c, tint, Vector2.zero);
                for (int i = 0; i <= 48; i++)
                {
                    float a = i * Mathf.PI * 2 / 48;
                    vh.AddVert(c + new Vector2(Mathf.Cos(a)*rx, Mathf.Sin(a)*ry), tint, Vector2.zero);
                    if (i > 0) vh.AddTriangle(start, start+i, start+i+1);
                }
            }
            void Line(Vector2 a, Vector2 b, float width, Color tint)
            {
                var d = (b-a).normalized; var n = new Vector2(-d.y,d.x)*width/2;
                int start=vh.currentVertCount;
                vh.AddVert(a+n,tint,Vector2.zero); vh.AddVert(b+n,tint,Vector2.zero);
                vh.AddVert(b-n,tint,Vector2.zero); vh.AddVert(a-n,tint,Vector2.zero);
                vh.AddTriangle(start,start+1,start+2); vh.AddTriangle(start,start+2,start+3);
            }
            Color shell = new Color(.82f,.86f,.9f), face = new Color(.15f,.20f,.27f);
            Disc(new Vector2(0,48),88,73,shell);
            Disc(new Vector2(0,48),78,63,new Color(.025f,.055f,.095f));
            Disc(new Vector2(0,-48),40,78,shell);
            Disc(new Vector2(0,28),73,59,shell);
            Disc(new Vector2(0,28),65,51,face);
            Disc(new Vector2(-side*35,49),20,20,accent);
            Disc(new Vector2(-side*35,49),13,13,face);
            Disc(new Vector2(side*35,12),15,15,accent);
            Disc(new Vector2(side*52,47),15,15,accent);
            Line(new Vector2(side*35,12),new Vector2(side*122,-8),2,accent);
            Line(new Vector2(side*52,47),new Vector2(side*122,47),2,accent);
            Line(new Vector2(side*60,86),new Vector2(side*122,104),2,accent);
            Line(new Vector2(-side*35,49),new Vector2(-side*122,66),2,accent);
            Line(new Vector2(-side*37,-47),new Vector2(-side*122,-76),2,accent);
            Line(new Vector2(-side*37,-35),new Vector2(-side*37,-62),8,accent);
            Line(new Vector2(side*45,83),new Vector2(side*65,87),8,accent);
        }
    }
}
