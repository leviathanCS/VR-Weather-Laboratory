using UnityEngine;
using static WeatherLab.Station.Geometry;
using static WeatherLab.Station.StationRoom;

namespace WeatherLab.Station
{
    internal sealed class InstrumentPanel
    {
        readonly StationRoom room;
        readonly Material mat;
        readonly StationWeather weather;
        Transform level;
        TextMesh tankText;
        const int Ink=0x08192b,Aqua=0x72efff;
        public Collider Tank { get; private set; }
        public BoxCollider Screen { get; }
        public Transform Face { get; }
        public const float Width=1.72f;
        public const float Height=Width*9/16;
        public InstrumentPanel(Transform root,StationRoom architecture,Material material,StationWeather state)
        {
            room=architecture; mat=material; weather=state;
            BuildTank(root);
            Face=Group(root.parent,"AURORA   /   07",V(0,1.39f,-.41f),Q(17,0,0)).transform;
            var frame=new Geometry();
            frame.Box(0,0,.052f,Width+.106f,Height+.116f,.083f,0x35485d,Metal);
            frame.Box(0,0,.019f,Width+.086f,Height+.09f,.033f,0x060e19,Metal);
            frame.Box(0,0,.005f,Width+.008f,Height+.008f,.009f,0x06121d);
            for(int i=-1;i<=1;i+=2)
            {
                frame.Box(i*.892f,0,-.002f,.004f,.33f,.006f,0x52d7ff,Emissive);
                for(int j=0;j<12;j++)frame.Box(i*(.53f+.023f*j),-.512f,0,.012f,.004f,.006f,0x547285,Metal);
            }
            frame.Finish(Face,mat,"Anodizovaný rám");
            Screen=Face.gameObject.AddComponent<BoxCollider>();
            Screen.center=V(0,0,.047f);
            Screen.size=V(Width+.09f,Height+.1f,.094f);
            var pedestal=new Geometry();
            pedestal.Box(0,.068f,-.17f,1.56f,.136f,.95f,Dark,Metal);
            pedestal.Box(0,.135f,-.17f,1.34f,.018f,.82f,Mint,Emissive);
            pedestal.Box(0,.54f,-.17f,1.29f,.8f,.78f,Trim,Metal);
            for(int k=0;k<34;k++) pedestal.Box(-.595f+k*.036f,.548f,-.573f,.015f,.64f,.05f,Dark);
            pedestal.Box(0,.81f,-.599f,.84f,.012f,.01f,Mint,Emissive);
            pedestal.Box(0,1.1f,-.16f,.48f,.64f,.23f,Silver,Metal);
            var stand=pedestal.Finish(root.parent,mat,"Stojan tabletu").gameObject.AddComponent<BoxCollider>();
            stand.center=V(0,.49f,-.17f);stand.size=V(1.48f,.98f,.95f);
            Refresh();
        }

        void BuildTank(Transform root)
        {
            var body=Group(root,"Generátor srážek",V(2.15f,.90f,1.10f)).transform;
            var shell=new Geometry();
            shell.Box(0,.271f,0,.49f,.542f,.38f,Trim,Metal);
            shell.Box(0,.28f,-.2f,.45f,.48f,.036f,Ink);
            shell.Box(0,.55f,0,.46f,.038f,.36f,White);
            shell.Rod(V(0,.56f,0),V(0,.61f,0),.099f,Orange,Metal,24);
            for(int i=0;i<8;i++) shell.Box(.137f,.149f+i*.034f,-.222f,.057f,.007f,.006f,White);
            shell.Finish(body,mat,"Nádrž");
            room.Label(body,"VODA",V(0,.451f,-.225f),.065f,White);
            tankText=room.Label(body,"100 %",V(0,.083f,-.225f),.068f,Aqua);
            level=Group(body,"Hladina",V(-.04f,.144f,-.225f)).transform;
            var fill=new Geometry();
            fill.Box(0,.125f,0,.23f,.25f,.008f,0x59d5ec,Emissive);
            fill.Finish(level,mat,"Voda");
            var hit=body.gameObject.AddComponent<BoxCollider>();
            hit.center=V(0,.3f,0);
            hit.size=V(.5f,.6f,.46f);
            Tank=hit;
        }


        public void Refresh()
        {
            level.localScale=V(1,Mathf.Max(.001f,weather.Water),1);
            tankText.text=weather.UseTank?$"{Mathf.CeilToInt(weather.Water*100)} %":"MAX";
            tankText.color=C(weather.Empty?Orange:Aqua);
        }
    }
}
