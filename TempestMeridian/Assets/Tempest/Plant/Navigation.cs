using UnityEngine;
using UnityEngine.UI;

namespace Tempest
{
    public sealed partial class Station
    {
        const int ToolsPage=17,Technology=18;
        static readonly int[] TabId={18,21,170,110,169};
        static readonly string[] TabName={"Úkol","Mise","Město","Deník","Další"};
        static readonly string[] TabColor={Aqua,Gold,Mint,"FFD29D","ABC9FF"};
        int ActiveTab=>page==Home||page==5?18:page==Region||page==ConfirmSwitch&&pendingJob>=0?21:
            page==CityInfo||page==Technology||page==4||page==CityChoice||page==ConfirmSwitch?170:page==Journal||page==Decision?110:169;
        void BuildTabs()
        {
            buildingLayer=-2;
            KeyAt(menu,5,392,292,170,78,"Zavřít",28);
            for(int i=0;i<5;i++)
            {
                int x=(i-2)*194;
                var label=KeyAt(menu,TabId[i],x,-291,182,88,TabName[i],30);
                label.rectTransform.anchoredPosition+=Vector2.right*21;
                label.rectTransform.sizeDelta=new Vector2(118,58);
                var t=Block(menu,x-56,-291,48,48);
                string color=TabColor[i];
                void Line(int ax,int ay,int bx,int by,int w=4)
                {
                    Vector2 v=new Vector2(bx-ax,by-ay);
                    var img=Fill(t,(ax+bx)*.5f,(ay+by)*.5f,v.magnitude+1,w,color);
                    img.rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(v.y,v.x)*Mathf.Rad2Deg);
                }
                switch(i)
                {
                    case 0:
                        Line(-18,10,0,19);Line(0,19,18,10);Line(18,10,18,-10);Line(18,-10,0,-19);
                        Line(0,-19,-18,-10);Line(-18,-10,-18,10);Line(-6,0,-1,-5);Line(-1,-5,8,6);break;
                    case 1:
                        for(int y=-13;y<=13;y+=13){Line(-17,y,-12,y,6);Line(-6,y,18,y);}break;
                    case 2:
                        Line(-18,-17,18,-17);
                        for(int q=-1;q<=1;q++)Line(13*q,-15,13*q,q==0?18:q==1?7:2,9);
                        break;
                    case 3:
                        Line(-16,-17,16,-17);Line(-16,17,16,17);Line(-15,-17,-15,17);
                        Line(15,-17,15,17);Line(-6,6,8,6);Line(-6,-4,4,-4);break;
                    default:for(int q=-1;q<=1;q++)Fill(t,15*q,0,8,8,color);break;
                }
            }
            unread=Fill(menu,269,-263,14,14,Gold);
            buildingLayer=ToolsPage;
            int[] ids={87,24,22,23,182,20};
            string[] labels={"Přesun po stanici","Mapa regionů","Atlas počasí","Továrna","Technologie","Manuál a nastavení"};
            for(int i=0;i<6;i++)KeyAt(menu,ids[i],i%2==0?-243:243,148-148*(i/2),466,130,labels[i],33);
        }
        bool TabStyle(Key k,bool hover)
        {
            if(k.layer==-2&&k.id!=5)
            {
                bool active=k.id==ActiveTab;
                k.text.color=Hue(active?Aqua:White);
                k.bg.color=Hue(hover?"395F73":active?"1C475B":"172D3B");
                return true;
            }
            if(k.id==180||k.id==181||k.id==171||k.id==172||k.id==182&&page==CityInfo||k.id>=190&&k.id<=194)
            {
                bool primary=k.id==180||k.id==181;
                bool selected=k.id==171&&!storyMode||k.id==172&&storyMode||k.id>=190&&k.id-190==metricFocus;
                k.bg.color=Hue(hover?primary?White:"355569":primary?Mint:selected?"215063":"19313E");
                k.text.color=Hue(primary?Ink:selected?Aqua:White);return true;
            }
            return false;
        }
        void Header(string title,float width=750)
        {
            pageHead.alignment=TextAnchor.MiddleLeft;
            pageHead.rectTransform.sizeDelta=new Vector2(width,75);
            pageHead.rectTransform.anchoredPosition=new Vector2(-476+width*.5f,290);
            pageHead.text=title;
        }
    }
}
