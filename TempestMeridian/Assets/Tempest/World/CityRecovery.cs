using UnityEngine;

namespace Tempest
{
    // District is owned by the campaign. No timers here reset persistent damage.
    // Rebuilding a scene with the same seed and District restores the same sites.
    public sealed partial class CityView
    {
        Transform occupied,ruin,broken,repairs,frame,extension;
        bool memorySet;
        float injury,frozen,burnt,growth=.74f,built;
        static readonly int LegacyData=Shader.PropertyToID("_Legacy");
        static readonly int ZoneData=Shader.PropertyToID("_Zone");

        public void Restore(District state)
        {
            if(state==null)return;
            ReadWellbeing(state);
            float d=Mathf.Clamp01(state.damage),f=Mathf.Clamp01(state.frost);
            float b=Mathf.Clamp01(state.burn),g=Mathf.Clamp01(state.growth);
            float n=Mathf.Clamp01(state.building);
            if(memorySet && d==injury && f==frozen && b==burnt && g==growth && n==built)return;
            injury=d;frozen=f;burnt=b;growth=g;built=n;
            memorySet=true;
            if(occupied)PaintAftermath();
        }

        void PaintAftermath()
        {
            paint.SetVector(LegacyData,new Vector4(injury,frozen,burnt,growth));
            paint.SetVector(ZoneData,new Vector4(fireSeat.x,fireSeat.z,city,built));
            ApplyShopfront();
            bool collapsed=injury>.56f;
            Show(occupied,!collapsed);
            Show(ruin,collapsed);
            Show(broken,injury>.061f && !collapsed);
            Show(repairs,injury>.034f);
            Show(frame,built>.008f && built<.96f);
            Show(extension,built>.029f);
            extension.localScale=V(1,.17f+.83f*Mathf.SmoothStep(0,1,built),1);
            if(fire)fire.localPosition=fireSeat-Y*(collapsed?.47f:0);
            if(smoke && soot>0)smoke.localPosition=fire.localPosition+Y*.35f;
            if(city==0)Show(flecks,frozen<.49f && reserve>=.4f);
            if(city==4 && motionA)Show(motionA,frozen<.8f);
        }

        float VegetationLoss(Vector3 p)
        {
            if(burnt<=0)return thinning;
            float dx=p.x-fireSeat.x,dz=p.z-fireSeat.z;
            float distance=Mathf.Sqrt(dx*dx+dz*dz);
            return Mathf.Max(thinning,Mathf.Clamp01((burnt*(city==4?14:7.5f)+.67f-distance)*2)*Mathf.Clamp01(burnt*5));
        }

        void BuildAftermath()
        {
            int wall=city switch
            {
                1=>Timber,2=>0x68849a,3=>Cream,4=>0xb78464,5=>0xb94a37,
                6=>0xd99251,7=>Rust,8=>0xc06927,9=>0x6a6771,_=>0xe68c75
            };
            bool module=city==2 || city==7 || city==8 || city==9;
            int roof=module?Iron:city==3?Cobalt:city==1?0x915245:city==5?Snow:Pine;
            Vector3 p=shackSite;
            Cast(p,1.15f,.89f,.91f);
            Spill(p-Z*.472f,.71f,.64f);
            Box(Slate,p+Y*.054f,1.244f,.109f,.975f);
            Box(wall,p+Y*.393f,1.168f,.625f,.868f);
            for(int j=-1;j<=1;j++)
            {
                Vector3 edge=p+V(j*.373f,.382f,-.449f);
                if(j==0)
                {
                    Box(Iron,edge-Y*.063f,.241f,.474f,.069f);
                    Box(Oak,edge-Y*.073f-Z*.04f,.179f,.43f,.026f);
                    Box(WindowGold,edge-Z*.061f,.147f,.157f,.025f);
                    Box(Brass,edge+V(.058f,-.153f,-.06f),.019f,.019f,.023f);
                }
                else
                {
                    Box(Chalk,edge,.251f,.28f,.047f);
                    Box(Window,edge-Z*.025f,.216f,.215f,.035f);
                    Box(Chalk,edge-Z*.047f,.013f,.235f,.009f);
                    Box(Chalk,edge-Z*.047f,.224f,.014f,.009f);
                    Box(Chalk,edge+V(0,-.139f,-.02f),.28f,.026f,.111f);
                    Box(Window,p+V(j*.586f,.39f,0),.028f,.232f,.411f);
                    Box(roof,p+V(j*.566f,.374f,-.443f),.058f,.641f,.038f);
                }
            }
            if(module)
            {
                Box(roof,p+Y*.728f,1.252f,.098f,.934f);
                Box(IceLED,p+V(0,.691f,-.477f),.964f,.026f,.015f);
                Box(Steel,p+V(-.27f,.849f,.127f),.411f,.146f,.422f);
                for(int k=-2;k<=2;k++)
                    Box(Iron,p+V(-.27f+k*.072f,.924f,.127f),.041f,.018f,.341f);
                Rod(Iron,p+V(.323f,.729f,0),p+V(.323f,1.26f,0),.021f);
                Box(Berry,p+V(.323f,1.283f,0),.049f,.052f,.047f);
            }
            else
            {
                for(int s=-1;s<=1;s+=2)
                {
                    Vector3 roofline=V(0,-.321f,.523f*s);
                    Vector3 normal=Vector3.Cross(roofline,X*s).normalized;
                    Block(roof,p+Y*.981f+roofline*.5f,X*(s*.671f),normal*.043f,roofline*.5f);
                    Vector3 edge=p+V(.58f*s,.671f,0);
                    Triangle(wall,edge-Z*(s*.428f),edge+Y*.308f,edge+Z*(s*.428f));
                }
                Box(roof,p+Y*.984f,1.341f,.07f,.076f);
                Box(Timber,p+V(.345f,.979f,.089f),.109f,.312f,.127f);
                Box(Chalk,p+V(.345f,1.135f,.089f),.144f,.058f,.16f);
                Box(roof,p+V(0,.602f,-.522f),1.236f,.055f,.186f);
            }
            occupied=Finish("District depot");

            for(int k=0;k<2;k++)
            {
                Vector3 center=p+V(-.373f,.387f,-.505f);
                Rod(Oak,center+V(-.145f,k==0?-.12f:.103f,0),center+V(.145f,k==0?.104f:-.09f,0),.051f);
            }
            Vector3 fissure=p+V(.22f,.625f,-.46f);
            for(int k=0;k<7;k++)
            {
                Vector3 next=fissure+V(k%2==0?-.057f:.071f,-.074f,0);
                Rod(Obsidian,fissure,next,.021f);fissure=next;
            }
            broken=Finish("Boarded glass and split masonry");

            Box(Basalt,p+Y*.098f,1.239f,.196f,.979f);
            for(int k=-2;k<=2;k++)Box(wall,p+V(.231f*k,.32f,.326f),.221f,Range(.241f,.722f),.156f);
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 basePoint=p+V(s*.519f,.133f,-.327f);
                Rod(Obsidian,basePoint,basePoint+V(-s*.079f,.371f,.117f),.092f);
                Rod(Timber,basePoint+Y*.316f,p+V(-.12f,.201f,-.199f),.078f);
            }
            for(int k=0;k<32;k++)
            {
                Vector3 piece=p+V(Range(-.69f,.696f),Range(.079f,.213f),Range(-.548f,.317f));
                Block(k%3==0?wall:k%2==0?roof:0x565052,piece,X*.079f,V(0,.076f,.027f),V(0,-.023f,.066f));
            }
            ruin=Finish("Collapsed depot and rafters");

            // Temporary road signs and construction scaffolding are hidden in a
            // new district. The annex gets its footprint when construction starts.
            temporaryScenery=true;
            Vector3 repair=roadRepair+Y*.024f;
            Patch(Blacktop,repair,.717f,.466f);
            Patch(0x67594b,repair+Y*.003f,.517f,.283f);
            for(int k=0;k<4;k++)
            {
                Vector3 cone=repair+V(k%2==0?.365f:-.365f,.001f,k<2?.236f:-.236f);
                Box(Iron,cone,.106f,.021f,.112f);
                Spire(Coral,cone,.054f,.011f,.159f,7);
                Spire(Snow,cone+Y*.062f,.041f,.031f,.036f,7);
            }
            for(int k=-3;k<=3;k++)
                Box(k%2==0?Snow:Coral,repair+V(.085f*k,.14f,.22f),.085f,.059f,.029f);
            Box(Brass,repair+V(0,.201f,.22f),.142f,.063f,.043f);
            for(int k=-1;k<=1;k+=2)
                Box(Iron,repair+V(.211f*k,.082f,.222f),.023f,.164f,.027f);
            repairs=Finish("Reopened road works");

            // The new annex is raised in stages, then the temporary scaffold clears.
            p=newSite;
            float height=city==2?2.45f:city==3?1.67f:1.074f;
            for(int j=-1;j<=1;j+=2)
            {
                for(int k=-1;k<=1;k+=2)
                    Box(Steel,p+V(j*.589f,height*.5f,k*.493f),.035f,height,.037f);
                Rod(Hazard,p+V(.586f*j,.041f,-.492f),p+V(-.586f*j,height,-.492f),.019f);
                Box(Oak,p+V(0,height*.59f,.492f*j),1.245f,.061f,.137f);
            }
            frame=Finish("Construction scaffolding");
            Box(city==3?Cream:wall,Y*(height*.49f),1.012f,height*.98f,.828f);
            Box(roof,Y*height,1.11f,.087f,.911f);
            Box(IceLED,Y*(height-.048f)-Z*.418f,.986f,.023f,.013f);
            for(int j=0;j<(city==2?6:3);j++)
                for(int k=-1;k<=1;k++)
                {
                    Vector3 a=V(.297f*k,.186f+.317f*j,-.421f);
                    Box(j==0 && k==0?Iron:j%2==0?WindowGold:BlueGlass,a,.191f,.213f,.037f);
                    Box(Chalk,a-Z*.027f,.009f,.215f,.011f);
                }
            extension=Finish("Completed annex");
            extension.localPosition=newSite;
            temporaryScenery=false;
            BuildWellbeing();
            PaintAftermath();
        }
    }
}
