using UnityEngine;

namespace Tempest
{
    // District values are supplied by the campaign. All changes here affect
    // presentation only. The cistern is municipal water, independent of floodwater.
    public sealed partial class CityView
    {
        static readonly int CivicData=Shader.PropertyToID("_Civic");
        static readonly int BasinData=Shader.PropertyToID("_Basin");
        Transform fill,shutters,produce,blossoms,arcade,bunting,jets,crowdNode;
        float reserve=.7f,power=1,trade=62,morale=58,habitat=69;
        float publicLife=.68f,thinning;
        bool firstPopulation=true;

        // These report the meshes and material submitted to the renderer.
        public int VisibleResidents { get; private set; }
        public float GridPower=>paint && (front==null || !front.Blackout)?paint.GetVector(CivicData).y:0;
        public float ReservoirLevel=>fill && fill.gameObject.activeSelf?fill.localScale.y:0;
        public bool MarketOpen=>produce && produce.gameObject.activeSelf;
        public bool InBloom=>blossoms && blossoms.gameObject.activeSelf;

        static float Recovery(float points)=>points<40?0:Mathf.Lerp(.20f,1,Mathf.InverseLerp(40,70,points));

        void ReadWellbeing(District d)
        {
            float level=Mathf.Clamp(d.water,0,100)/100f,grid=Recovery(d.energy);
            if(!firstPopulation && level==reserve && grid==power && trade==d.economy &&
               morale==d.mood && habitat==d.nature)return;
            reserve=level;power=grid;trade=d.economy;habitat=d.nature;
            morale=d.mood;publicLife=Recovery(morale);
            thinning=.65f*(1-Recovery(habitat));
            if(!fill)return;
            PaintWellbeing();
            // The first pose already reflects the saved population. On later
            // changes, residents return to their doors at walking speed.
            if(firstPopulation && crowd!=null)
            {
                MovePeople(0);
                firstPopulation=false;
            }
        }

        void PaintWellbeing()
        {
            paint.SetVector(CivicData,new Vector4(reserve,power,Recovery(habitat),Recovery(trade)));
            fill.localScale=V(1,Mathf.Max(.001f,reserve),1);
            Show(fill,reserve>0);
            Show(blossoms,habitat>=70 && reserve>=.4f);
            if(city==0)Show(flecks,frozen<.49f && reserve>=.4f);
            Show(arcade,trade>=40 && morale>=40);
            Show(bunting,trade>=40 && morale>=40);
            Show(festival,trade>=40 && morale>=40);
            ApplyShopfront();
        }

        void ApplyShopfront()
        {
            bool open=injury<=.56f;
            Show(shutters,open && trade<40);
            Show(produce,open && trade>=70);
        }

        // Separate local freshwater catchments from the ocean, sea ice and
        // working harbour. The shader reveals sediment from the edges inward.
        Vector4 Catchment()
        {
            Vector4 Ellipse(float x,float z,float a,float b)=>new Vector4(x,z,1/a,1/b);
            return city switch {
                0=>Ellipse(2.07f,3,1.14f,1.16f),
                1=>Ellipse(2.237f,3.163f,1.574f,1.144f),
                2=>Ellipse(1.038f,3,.585f,.585f),
                4=>Ellipse(1.457f,4.314f,2.18f,2.391f),
                5=>Ellipse(2.066f,3.32f,1.649f,1.205f),
                6=>Ellipse(2.426f,7.139f,1.821f,1.471f),
                7=>Ellipse(2.837f,5.431f,1.126f,.596f),
                9=>Ellipse(2.097f,3.12f,1.246f,.856f),
                _=>default
            };
        }

        void BuildWellbeing()
        {
            paint.SetVector(BasinData,Catchment());
            Vector3 p=shackSite;
            float side=p.x<0?1:-1;
            Vector3 basePoint=p+V(.964f*side,0,city==9?.385f:.081f);
            Vector3 tank=basePoint+Y*.598f;
            Cast(basePoint,.57f,.57f,1.52f,.78f);
            int enamel=city==1 || city==5?0x9c4335:city>=7?Hazard:Teal;
            // An open cutaway in a two-tone, elevated riveted storage tank.
            // A fixed back wall remains visible as the water line drops.
            Spire(Slate,basePoint,.316f,.292f,.075f,12);
            Spire(Iron,basePoint+Y*.072f,.062f,.068f,.415f,8);
            for(int i=0;i<4;i++)
            {
                Vector3 edge=Ring(.785398f+i*1.570796f)*.225f;
                Rod(Steel,basePoint+edge,tank+edge,.042f);
                Rod(Chalk,basePoint+edge+Y*.107f,tank+Ring(2.356194f+i*1.570796f)*.225f-Y*.063f,.018f);
                Rod(Steel,tank+edge*1.23f,tank+edge*1.23f+Y*.825f,.027f);
            }
            Spire(enamel,tank-Y*.167f,.108f,.321f,.127f,16);
            Spire(Chalk,tank-Y*.042f,.32f,.32f,.049f,16);
            Spire(0x203c50,tank,.247f,.247f,.823f,16);
            for(int j=1;j<=4;j++)
            {
                float y=.164f*j;
                Box(j<3?Coral:Snow,tank+V(-.151f,y,-.251f),.084f,.018f,.021f);
            }
            Spire(Steel,tank+Y*.82f,.332f,.332f,.045f,16);
            Spire(enamel,tank+Y*.863f,.341f,.08f,.116f,16);
            Spire(Chalk,tank+Y*.977f,.079f,.069f,.06f,8);
            Spire(Iron,tank+Y*1.034f,.096f,.078f,.025f,8);
            // Droplet emblem and the outlet main.
            Vector3 badge=tank+V(0,-.071f,-.328f);
            Disc(Snow,badge,-Z,.041f);
            Triangle(Snow,badge-X*.041f,badge+Y*.083f,badge+X*.041f);
            Rod(Teal,basePoint+Y*.172f,basePoint-X*(.384f*side)+Y*.172f,.058f);
            Box(Hazard,basePoint+V(-side*.256f,.173f,0),.045f,.084f,.081f);
            Vector3 bed=basePoint-Z*.432f;
            Box(Timber,bed+Y*.073f,.697f,.146f,.218f);
            Box(Chalk,bed+Y*.141f,.721f,.034f,.239f);
            Box(Soil,bed+Y*.161f,.682f,.018f,.203f);
            Finish("District cistern and irrigation main");

            Spire(0x0b8dba,Vector3.zero,.282f,.282f,.757f,16,false);
            Spire(0x38dae3,Y*.757f,.284f,.284f,.042f,16,false);
            Spire(0x9df6ed,Y*.799f,.289f,.29f,.015f,16);
            fill=Finish("Freshwater level");
            fill.localPosition=tank;

            for(int i=0;i<8;i++)
            {
                Vector3 stem=bed+V(i*.081f-.281f,.161f,i%2==0?.04f:-.043f);
                float h=.13f+.017f*(i%3);
                Spire(Leaf,stem,.07f,.022f,h,6);
                Spire(i%2==1?Signal:Yellow,stem+Y*(h-.012f),.035f,.055f,.041f,6);
                Spire(Chalk,stem+Y*(h+.029f),.025f,.016f,.016f,5);
            }
            blossoms=Finish("Flowering beds");

            // The depot trades directly onto the street. During a slump metal
            // shutters roll down. A boom opens a striped canopy and fruit stand.
            for(int j=-1;j<=1;j++)
            {
                Vector3 face=p+V(j*.373f,j==0?.333f:.392f,-.531f);
                Box(Iron,face,.283f,j==0?.483f:.302f,.026f);
                int count=j==0?5:3;
                for(int k=-count;k<=count;k++)
                    Box(Steel,face+V(0,k*.041f,-.017f),.253f,.034f,.013f);
                Box(Hazard,face+V(0,-count*.041f,-.027f),.078f,.034f,.018f);
            }
            shutters=Finish("Closed roller shutters");

            Vector3 faceTop=p+V(0,.558f,-.684f);
            for(int k=-5;k<=5;k++)
            {
                Vector3 a=faceTop+X*(k*.111f);
                int shade=k%2==0?Chalk:city==0 || city==5?Signal:Teal;
                Block(shade,a,X*.0555f,V(0,.015f,-.003f),V(0,.048f,.232f));
                Box(shade,a-V(0,.072f,.227f),.111f,.066f,.023f);
                if(k%2==0)Spire(Glimmer,a-V(0,.127f,.221f),.019f,.021f,.037f,6);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 stall=p+V(s*.395f,0,-.739f);
                Rod(Brass,stall+X*(s*.185f),stall+X*(s*.185f)+Y*.536f,.026f);
                Box(Timber,stall+Y*.094f,.368f,.188f,.227f);
                Box(Chalk,stall+Y*.188f,.392f,.035f,.246f);
                for(int i=-2;i<=2;i++)
                    Spire(s>0?Coral:Sprout,stall+V(.07f*i,.204f,0),.038f,.032f,.07f,6);
            }
            // Market-day pennants run over the roof, clear of the street.
            Vector3 line=p+V(-.56f,1.27f,-.412f);
            for(int i=0;i<2;i++)
            {
                Vector3 post=line+X*(1.12f*i);
                Rod(Brass,post-Y*.741f,post,.022f);
                Spire(Glimmer,post,.034f,.028f,.05f,6);
            }
            Vector3 start=line;
            for(int i=1;i<=8;i++)
            {
                Vector3 end=line+V(.14f*i,-.126f*Mathf.Sin(i*Mathf.PI/8),0);
                Rod(Iron,start,end,.01f);
                Vector3 tip=(start+end)*.5f-Y*.116f;
                int flag=Fiesta[(i+city)%5];
                Triangle(flag,start,end,tip);
                Triangle(flag,start,tip,end);
                start=end;
            }
            produce=Finish("Open fruit stand");
            PaintWellbeing();
        }
    }
}
