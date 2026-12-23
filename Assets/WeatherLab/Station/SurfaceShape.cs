using UnityEngine;
using UnityEngine.UI;

namespace WeatherLab.Station
{
    // Single rounded control with no downloaded UI sprite or texture atlas.
    internal sealed class SurfaceShape : Image
    {
        public float Radius;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r=rectTransform.rect;
            if(r.width<=0 || r.height<=0)return;
            float radius=Mathf.Min(Radius,Mathf.Min(r.width,r.height)*.5f);
            mesh.AddVert(r.center,color,Vector2.zero);
            int steps=radius>0?6:0;
            for(int corner=0;corner<4;corner++)
            {
                float x=corner==0 || corner==3?r.xMax-radius:r.xMin+radius;
                float y=corner<2?r.yMax-radius:r.yMin+radius;
                for(int i=0;i<=steps;i++)
                {
                    float a=(corner+i/6f)*Mathf.PI*.5f;
                    mesh.AddVert(new Vector2(x+radius*Mathf.Cos(a),y+radius*Mathf.Sin(a)),color,Vector2.zero);
                }
            }
            int count=mesh.currentVertCount-1;
            for(int i=1;i<=count;i++)mesh.AddTriangle(0,i%count+1,i);
        }
    }
}
