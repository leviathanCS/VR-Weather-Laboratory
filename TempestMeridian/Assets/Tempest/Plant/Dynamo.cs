using UnityEngine;

namespace Tempest
{
    sealed partial class Outlet
    {
        Transform flywheel,induction,pullMark,detent,denied,feed,surge;
        internal bool LitCheck=>detent&&detent.gameObject.activeSelf;
        internal bool LitCross=>denied&&denied.gameObject.activeSelf;
        readonly Transform[] relays=new Transform[RainTrial.ContactCount];
        float rev,spin;

        void BuildDynamo()
        {
            Vector3 axis=V(0,1.115f,-.105f);
            f.Rod(axis+Z*.004f,axis-Z*.003f,.173f,Rubber,false,32);
            f.Ring(axis-Z*.006f,Z,.161f,.012f,Alloy,false,32);
            f.Ring(axis-Z*.008f,Z,.143f,.007f,Copper,false,32);
            var fan=f.Part("Release flywheel",axis-Z*.013f);flywheel=fan.Root;
            for(int i=0;i<12;i++)
            {
                var q=Quaternion.AngleAxis(i*30,Z);
                fan.Box(q*V(.009f,.087f,0),V(.019f,.091f,.005f),i%3==0?Alloy:Navy,false,q*Quaternion.Euler(0,0,-12));
                fan.Box(q*V(.016f,.123f,-.004f),V(.019f,.014f,.004f),Light,false,q);
            }
            fan.Rod(Z*.004f,-Z*.006f,.049f,Navy,false,12);
            fan.Rod(-Z*.006f,-Z*.012f,.026f,Alloy,false,8);
            var coil=f.Part("Induction halo",axis-Z*.021f);induction=coil.Root;
            coil.Ring(Vector3.zero,Z,.143f,.007f,Cyan,true,36);
            coil.Ring(-Z*.002f,Z,.039f,.006f,Acid,true,24);
            var locked=f.Part("Release ready",axis-Z*.039f,SurfaceId.None);detent=locked.Root;
            locked.Rod(V(-.072f,.011f,0),V(-.015f,-.036f,0),.013f,Acid,true,8);
            locked.Rod(V(-.015f,-.036f,0),V(.077f,.051f,0),.013f,Acid,true,8);
            var blocked=f.Part("Release interlock",axis-Z*.039f,SurfaceId.None);denied=blocked.Root;
            blocked.Rod(V(-.06f,.06f,0),V(.06f,-.06f,0),.014f,Red,true,8);
            blocked.Rod(V(-.06f,-.06f,0),V(.06f,.06f,0),.014f,Red,true,8);
            for(int i=0;i<relays.Length;i++)
            {
                var row=f.Part("Pressure contact "+i,Vector3.zero);relays[i]=row.Root;
                for(int s=-1;s<=1;s+=2)
                {
                    var p=V(.318f*s,.862f+i*.079f,-.17f);
                    f.Box(p,V(.043f,.061f,.013f),Ink);
                    f.Box(p-Z*.008f,V(.028f,.044f,.006f),Alloy);
                    row.Box(p-Z*.014f,V(.03f,.044f,.006f),i<4?Cyan:Yellow,true);
                }
            }
            var input=f.Part("Pressure rail",Vector3.zero,SurfaceId.None);feed=input.Root;
            var wave=f.Part("Pressure wave",Vector3.zero,SurfaceId.None);surge=wave.Root;
            for(int s=-1;s<=1;s+=2)
            {
                // Both channels travel out of the cabinet towards the window.
                var basePoint=V(.39f*s,.85f,.18f);
                f.Rod(basePoint,basePoint+Y*.53f,.028f,Navy,false,8);
                f.Rod(basePoint,basePoint+Y*.07f,.033f,Copper,false,8);
                f.Rod(basePoint+Y*.45f,basePoint+Y*.54f,.033f,Copper,false,8);
                input.Rod(X*(.39f*s),X*(.39f*s)+Y*.113f,.031f,Cyan,true,8);
                wave.Ring(X*(.39f*s),Y,.036f,.009f,Acid,true,12);
            }
        }
        void DriveDynamo(RainTrial t,float dt)
        {
            float age=t.ReleaseTime;
            bool live=!t.Down && t.Sim.Applied;
            float peak=t.Sky.Burst, kick=t.Recoil;
            float elapsed=age-RainTrial.ImpactAt;
            float pull=t.Lever;
            float load=live?peak:pull*.18f;
            rev=Mathf.MoveTowards(rev,t.Down?0:live?.21f+load*.79f:load*.61f,dt*(live?1.86f:.8f));
            spin=Mathf.Repeat(spin+rev*dt*481,360);
            flywheel.localRotation=Quaternion.AngleAxis(-spin,Z);
            bool available=t.CanMakeWeather&&!t.Down;
            bool down=available&&t.ReadyToRelease(RainTrial.Release);
            bool armed=down&&!t.ReleaseBlocked&&live;
            Toggle(pullMark,available&&!live&&!down);
            Toggle(detent,armed);
            Toggle(denied,(down&&!armed)||(t.CanMakeWeather&&t.Book.Started&&t.Down));
            Toggle(induction,live||armed);
            // The stroke fills both banks from the bottom. The detent commits
            // the stored pressure only if the release actually starts weather.
            int latched=0;
            if(live)
            {
                while(latched<relays.Length && age>=RainTrial.ContactAt(latched))latched++;
                if(age>1.53f)latched=Mathf.Max(1,latched-Mathf.FloorToInt((age-1.53f)*6));
            }
            int pressed=t.CanPull?Mathf.FloorToInt(Mathf.InverseLerp(.03f,RainTrial.ReleaseCatch,pull)*6):0;
            for(int i=0;i<6;i++)Toggle(relays[i],!t.Down&&i<Mathf.Max(latched,pressed));
            bool charge=live&&age<2.1f;
            Toggle(feed,charge);Toggle(surge,charge);
            if(charge)
            {
                float u=Mathf.Repeat(age*1.95f,1);
                feed.localPosition=V(0,.91f+.284f*u,.18f);
                surge.localPosition=feed.localPosition+Y*.114f;
            }
            // Only the machinery moves. Its original root is restored exactly.
            transform.localPosition=RainTrial.Origin(2)+kick*V(.008f*Mathf.Sin(69*elapsed),
                .007f*Mathf.Sin(91*elapsed),.014f*Mathf.Cos(53*elapsed));
            static void Toggle(Transform item,bool on)
            {
                if(item.gameObject.activeSelf!=on)item.gameObject.SetActive(on);
            }
        }
    }
}
