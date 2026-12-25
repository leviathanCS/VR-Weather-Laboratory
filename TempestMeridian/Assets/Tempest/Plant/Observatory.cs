using UnityEngine;
using UnityEngine.UI;
using static Tempest.RainTrial;

namespace Tempest
{
    // Instruments are built in room coordinates. The relief is a scaled copy of
    // the same catchments used for the rain, snow, damage and power calculations.
    sealed class Observatory
    {
        const int Ink=0x0B1925,Slate=0x233D50,Metal=0x6C8797,Chrome=0xC4DACF,Copper=0xC67939,
            Teal=0x48F9E5, Blue=0x4DCBFF, Yellow=0xFFBB47,White=0xE2F8FF,Red=0xF54921;
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        static Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
        readonly Forge root;
        Transform aimCursor,goalArrow,alertIcon,steer,course,echo,guard,stopper,bridge,collar,ready,table,lamp,gear,coils,scan;
        readonly Transform[] wire=new Transform[10], icons=new Transform[6],patches=new Transform[6],drops=new Transform[6];
        readonly Text[] sites=new Text[6];
        Text readout,forecast,shift,network;
        float age,refresh;
        static Forge Room(Forge f,int zone,string name)
        {
            var m=f.Part(name,Origin(zone));if(Back(zone))m.Root.localRotation=Quaternion.Euler(0,180,0);
            return m;
        }
        public Observatory(Transform parent)
        {
            root=new Forge(Art.Node(parent,"Observatory",Vector3.zero));
            Radar(Room(root,5,"Tower relief"));
            Rack(Room(root,2,"Discharge interlocks"));
            var h=Room(root,0,"Coupling");
            var loop=h.Part("Bayonet sleeve",Base(Collar));collar=loop.Root;
            loop.Ring(Vector3.zero,Z,.124f,.015f,Yellow);
            for(int i=-1;i<=1;i+=2)
            {
                loop.Box(X*i*.14f,P(.057f,.069f,.066f),Yellow);
                loop.Box(X*i*.166f,P(.019f,.05f,.05f),Ink);
            }
            var lab=Room(root,1,"Transmission");
            var axle=lab.Part("Drive gear",P(1.34f,1.14f,-.11f));gear=axle.Root;
            axle.Ring(Vector3.zero,Z,.066f,.021f,Chrome);
            for(int i=0;i<12;i++)
            {
                Quaternion t=Quaternion.Euler(0,0,i*30);
                axle.Box(t*Y*.087f,P(.026f,.035f,.04f),Copper,false,t);
            }
            for(int i=0;i<=10;i++)lab.Box(P(1.26f,1.04f+i*.056f,-.119f),P(.044f,.01f,.019f),i%5==0?Yellow:White,true);
            shift=lab.Label("",P(1.35f,1.64f,-.167f),.048f,Yellow);
            var light=root.Part("Emergency torch",Vector3.zero);lamp=light.Root;
            light.Rod(-Z*.128f,Z*.056f,.032f,Ink);
            light.Rod(Z*.043f,Z*.118f,.052f,Yellow);
            light.Rod(Z*.113f,Z*.134f,.046f,White,true);
            for(int i=0;i<5;i++)light.Ring(-Z*(.035f+i*.018f),Z,.033f,.004f,Metal,false,12);
            root.Finish();
        }
        static Vector3 Project(Vector2 v)=>P(v.x*.169f,0,(v.y-10)*.071f);
        public Vector3 SitePoint(int site)=>table.TransformPoint(Project(Front.Sites[site])+Y*.055f);
        public int HitSector(Ray ray,Vector3 hand,bool tracked,out float distance)
        {
            distance=0;
            var plane=new Plane(table.up,table.TransformPoint(Y*.055f));
            bool seen=plane.Raycast(ray,out float d)&&d<4.2f;
            Vector3 p=table.InverseTransformPoint(hand);
            bool near=tracked&&p.y>-.025f&&p.y<.22f&&Mathf.Abs(p.x)<1.02f&&Mathf.Abs(p.z)<.7f;
            if(!near&&!seen)return -1;
            if(!near)p=table.InverseTransformPoint(ray.GetPoint(d));
            distance=near?.02f:d;
            p.y=0;float best=.226f*.226f;int result=-1;
            for(int i=0;i<6;i++)
            {
                float sq=(p-Project(Front.Sites[i])).sqrMagnitude;
                if(sq<best){result=i;best=sq;}
            }
            return result;
        }
        public void Point(int sector,RainTrial t)
        {
            aimCursor.gameObject.SetActive(sector>=0);
            if(sector>=0)aimCursor.localPosition=Project(Front.Sites[sector])+Y*.035f;
            bool danger=t.Crisis&&t.Respite<=0&&!t.Over;
            bool guide=!t.Book.HideHints&&!t.Down&&(t.Guided||t.LocalActive)&&t.Next==Wheel;
            goalArrow.gameObject.SetActive(guide);
            if(guide)
            {
                int goal=t.LocalActive?t.LocalTarget:t.GoalSite;
                goalArrow.localPosition=Project(Front.Sites[goal])+Y*.036f;
            }
            alertIcon.gameObject.SetActive(danger);
            if(danger)
            {
                alertIcon.localPosition=Project(Front.Sites[t.IncidentSite])+Y*.03f;
                alertIcon.localScale=Vector3.one*(1+.09f*Mathf.Sin(3.2f*age));
            }
        }
        void Radar(Forge f)
        {
            for(int i=-1;i<=1;i+=2)
            {
                f.Box(P(-.38f+i*.74f,.43f,.04f),P(.182f,.84f,.52f),Slate);
                f.Box(P(-.38f+i*.74f,.06f,.04f),P(.42f,.12f,.85f),Ink);
            }
            f.Box(P(-.38f,.76f,.05f),P(1.78f,.21f,.82f),Slate);
            var relief=f.Part("Catchments",P(-.38f,1.02f,-.046f));table=relief.Root;
            table.localRotation=Quaternion.Euler(-24,0,0);
            var cursor=relief.Part("Hand contact",Vector3.zero);aimCursor=cursor.Root;
            cursor.Ring(Vector3.zero,Y,.188f,.007f,White,true,36);
            var destination=relief.Part("Requested area",Vector3.zero);goalArrow=destination.Root;
            destination.Ring(Vector3.zero,Y,.204f,.011f,Teal,true,36);
            destination.Rod(Y*.215f,Y*.35f,.012f,Teal,true,10);
            for(int s=-1;s<=1;s+=2)destination.Rod(Y*.212f,Y*.279f+X*(s*.064f),.012f,Teal,true,10);
            var hazard=relief.Part("Storm warning",Vector3.zero);alertIcon=hazard.Root;
            hazard.Ring(Vector3.zero,Y,.216f,.008f,0xFF542E,true,30);
            hazard.Rod(Y*.237f,Y*.306f,.013f,0xFF663D,true,8);
            hazard.Ball(Y*.213f,Vector3.one*.027f,0xFF8255,true);
            relief.Box(-Y*.085f,P(2.1f,.14f,1.42f),Metal);
            relief.Box(-Y*.019f,P(2.02f,.034f,1.36f),Ink);
            for(int i=-10;i<=10;i++)relief.Box(X*i*.098f,P(.002f,.003f,1.3f),0x226171,true);
            for(int i=-7;i<=7;i++)relief.Box(Z*i*.092f,P(1.96f,.003f,.002f),0x226171,true);
            for(int i=-1;i<=1;i+=2)
                relief.Box(X*i*1.023f,P(.022f,.018f,1.366f),Teal,true);
            for(int i=0;i<6;i++)
            {
                var place=Project(Front.Sites[i]);
                var frame=relief.Part("Sector "+i,place);
                frame.Label((i+1).ToString(),P(-.135f,.04f,-.115f),.071f,White,Quaternion.Euler(55,0,0));
                frame.Rod(P(-.135f,0,-.115f),P(-.135f,.033f,-.115f),.009f,Teal,true,6);
                frame.Ring(Y*.018f,Y,.159f,.006f,0x33A4B5,true,24);
                for(int j=0;j<7;j++)
                {
                    Vector3 center=Quaternion.Euler(0,j*137,0)*X*(j*.019f);
                    float h=i==0?.021f:i==2?.155f-j*.015f:.035f+(j*13%9)*.01f;
                    if(i==2)frame.Ball(center,P(.099f,h*2,.128f),0x3E6573,true);
                    else if(i==1)
                    {
                        if(j<4)continue;
                        frame.Rod(center,center+Y*.114f,.006f,Metal,true,6);
                        for(int k=0;k<3;k++)frame.Rod(center+Y*.114f,center+Y*.114f+Quaternion.Euler(0,0,k*120+15)*Y*.049f,.006f,White,true,4);
                    }
                    else if(i!=5)
                    {
                        frame.Box(center+Y*h*.5f,P(.039f,h,.052f),i==0?0x44926E:0x256B84,true);
                        frame.Box(center+Y*h,P(.041f,.005f,.053f),i==0?0x90D5A5:0x58CAD4,true);
                    }
                    else frame.Ball(center,P(.125f,.019f,.073f),0x1078AD,true);
                }
                var mark=frame.Part("Destination",Y*.024f);icons[i]=mark.Root;
                mark.Ring(Vector3.zero,Y,.172f,.009f,Yellow,true,28);
                var puff=frame.Part("Cloud bank",Y*.167f);patches[i]=puff.Root;
                for(int j=-1;j<2;j++)puff.Ball(X*j*.065f+Y*(j==0?.023f:0),P(.15f,.063f,.087f),0x8ADAE9,true);
                var falling=frame.Part("Precipitation",Y*.085f);drops[i]=falling.Root;
                for(int j=-2;j<3;j++)falling.Rod(X*j*.029f,X*j*.029f+Y*.062f,.004f,Blue,true,4);
                float x=-1.24f+(i%3)*.65f;
                float y=2.06f-(i/3)*.19f;
                f.Box(P(x+.187f,y,.264f),P(.614f,.158f,.089f),Ink);
                sites[i]=f.Label("",P(x+.187f,y,.21f),.051f,White);
            }
            // Roads and the estuary follow the same scale as the six aim points.
            for(int j=-1;j<=1;j+=2)
            {
                relief.Box(P(j*.026f,.006f,-.044f),P(.005f,.006f,1.14f),0x2F8C99,true);
                for(int w=0;w<11;w++)
                {
                    float z=.51f-w*.096f;
                    if(z<-.34f)continue;
                    float h=.015f+(w*17%8)*.005f;
                    relief.Box(P(j*.096f,.007f+h*.5f,z),P(.058f,h,.052f),0x25566A,true);
                }
            }
            for(int i=-12;i<=12;i++)relief.Box(P(i*.078f,.006f,-.243f+Mathf.Sin(i*.53f)*.033f),P(.084f,.007f,.044f),0x176297,true);
            var fan=relief.Part("Radar sweep",P(0,.01f,0));scan=fan.Root;
            fan.Rod(Vector3.zero,X*.575f,.003f,0x52C6B8,true,5);
            fan.Ring(Vector3.zero,Y,.575f,.002f,0x326172,true,46);
            var live=relief.Part("Isobar",Y*.026f);echo=live.Root;
            live.Ring(Vector3.zero,Y,.21f,.005f,Teal,true,36);
            var arrow=live.Part("Course",Y*.226f);course=arrow.Root;
            arrow.Rod(-Z*.086f,Z*.108f,.008f,Yellow,true,6);
            for(int i=-1;i<=1;i+=2)arrow.Rod(Z*.108f,Z*.045f+X*i*.037f,.009f,Yellow,true,6);
            f.Box(P(-.382f,1.638f,.26f),P(1.962f,.175f,.1f),Slate);
            forecast=f.Label("",P(-.38f,1.64f,.199f),.065f,Teal);
            Vector3 p=Base(Wheel);
            f.Box(P(1.03f,.64f,.03f),P(.48f,1.26f,.5f),Slate);
            f.Box(P(1.03f,.07f,.03f),P(.74f,.14f,.78f),Ink);
            f.Rod(p+Z*.48f,p+Z*.13f,.256f,Metal);
            f.Rod(p+Z*.135f,p+Z*.059f,.361f,Ink);
            for(int i=0;i<=50;i++)
            {
                Quaternion q=Quaternion.Euler(0,0,130-i*5.2f);
                f.Box(p+q*Y*.328f+Z*.045f,P(i%10==0?.023f:.006f,i%10==0?.064f:.022f,.009f),i%10==0?Yellow:Metal,true,q);
            }
            var helm=f.Part("Wind helm",p);steer=helm.Root;
            helm.Ring(Vector3.zero,Z,.259f,.032f,Ink,false,44);
            helm.Ring(-Z*.027f,Z,.26f,.005f,Metal,false,44);
            helm.Rod(-Z*.046f,Z*.101f,.081f,Chrome);
            helm.Rod(-Z*.061f,-Z*.045f,.058f,Copper);
            for(int i=0;i<3;i++)
            {
                Quaternion q=Quaternion.Euler(0,0,120*i);
                helm.Box(q*Y*.161f,P(.060f,.208f,.028f),Metal,false,q);
            }
            helm.Box(Y*.26f,P(.061f,.076f,.076f),Yellow,true);
            f.Box(P(1.03f,1.88f,.08f),P(.82f,.35f,.2f),Slate);
            f.Box(P(1.03f,1.88f,-.028f),P(.77f,.31f,.032f),Ink);
            f.Label("SMĚR  VĚTRU",P(1.03f,1.961f,-.051f),.047f,Chrome);
            readout=f.Label("",P(1.03f,1.84f,-.052f),.079f,Yellow);
        }
        void Rack(Forge f)
        {
            var lid=f.Part("Guard",Base(Cover)+Y*.112f);guard=lid.Root;
            lid.Box(-Y*.112f,P(.247f,.217f,.055f),Yellow);
            for(int j=-1;j<=1;j++)lid.Box(P(.063f*j,-.11f,-.031f),P(.031f,.155f,.01f),Ink,false,Quaternion.Euler(0,0,28));
            lid.Rod(-X*.132f,X*.132f,.022f,Metal);
            f.Rod(Base(Safety)+Z*.19f,Base(Safety),.105f,Ink);
            var arm=f.Part("Safety",Base(Safety));ready=arm.Root;
            arm.Rod(Vector3.zero,-Z*.008f,.075f,Teal,true);
            f.Rod(P(-1.12f,0,0),P(-1.12f,1.41f,0),.076f,Slate);
            f.Box(P(-1.12f,1.2f,-.087f),P(.27f,.67f,.18f),Ink);
            f.Box(P(-1.12f,1.17f,-.18f),P(.052f,.47f,.016f),Metal);
            f.Label("STOP",P(-1.12f,1.478f,-.2f),.066f,0xFF825D);
            var bar=f.Part("Emergency shutoff",Base(StopBar));stopper=bar.Root;
            bar.Rod(-X*.127f,X*.127f,.052f,Red);
            for(int s=-1;s<2;s+=2)bar.Ring(X*s*.11f,X,.05f,.008f,White,true);
            var hardware=f.Part("Lightning generator",Vector3.zero);coils=hardware.Root;
            for(int j=0;j<2;j++)
            {
                var p=j==0?Base(Jumper):Target(Jumper);
                hardware.Rod(p+Z*.36f,p+Z*.067f,.083f,Ink);
                for(int i=0;i<6;i++)hardware.Ring(p+Z*(.084f+i*.033f),Z,.091f,.016f,Copper,false,18);
                hardware.Ring(p+Z*.051f,Z,.071f,.011f,Blue,true);
            }
            var connector=hardware.Part("Induction lead",Base(Jumper));bridge=connector.Root;
            connector.Rod(Z*.06f,-Z*.03f,.058f,Yellow);
            for(int i=0;i<wire.Length;i++)
            {
                var part=hardware.Part("Braided HT lead",Vector3.zero);
                part.Rod(Vector3.zero,Z,.015f,Ink,false,8);wire[i]=part.Root;
            }
            f.Rod(P(1.245f,0,-.08f),P(1.245f,1.09f,-.08f),.047f,Metal);
            f.Box(P(1.274f,1.01f,-.119f),P(.098f,.061f,.081f),Slate);
            network=f.Label("",P(.78f,1.626f,-.1f),.04f,Yellow);
        }
        public void Draw(RainTrial t,float dt,Transform eyes,Transform hand,bool mounted)
        {
            age+=dt;var a=t.Sky;
            coils.gameObject.SetActive(t.Upgrade(3));scan.localRotation=Quaternion.Euler(0,age*59,0);
            lamp.gameObject.SetActive(t.Torch);
            if(t.Torch)
            {
                var pose=hand?hand:eyes;
                lamp.SetPositionAndRotation(pose.TransformPoint(hand?Z*.067f:P(-.184f,-.13f,.42f)),pose.rotation);
                Vector3 p=lamp.position+lamp.forward*.84f;
                Shader.SetGlobalVector("_TempestLamp",new Vector4(p.x,p.y,p.z,1));
            }
            else Shader.SetGlobalVector("_TempestLamp",Vector4.zero);
            steer.localRotation=Quaternion.Euler(0,0,-a.Heading);
            echo.localPosition=Project(a.Center)+Y*.034f;
            course.localRotation=Quaternion.Euler(0,a.Heading,0);
            collar.gameObject.SetActive(t.Connected);
            collar.localRotation=Quaternion.Euler(0,0,-t.Lock*90);
            gear.localRotation*=Quaternion.Euler(0,0,t.Value[3]*dt*240);
            guard.localRotation=Quaternion.RotateTowards(guard.localRotation,Quaternion.Euler(t.Uncovered?143:0,0,0),dt*490);
            ready.gameObject.SetActive(!t.Armed||Mathf.Sin(age*2)>-.5f);
            stopper.localPosition=t.Local(StopBar);bridge.localPosition=t.Local(Jumper);
            Vector3 start=Base(Jumper),end=bridge.localPosition;
            for(int i=0;i<wire.Length;i++)
            {
                float v=(i+1f)/wire.Length;
                Vector3 p=Vector3.Lerp(Base(Jumper),end,v)+Mathf.Sin(v*Mathf.PI)*(Y*.103f-Z*.094f+X*.087f);
                var seg=wire[i];seg.localPosition=start;seg.localRotation=Quaternion.LookRotation(p-start);
                seg.localScale=P(1,1,(p-start).magnitude+.004f);start=p;
            }
            if(age<refresh)return; refresh=age+.15f;
            var sim=t.Sim;
            readout.text=t.Site(a.Target)+"   "+Mathf.RoundToInt(a.Heading)+"°";
            forecast.text=t.LocalActive&&!t.Down?t.Site(t.LocalTarget)+"   /   "+Civic.Goal(t.LocalNeed):t.Crisis&&!t.Over?t.Brief:t.Down?"ZÁLOŽNÍ NAPÁJENÍ":t.Upgrade(4)?"VÝHLED     /     "+Forecast.Dominant(t.PreviewMask)+"      •      "+Mathf.RoundToInt(sim.Water)+" l":
                Forecast.Cities[t.Job/4].ToUpperInvariant()+"     /     "+(sim.Applied?Forecast.Dominant(sim.ActiveMask):"Klid");
            for(int i=0;i<6;i++)
            {
                Vector2 v=Front.Sites[i];float r=a.RainAt(v.x,v.y),s=a.SnowAt(v.x,v.y);
                sites[i].text=(i+1)+"  "+t.Site(i)+"  "+a.Temperature(i)+"°"+(r>.33f?"  déšť":s>.3f?"  sníh":a.WindAt(v.x,v.y)>.62f?"  vítr":"");
                bool wanted=goalArrow.gameObject.activeSelf&&i==(t.LocalActive?t.LocalTarget:t.GoalSite);
                sites[i].color=Art.ColorOf(wanted?"53FFDE":a.Target==i?"FFC04B":"D0F6FF");
                icons[i].gameObject.SetActive(i==a.Target);
                float mass=Mathf.Max(s,r,sim.Clouds*a.Weight(v.x,v.y));
                patches[i].gameObject.SetActive(mass>.19f);
                patches[i].localScale=Vector3.one*mass;
                patches[i].localPosition=Y*(.189f+.014f*Mathf.Sin(age*3+i));
                drops[i].gameObject.SetActive(r+s>.25f);
                drops[i].localPosition=Y*(.126f-Mathf.Repeat(age*.22f,.067f));
            }
            shift.text="G "+Mathf.RoundToInt(t.Value[3]*10);
            network.text=t.Upgrade(3)?t.Coil?"CÍVKY  /  ON":"SPOJ CÍVKY":"";
        }
        public void Dispose()=>root.Dispose();
    }
}
