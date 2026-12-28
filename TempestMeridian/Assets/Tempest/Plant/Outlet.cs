using UnityEngine;
using UnityEngine.UI;

namespace Tempest
{
    // Weighted twin-rail weather release and high-voltage contactor.
    sealed partial class Outlet : MonoBehaviour
    {
        const int Ink=0x102132, Navy=0x23384A, Rubber=0x091923, Light=0xB6CFD6, Alloy=0x667F91,
            Copper=0xD47839, Yellow=0xFFB32C, Acid=0x7DF8CF, Cyan=0x60DEFF, Red=0xFC5022;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
        Forge f;
        Transform grip,pin,enabledLight,bolt,coilPlate;
        readonly Transform[] arms=new Transform[2];
        Text display,charge;
        int previous=-1,mask=-1;
        public void Build()
        {
            f=new Forge(transform);
            f.Box(V(0,.085f,.13f),V(1.95f,.17f,.86f),Ink);
            f.Box(V(0,.18f,.13f),V(1.88f,.055f,.81f),Alloy);
            f.Box(V(0,.49f,.12f),V(.80f,.63f,.43f),Navy);
            for(int i=0;i<8;i++)f.Box(V(0,.30f+i*.052f,-.104f),V(.55f,.029f,.024f),Rubber);
            f.Box(V(0,.73f,.12f),V(.89f,.085f,.55f),Light);
            f.Box(V(0,.78f,.12f),V(.86f,.04f,.51f),Ink);
            f.Box(V(0,1.08f,.1f),V(.62f,.60f,.32f),Navy);
            f.Box(V(0,1.13f,-.07f),V(.46f,.48f,.025f),Rubber);
            f.Box(V(0,1.12f,-.09f),V(.36f,.42f,.018f),Ink);
            var chevrons=f.Part("Pull direction",Vector3.zero,SurfaceId.None);pullMark=chevrons.Root;
            for(int j=0;j<2;j++)
            {
                int s=j*2-1;
                f.Box(V(.32f*s,1.07f,.02f),V(.085f,.62f,.33f),Alloy);
                f.Box(V(.32f*s,1.08f,-.15f),V(.059f,.55f,.019f),Yellow);
                for(int k=0;k<8;k++)
                    f.Box(V(.32f*s,.845f+.067f*k,-.162f),V(.063f,.026f,.008f),Ink,false,Quaternion.Euler(0,0,s*21));
                var hub=V(.23f*s,1.13f,-.103f);
                f.Rod(hub-X*.072f,hub+X*.072f,.095f,Ink);
                f.Rod(hub-X*.079f,hub+X*.079f,.06f,Light);
                var a=f.Part("Crank",hub);
                a.Box(Y*.5f,V(.061f,1,.046f),Light);
                a.Box(Y*.49f+X*(.030f*s),V(.01f,.75f,.036f),Copper);
                arms[j]=a.Root;
                for(int i=0;i<2;i++)
                    chevrons.Box(V(.036f*s,1.16f-i*.099f,-.137f),V(.102f,.033f,.02f),Acid,true,Quaternion.Euler(0,0,s*36));
            }
            var cross=f.Part("Throw bar",Vector3.zero,RainTrial.Release);grip=cross.Root;
            cross.Rod(X*-.304f,X*.304f,.028f,Rubber);
            cross.Rod(X*-.21f,X*.21f,.033f,Red);
            for(int i=-5;i<=5;i++)cross.Ring(X*i*.032f,X,.0328f,.0022f,0xBC3616,false,20);
            var ends=cross.Part("End collars",Vector3.zero,SurfaceId.Solid);
            for(int i=-1;i<=1;i+=2)
            {
                ends.Rod(X*i*.203f,X*i*.261f,.055f,Light);
                ends.Rod(X*i*.261f,X*i*.293f,.049f,Ink);
                ends.Ring(X*i*.222f,X,.055f,.005f,Yellow,true,24);
            }
            // Telemetry is intentionally restricted to a single status line.
            f.Rod(V(-.68f,.21f,.1f),V(-.68f,1.19f,.1f),.094f,Alloy);
            f.Box(V(-.716f,1.175f,.048f),V(.55f,.245f,.2f),Navy);
            f.Box(V(-.716f,1.175f,-.065f),V(.516f,.20f,.03f),Rubber);
            f.Label("VENKU",V(-.716f,1.224f,-.086f),.035f,Light);
            display=f.Label("",V(-.716f,1.148f,-.087f),.065f,Cyan);
            var lamp=f.Part("Pressure",V(0,1.397f,.14f));enabledLight=lamp.Root;
            lamp.Box(Vector3.zero,V(.5f,.024f,.067f),Acid,true);
            var baseP=V(.67f,0,.09f);
            f.Rod(baseP,baseP+Y*.224f,.16f,Navy);
            f.Box(V(.67f,.055f,.086f),V(.453f,.11f,.436f),Alloy);
            f.Rod(baseP+Y*.20f,baseP+Y*1.39f,.125f,Navy);
            for(int i=0;i<10;i++)
                f.Ring(baseP+Y*(.27f+i*.056f),Y,.13f,.021f,Copper,false,24);
            f.Box(V(.67f,1.17f,.033f),V(.39f,.688f,.2f),Alloy);
            f.Box(V(.67f,1.17f,-.086f),V(.32f,.624f,.047f),Ink);
            f.Box(V(.67f,1.19f,-.116f),V(.06f,.43f,.01f),Rubber);
            for(int i=0;i<=10;i++) f.Box(V(.57f,1.02f+.035f*i,-.12f),V(i%5==0?.08f:.047f,.009f,.01f),Light);
            var toggle=f.Part("Charge",Vector3.zero,RainTrial.Charge);pin=toggle.Root;
            toggle.Rod(X*-.129f,X*.129f,.045f,Yellow);
            toggle.Ring(X*-.105f,X,.045f,.006f,Ink);toggle.Ring(X*.105f,X,.045f,.006f,Ink);
            var coil=f.Part("Coil",Vector3.zero);bolt=coil.Root;
            coil.Rod(V(.775f,1.02f,-.123f),V(.775f,1.37f,-.123f),.012f,Cyan,true);
            // Close the inactive lightning module so the missing handle
            // cannot be mistaken for a second interlock on the main lever.
            var cover=f.Part("Lightning module blank",V(.67f,1.19f,-.138f));
            coilPlate=cover.Root;
            cover.Box(Vector3.zero,V(.263f,.462f,.026f),Navy);
            for(int i=0;i<3;i++)
                cover.Box(V(0,.172f-i*.024f,-.014f),V(.188f,.012f,.004f),Rubber);
            cover.Ring(V(0,.032f,-.022f),Z,.046f,.012f,Alloy,false,18);
            cover.Box(V(0,-.021f,-.03f),V(.142f,.098f,.031f),Alloy);
            cover.Rod(V(0,-.011f,-.046f),V(0,-.011f,-.049f),.016f,Ink,false,12);
            cover.Box(V(0,-.033f,-.048f),V(.015f,.034f,.003f),Ink);
            for(int i=-2;i<=2;i++)
                cover.Box(V(i*.039f,-.164f,-.016f),V(.019f,.044f,.006f),Alloy,false,Quaternion.Euler(0,0,-29));
            charge=f.Label("",V(.67f,.924f,-.127f),.039f,Yellow);
            // Inspection plates, recessed fasteners, insulating sleeves and cable glands.
            for(int s=-1;s<=1;s+=2)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    void Stud(float x0,float h,float z)
                    {
                        Vector3 p=V(x0,h,z);
                        f.Rod(p,p-Z*.008f,.016f,Rubber,false,12);
                        f.Rod(p-Z*.008f,p-Z*.017f,.012f,Light,false,6);
                    }
                    Stud(-.716f+s*.247f,1.175f+j*.09f,-.08f);
                    Stud(.67f+s*.145f,1.17f+j*.284f,-.110f);
                    Stud(.345f*s,.468f+j*.20f,-.106f);
                    Stud(.32f*s,1.072f+j*.254f,-.162f);
                }

                f.Box(V(.364f*s,1.075f,.038f),V(.016f,.62f,.34f),Ink);
                f.Box(V(.357f*s,.427f,-.109f),V(.01f,.279f,.01f),Alloy);
                f.Box(V(.322f*s,.63f,-.112f),V(.018f,.035f,.008f),Acid,true);
            }
            f.Rod(V(.67f,.223f,.09f),V(.67f,.258f,.09f),.154f,Alloy);
            f.Ring(V(-.68f,.765f,.1f),Y,.101f,.017f,Ink,false,18);
            f.Rod(V(-.68f,.209f,.1f),V(-.68f,.263f,.1f),.145f,Ink);
            f.Rod(V(-.68f,1.00f,.1f),V(-.68f,1.048f,.1f),.13f,Ink);
            f.Rod(V(-.68f,.945f,.1f),V(-.68f,.98f,.1f),.098f,Yellow);
            f.Rod(V(.36f,.56f,.0f),V(.66f,.56f,.0f),.037f,Rubber);
            f.Rod(V(.37f,.56f,.0f),V(.437f,.56f,.0f),.052f,Alloy,false,8);
            BuildDynamo();
            f.Finish();
        }
        public void Draw(RainTrial t,float dt)
        {
            DriveDynamo(t,dt);
            grip.localPosition=t.Local(RainTrial.Release);
            foreach(var arm in arms)
            {
                Vector3 v=grip.localPosition-arm.localPosition; v.x=0;
                arm.localRotation=Quaternion.FromToRotation(Y,v);
                arm.localScale=V(1,v.magnitude,1);
            }
            pin.localPosition=t.Local(RainTrial.Charge);if(pin.gameObject.activeSelf!=t.Upgrade(3))pin.gameObject.SetActive(t.Upgrade(3));
            enabledLight.gameObject.SetActive(!t.Down && (t.Next==RainTrial.Release || t.Sim.Applied));
            if(coilPlate.gameObject.activeSelf==t.Upgrade(3))coilPlate.gameObject.SetActive(!t.Upgrade(3));
            bolt.gameObject.SetActive(t.Coil&&t.Value[4]>.49f);
            int pct=!t.Upgrade(3)?-2:!t.Coil?-3:t.Sim.Dial[4];
            if(pct!=previous){charge.text=pct==-2?"BLESKY":pct==-3?"PŘIPOJ KABEL":"NÁBOJ   "+pct+" %";previous=pct;}
            int next=!t.Sim.Applied?-2:t.Sim.Transition>0?-3:t.Sim.ActiveMask;
            if(mask!=next){ display.text=next==-2?"Klid":next==-3?"Náběh":Forecast.Dominant(next); mask=next; }
        }
        void OnDestroy()=>f?.Dispose();
    }
}
