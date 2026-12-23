using UnityEngine;
using UnityEngine.UI;

namespace WeatherLab.Station
{
    // One retained mesh per instrument, independent of resolution and eye count.
    internal sealed class SignalPlot : MaskableGraphic
    {
        public float[] Samples;
        public StationWeather Model;
        public bool Compass;
        public int Head;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float w=rectTransform.rect.width,h=rectTransform.rect.height;
            void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color top,Color bottom)
            {
                int k=vh.currentVertCount;
                vh.AddVert(a,top,Vector2.zero); vh.AddVert(b,top,Vector2.zero);
                vh.AddVert(c,bottom,Vector2.zero); vh.AddVert(d,bottom,Vector2.zero);
                vh.AddTriangle(k,k+1,k+2); vh.AddTriangle(k,k+2,k+3);
            }
            void Line(Vector2 a,Vector2 b,float width,Color tint)
            {
                var off=Vector2.Perpendicular(b-a).normalized*(width*.5f);
                Quad(a-off,b-off,b+off,a+off,tint,tint);
            }
            Color grid=Geometry.C(0xd3ddd8),cyan=Geometry.C(0x08655e),blue=Geometry.C(0xca8421);
            Vector2 Dir(float angle)=>new(Mathf.Sin(angle),Mathf.Cos(angle));
            if(Compass)
            {
                var origin=new Vector2(w*.5f,-h*.5f);
                float r=Mathf.Min(w,h)*.47f;
                for(int k=0;k<96;k++)
                {
                    float a=k*Mathf.PI/48,b=(k+1)*Mathf.PI/48;
                    for(int j=1;j<=4;j++)Line(origin+Dir(a)*r*j/4,origin+Dir(b)*r*j/4,1.5f,grid);
                    Line(origin+Dir(a)*r,origin+Dir(a)*r*(k%6==0?.89f:.96f),2,k%6==0?cyan:blue);
                    float pulse=Model.Wind*(.04f*Mathf.Sin(6*a+Time.time*3)+.12f);
                    Line(origin+Dir(a)*r*.52f,origin+Dir(a)*r*(.53f+pulse),2,blue);
                }
                float wind=Model.Bearing*Mathf.Deg2Rad;
                Vector2 arrow=Dir(wind),right=Vector2.Perpendicular(arrow);
                Quad(origin+arrow*.8f*r,origin+right*.135f*r,origin-arrow*.29f*r,origin-right*.135f*r,cyan,blue);
                return;
            }
            if(Samples==null)return;
            for(int i=0;i<=6;i++) Line(new Vector2(w*i/6,0),new Vector2(w*i/6,-h),1,grid);
            for(int i=0;i<=4;i++) Line(new Vector2(0,-h*i/4),new Vector2(w,-h*i/4),1,grid);
            Vector2 Point(int k)=>new(w*k/(Samples.Length-1),-h+4+Samples[(Head+k)%Samples.Length]*(h-8));
            for(int k=1;k<Samples.Length;k++)
            {
                var a=Point(k-1); var b=Point(k);
                Quad(a,b,new Vector2(b.x,-h),new Vector2(a.x,-h),new Color(.14f,.76f,1,.33f),new Color(.07f,.4f,.9f,.015f));
                Line(a,b,3,cyan);
            }
            var tip=Point(Samples.Length-1);
            Line(tip-Vector2.up*4,tip+Vector2.up*4,8,Color.white);
        }
    }
}
