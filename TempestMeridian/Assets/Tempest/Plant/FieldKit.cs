using UnityEngine;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    // Physical signage, lift and tactile installation guides are visible in both eyes.
    sealed class FieldKit
    {
        const int Ink=0x0C1920,Steel=0x384E56,Metal=0x85979C,Light=0xD6E4DF,
            Amber=0xFFB343,Gold=0xFFD692,Ice=0x5DD8FF,Coral=0xF47D43,Mint=0x69F2BC;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        public static readonly Vector3 CallPoint=new Vector3(-1.734f,1.255f,-1.69f);
        readonly Forge root;
        readonly Transform[] doors=new Transform[2],ghost=new Transform[5],bands=new Transform[5];
        readonly Text status;
        float gate;
        int previous=-1;
        Material glass;
        static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        public FieldKit(Transform parent)
        {
            root=new Forge(Art.Node(parent,"Facility utilities",Vector3.zero));
            var lift=root.Part("Panorama lift",new Vector3(-2.51f,0,-1.45f));
            lift.Box(P(0,1.19f,.32f),P(1.69f,2.38f,.46f),Ink);
            lift.Box(P(0,2.34f,-.044f),P(1.87f,.239f,.27f),Steel);
            lift.Box(P(0,2.33f,-.19f),P(1.72f,.195f,.029f),Ink);
            lift.Label("VÝTAH    /    MĚSTO",P(0,2.346f,-.215f),.102f,Light);
            lift.Box(P(0,.026f,-.07f),P(1.75f,.039f,.46f),Metal);
            for(int i=0;i<2;i++)
            {
                int s=i==0?-1:1;
                lift.Box(P(s*.767f,1.11f,-.035f),P(.20f,2.22f,.219f),Metal);
                lift.Box(P(s*.677f,1.12f,-.156f),P(.047f,2.146f,.023f),Amber,true);
                var door=lift.Part("Elevator leaf",P(s*.331f,1.114f,0));doors[i]=door.Root;
                door.Box(Vector3.zero,P(.65f,2.167f,.079f),Steel);
                door.Box(-Z*.041f,P(.582f,2.053f,.023f),Metal);
                door.Box(P(0,.327f,-.06f),P(.403f,.718f,.034f),Ink);
                for(int j=0;j<7;j++)door.Box(P(0,.065f+j*.09f,-.085f),P(.385f,.02f,.026f),Steel);
                for(int j=0;j<4;j++)door.Box(P(0,-.726f+j*.063f,-.058f),P(.486f,.022f,.023f),Steel);
                door.Box(P(-s*.291f,0,-.071f),P(.03f,2.072f,.021f),Ink);
            }
            var p=CallPoint;
            root.Box(p+Z*.057f,P(.256f,.428f,.141f),Ink);
            root.Rod(p+Z*.014f,p-Z*.042f,.089f,Amber,true);
            root.Ring(p-Z*.04f,Z,.103f,.009f,Metal);
            for(int s=-1;s<2;s+=2)root.Rod(p+P(.044f*s,.021f,-.05f),p-P(0,.021f,.05f),.009f,Ink,true,6);
            status=root.Label("MĚSTO",p+P(0,.149f,-.048f),.042f,Gold);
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
                var track=panel.Part("Pointer",Vector3.zero);bands[n]=track.Root;
                track.Box(-Z*.023f,P(.057f,.02f,.011f),Light,true);
            }
            for(int i=0;i<5;i++)
            {
                var outline=root.Part("Socket preview "+i,Vector3.zero);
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
        public bool LiftHit(Ray ray,Vector3 hand,bool xr,out float distance)
        {
            distance=Vector3.Dot(CallPoint-ray.origin,ray.direction);
            return xr&&(hand-CallPoint).sqrMagnitude<.033f || distance>0&&distance<4.5f&&
                   (ray.GetPoint(distance)-CallPoint).sqrMagnitude<.031f;
        }
        public void Draw(RainTrial t,int held,float dt,bool nearLift,bool opening)
        {
            int shape=held switch {Hose=>0,Cartridge=>1,Lead=>2,Wire=>2,Jumper=>2,Spare=>3,Cool=>3,Cell=>3,Unit=>4,_=>-1};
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
            gate=Mathf.MoveTowards(gate,opening?1:0,dt*4.4f);
            for(int i=0;i<2;i++)doors[i].localPosition=P((i==0?-1:1)*(.331f+gate*.552f),1.114f,0);
            status.text=nearLift?"PŘIVOLAT":"MĚSTO";
        }
        public void Dispose(){root.Dispose();if(glass)Object.Destroy(glass);}
    }
}
