using UnityEngine;
using static WeatherLab.Station.Geometry;

namespace WeatherLab.Station
{
    internal sealed class WeatherMast : MonoBehaviour
    {
        StationWeather weather;
        DesktopVisitor player;
        Rigidbody rotor;
        Transform vane;
        public float Spin=>Mathf.Abs(rotor.angularVelocity.y);
        public void Install(StationWeather state,DesktopVisitor visitor,Material mat)
        {
            weather=state;
            player=visitor;
            var pole=new Geometry();
            pole.Box(0,-.48f,-2.62f,.39f,.79f,.31f,0x35485d,Metal);
            pole.Rod(V(0,-.74f,-2.59f),V(0,-.13f,-.04f),.048f,0x35485d,Metal,8);
            pole.Box(0,-.8f,-1.62f,.39f,.21f,3.54f,0x35485d,Metal);
            pole.Rod(V(0,-.92f,0),V(0,2.52f,0),.046f,0x344961,Metal,12);
            for(int i=0;i<5;i++)
                pole.Rod(V(0,1.52f+i*.054f,0),V(0,1.554f+i*.054f,0),.115f,0xe6e5d9,Metal,12);
            pole.Rod(V(0,1.92f,0),V(0,1.98f,0),.07f,0x60f6ff,Emissive,12);
            pole.Finish(transform,mat,"Teplotní čidlo");
            var cups=new Geometry();
            for(int i=0;i<3;i++)
            {
                var a=Q(0,120*i,0);
                var p=a*V(.34f,0,0);
                cups.Rod(Vector3.zero,p,.018f,0xd9e4ee,Metal,6);
                cups.Taper(p-a*V(0,0,.043f),p+a*V(0,0,.058f),.094f,.04f,0xe96726,Metal,10);
                cups.Rod(p-a*V(0,0,.046f),p-a*V(0,0,.05f),.078f,0x273440,Metal,10);
            }
            cups.Rod(V(0,-.05f,0),V(0,.055f,0),.071f,0x273440,Metal);
            rotor=cups.Finish(transform,mat,"Miskový anemometr").gameObject.AddComponent<Rigidbody>();
            rotor.transform.localPosition=V(0,2.54f,0);
            rotor.useGravity=false;
            rotor.constraints=RigidbodyConstraints.FreezePosition|RigidbodyConstraints.FreezeRotationX|RigidbodyConstraints.FreezeRotationZ;
            rotor.maxAngularVelocity=24;
            rotor.interpolation=RigidbodyInterpolation.Interpolate;
            var arrow=new Geometry();
            arrow.Rod(V(0,0,-.36f),V(0,0,.36f),.02f,0xc1dae1,Metal);
            arrow.Box(0,0,-.31f,.021f,.152f,.22f,0xf57b2e,Metal);
            arrow.Taper(V(0,0,.33f),V(0,0,.48f),.063f,.003f,0x5cdcee,Emissive,4);
            vane=arrow.Finish(transform,mat,"Směrovka").transform;
            vane.localPosition=V(0,2.18f,0);
        }
        void FixedUpdate()
        {
            if(player.InMenu || weather.Frozen)
            {
                if(!rotor.IsSleeping())rotor.Sleep();
                return;
            }
            float drive=weather.Wind*(18+.75f*Mathf.Sin(Time.fixedTime*2));
            rotor.AddTorque(Vector3.up*((drive-rotor.angularVelocity.y)*3),ForceMode.Acceleration);
            vane.localRotation=Q(0,weather.Bearing,0);
        }
    }
}
