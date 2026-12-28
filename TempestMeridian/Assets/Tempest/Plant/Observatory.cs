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
        Transform aimCursor,goalArrow,course,echo,guard,stopper,bridge,collar,ready,armedLight,table,lamp,gear,coils,scan;
        readonly Transform[] wire=new Transform[14], icons=new Transform[6],patches=new Transform[6],drops=new Transform[6];
        readonly Text[] sites=new Text[6],tags=new Text[6];
        int hover=-1,labelsFor=-1;
        readonly int[] displayedDegrees=new int[6];
        static readonly Color NextLamp=Art.ColorOf("FFBB47"),OffInk=Art.ColorOf("82929E"),HoverInk=Art.ColorOf("FFFFFF"),
            GuideInk=Art.ColorOf("53FFDE"),SelectedInk=Art.ColorOf("FFC04B"),DefaultInk=Art.ColorOf("C2E8EF");
        Transform reachBrackets,temperatureRail,distanceArrow,touchArrow,forecastPanel;
        readonly Transform[] captionMounts=new Transform[6];
        Transform[] landmarks;
        public bool CloseRadar {get;private set;}
        public bool MapPrompt;
        bool readingTablet;
        float radarOffset;
        public void TabletClearance(bool reading)
        {
            if(readingTablet==reading)return;
            readingTablet=reading;
            if(CloseRadar)SetRadarReach(true,radarOffset);
        }
        Text forecast,shift,network;
        (int sector,int city,int highlight,bool aimed,bool guide,bool down) lastAim;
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
            var loop=h.Part("Bayonet sleeve",Base(Collar),Collar);collar=loop.Root;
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
            // Once worn, the smaller light is part of the wrist proxy. Do
            // not register it as an obstacle for its own hand a frame later.
            var light=root.Part("Emergency torch",Vector3.zero,SurfaceId.None);lamp=light.Root;
            light.Rod(-Z*.128f,Z*.056f,.032f,Ink);
            light.Rod(Z*.043f,Z*.118f,.052f,Yellow);
            light.Rod(Z*.113f,Z*.134f,.046f,White,true);
            for(int i=0;i<5;i++)light.Ring(-Z*(.035f+i*.018f),Z,.033f,.004f,Metal,false,12);
            root.Finish();
        }
        // Keep the geography schematic so the two harbourside locations
        // never compete for the same fingertip. Both labels and models share
        // these anchors. The moving isobar follows the same local projection.
        static readonly Vector3[] Pins={
            P(-.36f,0,-.394f),P(-.736f,0,.052f),P(-.594f,0,.481f),
            P(.028f,0,.32f),P(.674f,0,.123f),P(.374f,0,-.394f)};
        static readonly Vector3 CaptionOffset=P(0,.062f,-.187f);
        readonly Vector3[] captionFaces=new Vector3[6];
        void FitCaption(int site)
        {
            // Aim each row at the operator instead of projecting lower
            // labels almost edge-on when the panel stands upright.
            float pitch=CloseRadar?Mathf.Lerp(111,77,Mathf.InverseLerp(-.394f,.481f,Pins[site].z)):63;
            var tilt=Quaternion.Euler(pitch,0,0);
            captionMounts[site].localRotation=tilt;
            captionFaces[site]=CaptionOffset-tilt*Z*.019f;
        }

        // Reconfigure under the existing blink fade. Never animate a surface
        // under a player's hand or change the scale of their tracking space.
        public void SetRadarReach(bool close,float offset=0)
        {
            CloseRadar=close;refresh=0;
            radarOffset=Mathf.Clamp(offset,-.60f,.25f);
            offset=radarOffset;
            // Keep the touch layout and the selected destination. The arms
            // slide back together to free the tablet's entire working volume.
            float park=readingTablet?.472f:0;
            table.localPosition=close?P(0,1.39f+offset,-.775f+park):Base(RadarTarget);
            table.localScale=close?Vector3.one*.416f:Vector3.one;
            table.localRotation=Quaternion.Euler(close?-68:-24,0,0);
            reachBrackets.gameObject.SetActive(close);
            // The telescoping base stays bolted to the desk, even with
            // the maximum height correction. Its reach ends at the rear plate.
            reachBrackets.localPosition=Y*offset+Z*park;
            temperatureRail.localPosition=close?Y*(.534f+offset):Vector3.zero;
            if(forecastPanel)
            {
                forecastPanel.localPosition=close?P(0,1.71f+offset,-.655f+park):P(0,1.638f,.26f);
                forecastPanel.localScale=Vector3.one*(close?.418f:1f);
                forecastPanel.localRotation=close?Quaternion.Euler(-10,0,0):Quaternion.identity;
                for(int i=0;i<captionMounts.Length;i++)FitCaption(i);
            }
            distanceArrow.gameObject.SetActive(!close);
            touchArrow.gameObject.SetActive(close);
        }
        static Vector3 Project(Vector2 v)
        {
            // Interpolate offsets, not positions, to preserve local drift.
            Vector3 offset=Vector3.zero;
            float total=0;
            for(int i=0;i<Pins.Length;i++)
            {
                var delta=v-Front.Sites[i];
                float weight=1/(delta.sqrMagnitude+.001f);
                weight*=weight;
                offset+=(Pins[i]+P(delta.x*.17f,0,delta.y*.073f))*weight;
                total+=weight;
            }
            return offset/total;
        }
        public Vector3 SitePoint(int site)=>table.TransformPoint(Pins[site]+Y*.055f);
        public Vector3 LabelPoint(int site)=>table.TransformPoint(Pins[site]+captionFaces[site]);
        public Vector3 BoardPoint(int site)=>sites[site].transform.position;
        public Vector3 SurfaceNormal=>table.up;
        int OnRelief(Vector3 p,bool fingertip=false)
        {
            float best=1;
            int result=-1;
            for(int i=0;i<Pins.Length;i++)
            {
                Vector3 v=p-Pins[i];
                float radius=fingertip?.225f:.19f;
                float circle=(v.x*v.x+v.z*v.z)/(radius*radius);
                float caption=Mathf.Max(Mathf.Abs(v.x)/(fingertip?.267f:.237f),
                    Mathf.Abs(v.z-captionFaces[i].z)/(fingertip?.106f:.074f));
                float score=Mathf.Min(circle,caption);
                if(score<best){best=score;result=i;}
            }
            return result;
        }
        public int FingerSite(Vector3 finger,out float height)
        {
            Vector3 p=table.InverseTransformPoint(finger);
            height=p.y;
            return height>=(CloseRadar?-.085f:-.045f) && height<=(CloseRadar?.24f:.19f)?OnRelief(p,true):-1;
        }
        // A short, bounded correction to the centre of the physical target.
        // Never pull an index from one sector to another across the gap.
        public Vector3 RadarAssist(Vector3 tip,int site,out float clearance)
        {
            Vector3 local=table.InverseTransformPoint(tip)-Pins[site];
            bool tag=Mathf.Abs(local.z-captionFaces[site].z)<.106f;
            Vector3 offset=tag?local-captionFaces[site]:local-Y*.022f;
            clearance=offset.y*table.lossyScale.y;
            offset.y=0;
            if(tag)
            {
                offset.x-=Mathf.Clamp(offset.x,-.195f,.195f);
                offset.z-=Mathf.Clamp(offset.z,-.028f,.028f);
            }
            else offset-=Vector3.ClampMagnitude(offset,.135f);
            Vector3 lateral=Vector3.ClampMagnitude(table.TransformVector(offset),.024f);
            float strength=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.075f,.025f,clearance));
            float depth=Mathf.Min(.015f,Mathf.Max(0,clearance));
            return -(lateral+table.up*depth)*strength;
        }
        public int HitSector(Ray ray,Vector3 hand,bool tracked,out float distance)
        {
            distance=.02f;
            if(tracked)
            {
                int direct=FingerSite(hand,out _);
                if(direct>=0)return direct;
            }
            var plane=new Plane(table.up,table.TransformPoint(Y*.055f));
            if(Vector3.Dot(ray.direction,table.up)<-.02f && plane.Raycast(ray,out float d)&&d<4.2f)
            {
                int index=OnRelief(table.InverseTransformPoint(ray.GetPoint(d)));
                if(index>=0){distance=d;return index;}
            }
            // The six vertical temperature panels are also valid seated targets.
            var board=sites[0].transform;
            var upright=new Plane(board.forward,board.position);
            if(!upright.Raycast(ray,out float depth)||depth>4.2f)return -1;
            Vector3 hit=ray.GetPoint(depth);
            for(int i=0;i<sites.Length;i++)
            {
                Vector3 v=hit-BoardPoint(i);
                if(Mathf.Abs(v.x)<.31f && Mathf.Abs(v.y)<.085f){distance=depth;return i;}
            }
            return -1;
        }
        static bool ShowGoal(RainTrial t)=>!t.Down &&
            (t.RadarLesson || t.Assisted && !t.Book.HideHints && t.Next==RadarTarget);
        public void Point(int sector,RainTrial t)
        {
            hover=sector;
            aimCursor.gameObject.SetActive(sector>=0);
            if(sector>=0)aimCursor.localPosition=Pins[sector]+Y*.04f;
            bool guide=ShowGoal(t);
            goalArrow.gameObject.SetActive(guide);
            if(guide)goalArrow.localPosition=Pins[t.GoalSite]+Y*.036f;
        }
        // A solid, outlined pointer stays legible against both the grid and
        // illuminated buildings, including when viewed from the side in VR.
        static void Pointer(Forge f,Vector3 tip,Vector3 direction,Vector3 side,float size,int colour)
        {
            Vector3 At(float x,float back)=>tip+(side*x-direction*back)*size;
            Vector3 depth=Vector3.Cross(side,direction)*(.010f*size);
            Vector3[] edge={tip,At(-.104f,.142f),At(0,.108f),At(.104f,.142f)};
            Vector3[] face={At(0,.018f),At(-.078f,.122f),At(0,.096f),At(.078f,.122f)};
            for(int i=0;i<4;i++)
            {
                int j=(i+1)%4;
                f.Quad(edge[i]-depth,edge[j]-depth,edge[j]+depth,edge[i]+depth,Ink,true);
                f.Quad(edge[i]+depth,edge[j]+depth,face[j]+depth,face[i]+depth,Ink,true);
                f.Quad(edge[j]-depth,edge[i]-depth,face[i]-depth,face[j]-depth,Ink,true);
            }
            f.Quad(face[0]+depth,face[1]+depth,face[2]+depth,face[3]+depth,colour,true);
            f.Quad(face[0]-depth,face[3]-depth,face[2]-depth,face[1]-depth,colour,true);
        }
        void Radar(Forge f)
        {
            for(int i=-1;i<=1;i+=2)
            {
                f.Box(P(i*.74f,.43f,.04f),P(.182f,.84f,.52f),Slate);
                f.Box(P(i*.74f,.06f,.04f),P(.42f,.12f,.85f),Ink);
            }
            f.Box(P(0,.76f,.05f),P(1.78f,.21f,.82f),Slate);
            var arms=f.Part("Articulated radar supports",Vector3.zero);reachBrackets=arms.Root;
            foreach(float x in new[]{-.305f,.305f})
            {
                f.Box(P(x,.481f,.02f),P(.126f,.57f,.592f),Slate);
                f.Rod(P(x,.415f,-.22f),P(x,.809f,-.22f),.051f,Slate,false,12);
                arms.Rod(P(x,.602f,-.22f),P(x,1.116f,-.22f),.048f,Metal,false,12);
                arms.Rod(P(x,1.116f,-.22f),P(x,1.328f,-.707f),.043f,Slate,false,12);
                arms.Rod(P(x-.065f,1.116f,-.22f),P(x+.065f,1.116f,-.22f),.062f,Copper,false,12);
            }
            var relief=f.Part("Catchments",Vector3.zero,SurfaceId.Radar);table=relief.Root;
            var rail=f.Part("Thermometer rail",Vector3.zero);temperatureRail=rail.Root;
            var cursor=relief.Part("Hand contact",Vector3.zero,SurfaceId.None);aimCursor=cursor.Root;
            cursor.Ring(Vector3.zero,Y,.188f,.007f,White,true,36);
            var destination=relief.Part("Requested area",Vector3.zero,SurfaceId.None);goalArrow=destination.Root;
            destination.Ring(Vector3.zero,Y,.204f,.011f,Teal,true,36);
            // In the near-upright pose the tall pointer would be seen edge-on.
            // Use a chevron on the upper edge of the destination ring instead.
            var upright=destination.Part("Sight",Vector3.zero);distanceArrow=upright.Root;
            var flat=destination.Part("Touch sight",Vector3.zero);touchArrow=flat.Root;
            Pointer(upright,Y*.231f,-Y,X,1,Teal);
            Pointer(flat,Z*.15f+Y*.037f,-Z,X,.71f,Teal);
            SetRadarReach(false);
            relief.Box(-Y*.085f,P(2.1f,.14f,1.42f),Metal);
            relief.Box(-Y*.019f,P(2.02f,.034f,1.36f),Ink);
            // The hairline grid is printed on one raised glass sheet, so a
            // fingertip crossing a line never catches on a new edge.
            relief.Pane(P(0,0,0),P(1.964f,.003f,1.3f));
            var grid=relief.Part("Engraved grid",Vector3.zero,SurfaceId.None);
            for(int i=-10;i<=10;i++)grid.Box(X*i*.098f,P(.002f,.003f,1.3f),0x226171,true);
            for(int i=-7;i<=7;i++)grid.Box(Z*i*.092f,P(1.96f,.003f,.002f),0x226171,true);
            for(int i=-1;i<=1;i+=2)
                relief.Box(X*i*1.023f,P(.022f,.018f,1.366f),Teal,true);
            for(int i=0;i<6;i++)
            {
                var place=Pins[i];
                var frame=relief.Part("Sector "+i,place,SurfaceId.Radar+i);
                var caption=frame.Part("Nameplate",CaptionOffset);
                captionMounts[i]=caption.Root;
                FitCaption(i);
                caption.Box(Vector3.zero,P(.464f,.101f,.031f),Ink);
                caption.Box(P(0,-.047f,-.016f),P(.425f,.005f,.005f),0x33899D,true);
                tags[i]=caption.Label("",-Z*.019f,.072f,White);
                // A shallow solid base makes the empty space between slender
                // landmarks (for example the turbines) a real touch target too.
                frame.Rod(Y*.001f,Y*.0155f,.154f,Slate,false,28);
                frame.Ring(Y*.018f,Y,.159f,.006f,0x33A4B5,true,24);
                var mark=frame.Part("Destination",Y*.024f,SurfaceId.None);icons[i]=mark.Root;
                mark.Ring(Vector3.zero,Y,.172f,.009f,Yellow,true,28);
                var puff=frame.Part("Cloud bank",Y*.167f,SurfaceId.None);patches[i]=puff.Root;
                for(int j=-1;j<2;j++)puff.Ball(X*j*.065f+Y*(j==0?.023f:0),P(.15f,.063f,.087f),0x8ADAE9,true);
                var falling=frame.Part("Precipitation",Y*.085f,SurfaceId.None);drops[i]=falling.Root;
                for(int j=-2;j<3;j++)falling.Rod(X*j*.029f,X*j*.029f+Y*.062f,.004f,Blue,true,4);
                float x=(i%3-1)*.671f;
                float y=2.06f-(i/3)*.19f;
                rail.Box(P(x,y,.264f),P(.642f,.165f,.089f),Ink);
                sites[i]=rail.Label("",P(x,y,.21f),.055f,White);
            }
            landmarks=RadarModels.Build(relief,Pins);
            // Roads and the estuary follow the same scale as the six aim points.
            // Keep the decorative blocks on the boulevard clear of the
            // central site's rings, especially when looking across the table.
            float centralZ=Pins[3].z;
            for(int j=-1;j<=1;j+=2)
            {
                relief.Box(P(j*.026f,.006f,-.044f),P(.005f,.006f,1.14f),0x2F8C99,true);
                for(int w=0;w<11;w++)
                {
                    float z=.51f-w*.096f;
                    if(z<-.34f||Mathf.Abs(z-centralZ)<.23f)continue;
                    float h=.015f+(w*17%8)*.005f;
                    relief.Box(P(j*.096f,.007f+h*.5f,z),P(.058f,h,.052f),0x25566A,true);
                }
            }
            for(int i=-12;i<=12;i++)relief.Box(P(i*.078f,.006f,-.243f+Mathf.Sin(i*.53f)*.033f),P(.084f,.007f,.044f),0x176297,true);
            var fan=relief.Part("Radar sweep",P(0,.01f,0),SurfaceId.None);scan=fan.Root;
            fan.Rod(Vector3.zero,X*.575f,.003f,0x52C6B8,true,5);
            fan.Ring(Vector3.zero,Y,.575f,.002f,0x326172,true,46);
            var live=relief.Part("Isobar",Y*.026f,SurfaceId.None);echo=live.Root;
            live.Ring(Vector3.zero,Y,.21f,.005f,Teal,true,36);
            // The heading belongs to the moving weather front. Attach its
            // compass needle to the rim instead of floating above the target.
            var arrow=live.Part("Course",Y*.021f);course=arrow.Root;
            Pointer(arrow,Z*.261f,Z,-X,.68f,Yellow);
            var panel=f.Part("Radar destination",P(0,1.638f,.26f));forecastPanel=panel.Root;
            panel.Box(Vector3.zero,P(2.015f,.175f,.1f),Slate);
            panel.Box(-Z*.052f,P(1.98f,.152f,.01f),Ink);
            forecast=panel.Label("",-Z*.061f,.069f,Teal);
        }
        void Rack(Forge f)
        {
            var lid=f.Part("Guard",Base(Cover)+Y*.112f);guard=lid.Root;
            lid.Box(-Y*.112f,P(.247f,.217f,.055f),Yellow);
            for(int j=-1;j<=1;j++)lid.Box(P(.063f*j,-.11f,-.031f),P(.031f,.155f,.01f),Ink,false,Quaternion.Euler(0,0,28));
            lid.Rod(-X*.132f,X*.132f,.022f,Metal);
            for(int s=-1;s<2;s+=2)lid.Rod(P(s*.091f,-.175f,-.016f),P(s*.091f,-.175f,-.082f),.012f,Metal,false,8);
            var handle=lid.Part("Safety grip",Vector3.zero,Cover);
            handle.Rod(P(-.1f,-.175f,-.082f),P(.1f,-.175f,-.082f),.019f,Ink,false,14);
            handle.Rod(P(-.069f,-.175f,-.082f),P(.069f,-.175f,-.082f),.020f,Yellow,false,14);
            // Recess the socket so the cap clears both the lid and the housing
            // for the full travel of the latching pushbutton.
            Vector3 socket=Base(Safety);
            f.Rod(socket+Z*.19f,socket+Z*.019f,.105f,Ink);
            f.Ring(socket+Z*.009f,Z,.092f,.011f,Metal,false,28);
            var arm=f.Part("Safety",socket,Safety);ready=arm.Root;
            arm.Rod(Z*.023f,-Z*.003f,.076f,Ink,false,28);
            arm.Rod(-Z*.003f,-Z*.005f,.071f,Chrome,false,28);
            arm.Rod(-Z*.005f,-Z*.007f,.063f,Teal,true,28);
            arm.Rod(-Z*.007f,-Z*.008f,.049f,Slate,false,28);
            // A check mark also confirms the latch without relying on colour.
            var lit=arm.Part("Armed",Vector3.zero);armedLight=lit.Root;
            lit.Rod(-Z*.006f,-Z*.010f,.064f,0x52FC96,true,28);
            Vector3 top=P(-.010f,-.010f,-.011f),bottom=P(-.010f,-.031f,-.011f);
            lit.Quad(P(-.029f,.011f,-.011f),top,bottom,P(-.040f,0,-.011f),Ink);
            lit.Quad(top,P(.028f,.028f,-.011f),P(.039f,.018f,-.011f),bottom,Ink);
            armedLight.gameObject.SetActive(false);
            f.Rod(P(-1.12f,0,0),P(-1.12f,1.41f,0),.076f,Slate);
            f.Box(P(-1.12f,1.2f,-.087f),P(.27f,.67f,.18f),Ink);
            f.Box(P(-1.12f,1.17f,-.18f),P(.052f,.47f,.016f),Metal);
            f.Label("STOP",P(-1.12f,1.478f,-.2f),.066f,0xFF825D);
            var bar=f.Part("Emergency shutoff",Base(StopBar),StopBar);stopper=bar.Root;
            bar.Rod(-X*.127f,X*.127f,.031f,Red);
            for(int s=-1;s<2;s+=2)bar.Ring(X*s*.11f,X,.031f,.005f,White,true);
            var hardware=f.Part("Lightning generator",Vector3.zero);coils=hardware.Root;
            // The socket block is bolted to a saddle straddling the charge
            // column. The left recess is a parking clip, the right a live socket.
            hardware.Box(P(.693f,1.495f,.023f),P(.402f,.144f,.193f),Slate);
            hardware.Box(P(.735f,1.616f,.011f),P(.656f,.275f,.246f),Metal);
            hardware.Box(P(.735f,1.617f,-.115f),P(.639f,.259f,.032f),Ink);
            for(int side=-1;side<=1;side+=2)
            {
                hardware.Box(P(.735f+.314f*side,1.612f,-.129f),P(.014f,.244f,.026f),Chrome);
                var p=side<0?Base(Jumper):Target(Jumper);
                hardware.Rod(p+Z*.16f,p+Z*.082f,.095f,Slate);
                hardware.Rod(p+Z*.085f,p+Z*.065f,.08f,Ink);
                hardware.Ring(p+Z*.093f,Z,.09f,.012f,side<0?Metal:Copper,false,24);
                hardware.Ring(p+Z*.063f,Z,.072f,.009f,side<0?Yellow:Blue,true,24);
                hardware.Rod(p+Z*.066f,p+Z*.061f,.05f,0x030B12);
                for(int k=-1;k<=1;k+=2)
                {
                    Vector3 pin=p+Z*.062f+X*(k*.023f);
                    hardware.Rod(pin,pin-Z*.006f,.009f,side<0?Slate:Copper,false,8);
                }
            }
            hardware.Label("DRŽÁK",P(.539f,1.489f,-.139f),.024f,White);
            hardware.Label("CÍVKY",P(.842f,1.489f,-.139f),.024f,Blue);
            // Permanent cable gland, insulated return boot and ribbed grip.
            hardware.Rod(CoilAnchor+Z*.099f,CoilAnchor,.038f,Metal,false,12);
            hardware.Ring(CoilAnchor+Z*.015f,Z,.036f,.007f,Ink,false,16);
            hardware.Rod(CoilAnchor-Y*.01f,CoilAnchor+Y*.037f,.024f,Ink,false,12);
            var connector=hardware.Part("Induction lead",Base(Jumper),Jumper);bridge=connector.Root;
            connector.Rod(Z*.102f,Z*.056f,.032f,Chrome,false,16);
            connector.Rod(Z*.056f,Z*.035f,.055f,Ink);
            connector.Rod(Z*.035f,-Z*.04f,.05f,Yellow);
            connector.Rod(-Z*.04f,-Z*.05f,.046f,Ink);
            connector.Ring(-Z*.051f,Z,.033f,.006f,Yellow,true,16);
            for(int ring=0;ring<3;ring++)connector.Ring(Z*(ring*.021f-.023f),Z,.05f,.003f,Copper,false,16);
            connector.Rod(Y*.035f+Z*.025f,Y*.074f+Z*.025f,.021f,Ink,false,12);
            for(int i=0;i<wire.Length;i++)
            {
                var part=hardware.Part("Braided HT lead",Vector3.zero,SurfaceId.Cable);
                part.Rod(Vector3.zero,Z,.013f,0xDE722C,false,9);wire[i]=part.Root;
            }
            hardware.Box(P(.694f,1.593f,-.136f),P(.103f,.137f,.022f),Slate);
            hardware.Box(P(.694f,1.593f,-.15f),P(.093f,.122f,.012f),0x07121A);
            network=hardware.Label("",P(.694f,1.59f,-.16f),.023f,Yellow);
        }
        public bool SafetyClear=>Quaternion.Angle(guard.localRotation,Quaternion.Euler(112,0,0))<12;
        public float SafetyStroke {get;set;}
        public void AimLamp(bool on,Transform eyes,Transform hand,bool rightHand)
        {
            if(lamp.gameObject.activeSelf!=on)lamp.gameObject.SetActive(on);
            if(!on){Shader.SetGlobalVector("_TempestLamp",Vector4.zero);return;}
            var pose=hand?hand:eyes;
            Vector3 mount=hand?Gloves.LightMount(rightHand):P(-.46f,-.208f,.42f);
            lamp.localScale=hand?Vector3.one*Gloves.LightScale:Vector3.one;
            lamp.SetPositionAndRotation(pose.TransformPoint(mount),pose.rotation);
            Vector3 p=hand?lamp.position+lamp.forward*.84f:eyes.position+eyes.forward*1.18f;
            Shader.SetGlobalVector("_TempestLamp",new Vector4(p.x,p.y,p.z,1));
        }
        Vector3 cableEnd;
        public void Draw(RainTrial t,float dt,Transform eyes,Transform hand,bool rightHand)
        {
            age+=dt;var a=t.Sky;
            if(coils.gameObject.activeSelf!=t.Upgrade(3))coils.gameObject.SetActive(t.Upgrade(3));
            scan.localRotation=Quaternion.Euler(0,age*59,0);
            AimLamp(t.Torch,eyes,hand,rightHand);
            bool live=!t.Down && (t.Sim.Applied||a.Wind>.06f||a.Rain>.05f||a.Snow>.05f);
            if(echo.gameObject.activeSelf!=live)echo.gameObject.SetActive(live);
            if(live)echo.localPosition=Project(a.Center)+Y*.034f;
            // The idle wind floor is 6%. During guided aiming only the goal points.
            bool guide=ShowGoal(t);
            bool showWind=!t.Down && !guide && a.Wind>.06f;
            if(course.gameObject.activeSelf!=showWind)course.gameObject.SetActive(showWind);
            if(showWind)course.localRotation=Quaternion.Euler(0,a.Heading,0);
            collar.gameObject.SetActive(t.Connected);
            collar.localRotation=Quaternion.Euler(0,0,-t.Lock*90);
            gear.localRotation*=Quaternion.Euler(0,0,t.Value[3]*dt*240);
            guard.localRotation=t.GripTravel(Cover)>0?Quaternion.Euler(t.GripTravel(Cover)*112,0,0):
                Quaternion.RotateTowards(guard.localRotation,Quaternion.Euler(t.Uncovered?112:0,0,0),dt*490);
            ready.localPosition=Vector3.MoveTowards(ready.localPosition,Base(Safety)+Z*(t.Armed?.015f:SafetyStroke*.015f),dt*.32f);
            if(armedLight.gameObject.activeSelf!=t.Armed)armedLight.gameObject.SetActive(t.Armed);
            stopper.localPosition=t.Local(StopBar);bridge.localPosition=t.Local(Jumper);
            Vector3 end=bridge.localPosition;
            if(t.Upgrade(3) && cableEnd!=end)
            {
                cableEnd=end;
                Vector3 start=CoilAnchor+Y*.029f;
                Vector3 boot=end+Y*.067f+Z*.025f;
                float rise=Mathf.Clamp(.315f-.22f*Vector3.Distance(start,boot),.07f,.28f);
                Vector3 a0=start,a1=start+Y*rise-Z*.025f;
                Vector3 b1=boot+Y*(rise+.04f)+Z*.042f;
                for(int i=0;i<wire.Length;i++)
                {
                    float v=(i+1f)/wire.Length,u=1-v;
                    Vector3 p=u*u*u*a0+3*u*u*v*a1+3*u*v*v*b1+v*v*v*boot;
                    Vector3 step=p-start;
                    var seg=wire[i];seg.localPosition=start;
                    if(step.sqrMagnitude>.0000001f)seg.localRotation=Quaternion.LookRotation(step);
                    seg.localScale=P(1,1,step.magnitude+.0035f);start=p;
                }
            }
            if(t.Upgrade(3))
            {
                bool on=t.Coil&&!t.Down;
                string state=on?"ZAP":t.Moving==Jumper?"→":"VYP";
                if(network.text!=state){network.text=state;network.color=on?GuideInk:NextLamp;}
            }
            bool aimed=t.AimConfirmed;
            var current=(a.Target,t.Sim.Level,hover,aimed,guide,t.Down);
            if(age<refresh && lastAim==current)return;
            lastAim=current;refresh=age+.16f;
            var sim=t.Sim;
            if(labelsFor!=sim.Level)
            {
                if(labelsFor>=0)landmarks[labelsFor].gameObject.SetActive(false);
                landmarks[sim.Level].gameObject.SetActive(true);
            }
            string status=t.RadarLesson?"":t.Upgrade(4)?"Výhled   "+Forecast.Dominant(t.PreviewMask):
                sim.Applied?Forecast.Dominant(sim.ActiveMask):"";
            string target=(t.Guided||t.RadarLesson)&&!aimed?"Cíl   "+(t.GoalSite+1)+" / "+t.Site(t.GoalSite):
                aimed?"Zaměřeno   "+(a.Target+1)+" / "+t.Site(a.Target):Forecast.Cities[sim.Level];
            if(CloseRadar&&t.RadarLesson)target="Klepni na "+(t.GoalSite+1)+" / "+t.Site(t.GoalSite);
            if(CloseRadar&&MapPrompt&&!t.Down){target="B / Y   Otevři mapu misí";status="";}
            else if(CloseRadar&&aimed&&t.Guided&&!sim.Applied&&t.Next>=0&&Zone[t.Next]!=5)
                status=(t.Book.LeftHand?"X":"A")+"   Další krok";
            forecast.text=t.Down?"ZÁLOŽNÍ NAPÁJENÍ":target+(status.Length==0?"":"     /     "+status);
            for(int i=0;i<6;i++)
            {
                Vector2 v=Front.Sites[i];float r=a.RainAt(v.x,v.y),s=a.SnowAt(v.x,v.y);
                bool newLabel=labelsFor!=sim.Level;
                if(newLabel)tags[i].text=(i+1)+"  "+t.Site(i);
                int degrees=a.Temperature(i);
                if(newLabel || degrees!=displayedDegrees[i])
                {
                    displayedDegrees[i]=degrees;
                    sites[i].text=tags[i].text+"    "+degrees+"°";
                }
                bool selected=t.TargetSet&&i==a.Target;
                bool wanted=guide&&i==t.GoalSite;
                tags[i].color=sites[i].color=t.Down?OffInk:hover==i?HoverInk:wanted?GuideInk:selected?SelectedInk:DefaultInk;
                icons[i].gameObject.SetActive(selected&&!t.Down);
                float mass=Mathf.Max(s,r,sim.Clouds*a.Weight(v.x,v.y));
                patches[i].gameObject.SetActive(mass>.19f);
                patches[i].localScale=Vector3.one*mass;
                patches[i].localPosition=Y*(.189f+.014f*Mathf.Sin(age*3+i));
                drops[i].gameObject.SetActive(r+s>.25f);
                drops[i].localPosition=Y*(.126f-Mathf.Repeat(age*.22f,.067f));
            }
            labelsFor=sim.Level;
            shift.text="G "+Mathf.RoundToInt(t.Value[3]*10);
        }
        public void Dispose()=>root.Dispose();
    }
}
