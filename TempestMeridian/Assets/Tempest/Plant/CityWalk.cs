using UnityEngine;

namespace Tempest
{
    public sealed partial class Station
    {
        void WalkCity(Vector2 direction,float dt)
        {
            if(city==null||dt<=0||direction.sqrMagnitude<.015f)return;
            var input=Vector2.ClampMagnitude(direction,1);
            Vector3 step=Quaternion.Euler(0,Eye.transform.eulerAngles.y,0)*
                new Vector3(input.x,0,input.y)*(dt*(xr?1.32f:2.55f));
            Vector3 previous=feet;
            // Small axis sweeps follow walls and keep narrow docks traversable
            // even after a slow frame. No forced yaw or head bob.
            int slices=Mathf.Max(1,Mathf.CeilToInt(step.magnitude/.032f));
            step/=slices;
            for(int i=0;i<slices;i++)feet=city.WalkStep(feet,step);
            float distance=(feet-previous).magnitude;
            if(distance<.00001f)return;
            float eye=1.58f+(xr?career.HeightOffset*.08f:0);
            feet.y=Mathf.MoveTowards(feet.y,eye+city.StreetHeight(feet.z),distance*.45f);
            if(xr)rig.position+=feet-previous;
            else Eye.transform.position=feet;
            footsteps+=distance;
            if(footsteps>.74f){footsteps=0;sounds.Play("step");}
        }
    }
}
