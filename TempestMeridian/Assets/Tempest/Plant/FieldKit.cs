using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    // Physical signage and tactile installation guides are visible in both eyes.
    sealed class FieldKit
    {
        const int Ink=0x0C1920,Steel=0x384E56,Metal=0x85979C,Light=0xD6E4DF,
            Amber=0xFFB343,Gold=0xFFD692,Ice=0x5DD8FF,Coral=0xF47D43,Mint=0x69F2BC;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        readonly Forge root;
        readonly Transform[] ghost=new Transform[5],bands=new Transform[5];
        int previous=-1;
        Material glass;
        static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        public FieldKit(Transform parent)
        {
            root=new Forge(Art.Node(parent,"Facility utilities",Vector3.zero));
            // Engraved bands on stroke rails. Blue means low, amber high.
            for(int n=0;n<3;n++)
            {
                int id=n==0?Heat:n==1?Mist:Blower;
                float x=id==Heat?-1.254f:id==Mist?.566f:.966f;
                var panel=root.Part("Travel scale",Origin(1)+P(x,id==Mist?1.7f:id==Blower?1.04f:1.02f,-.22f));
                float length=Range(id);
                panel.Box(Y*length*.5f,P(.036f,Mathf.Abs(length)+.045f,.021f),Ink);
                for(int j=0;j<=10;j++)
                    panel.Box(P(0,length*j/10,-.014f),P(j%5==0?.04f:.022f,.009f,.01f),j<4?Ice:j<8?Mint:Coral,true);
                var track=panel.Part("Pointer",Vector3.zero,SurfaceId.None);bands[n]=track.Root;
                track.Box(-Z*.023f,P(.057f,.02f,.011f),Light,true);
            }
            for(int i=0;i<5;i++)
            {
                var outline=root.Part("Socket preview "+i,Vector3.zero,SurfaceId.None);
                ghost[i]=outline.Root;
                if(i==0||i==2)
                {
                    float r=i==0?.094f:.069f;
                    outline.Rod(Z*.063f,-Z*.04f,r,Ice);
                    outline.Ring(-Z*.041f,Z,r,.009f,Ice);
                }
                else if(i==1)
                {
                    outline.Rod(-Y*.102f,Y*.102f,.063f,Ice);
                    for(int s=-1;s<2;s+=2)outline.Rod(Y*(s*.079f),Y*(s*.111f),.082f,Ice);
                }
                else outline.Box(Vector3.zero,i==4?P(.34f,.286f,.121f):P(.17f,.203f,.102f),Ice);
            }
            root.Finish();
            glass=new Material(Resources.Load<Shader>("MountPreview"));
            foreach(var t in ghost)
            {
                t.GetComponentInChildren<MeshRenderer>().sharedMaterial=glass;
                t.gameObject.SetActive(false);
            }
        }
        public void Draw(RainTrial t,int held)
        {
            int shape=held switch {Hose=>0,Cartridge=>1,Lead=>2,Wire=>2,Spare=>3,Cool=>3,Cell=>3,Unit=>4,_=>-1};
            if(shape!=previous)
            {
                if(previous>=0)ghost[previous].gameObject.SetActive(false);
                if(shape>=0)ghost[shape].gameObject.SetActive(true);
                previous=shape;
            }
            if(shape>=0)
            {
                int z=Zone[held];ghost[shape].position=Origin(z)+Rotate(z,Target(held)-Z*.064f);
            }
            bands[0].localPosition=Y*(Range(Heat)*t.Value[0]);
            bands[1].localPosition=Y*(Range(Mist)*t.Value[2]);
            bands[2].localPosition=Y*(Range(Blower)*t.Value[3]);
        }
        public void Dispose(){root.Dispose();if(glass)Object.Destroy(glass);}
    }
}
