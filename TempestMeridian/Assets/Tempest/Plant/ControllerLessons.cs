using UnityEngine;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
using UnityEngine.UI;

namespace Tempest
{
    // This practice panel consumes controller input before any world interactions.
    // It never starts a new trial or moves the player, even when opened mid-mission.
    public sealed partial class Station
    {
        const string LessonSeen="meridian.controllers.1";
        const int ControllerPage=20, LessonCount=8;
        bool ControllerLessonActive=>paused&&page==ControllerPage;
        int lessonStep,lessonBack,lessonHand=-1;
        float lessonHeight,lessonProgress;
        Quaternion lessonWrist;
        RectTransform lessonCard;
        Text lessonTitle,lessonAction;
        Image lessonMeter,lessonTrack;
        readonly Image[] lessonMarks=new Image[LessonCount];
        readonly Image[,] controls=new Image[2,5];
        readonly Text[] lessonSignals=new Text[2];
        readonly bool[] stickRelease=new bool[2];
        readonly bool[] lessonFaceDown=new bool[2];
        const string QuietBlue="83A6B8";

        void BuildControllerLessons()
        {
            lessonCard=Block(menu,0,0,1000,680);
            lessonCard.gameObject.SetActive(false);
            // Diagram coordinates match the mirrored thumbsticks and face buttons
            // of Touch and Touch Plus. The two hidden controls project out in profile.
            for(int i=0;i<2;i++)
            {
                int sign=i==0?-1:1;
                var figure=Block(lessonCard,sign*347,8,224,432);
                Fill(figure,0,-52,99,191,"A9C3D0",1,7);
                Fill(figure,0,-54,81,170,Steel,1,7);
                controls[i,0]=Fill(figure,0,137,92,42,QuietBlue,1,7);
                controls[i,1]=Fill(figure,-sign*55,-70,38,95,QuietBlue,1,7);
                Fill(figure,0,47,197,157,"A9C3D0",1,7);
                Fill(figure,0,47,180,141,"182E40",1,7);
                Fill(figure,sign*40,65,84,84,Ink,1,7);
                controls[i,2]=Fill(figure,sign*40,65,70,70,QuietBlue,1,7);
                Fill(figure,sign*40,65,42,42,Ink,1,7);
                controls[i,3]=Fill(figure,-sign*24,16,56,56,QuietBlue,1,7);
                controls[i,4]=Fill(figure,-sign*47,78,56,56,QuietBlue,1,7);
                Write(figure,-sign*24,16,48,48,33,i==0?"X":"A",Ink);
                Write(figure,-sign*47,78,48,48,33,i==0?"Y":"B",Ink);
                Fill(figure,0,-123,36,6,i==0?Aqua:Gold);
                lessonSignals[i]=Write(figure,0,-181,254,58,29,"");
            }
            lessonTitle=Write(lessonCard,0,137,460,68,46,"",Gold);
            lessonAction=Write(lessonCard,0,12,454,172,40,"");
            lessonTrack=Fill(lessonCard,0,-120,392,17,"243F52");
            lessonMeter=Fill(lessonCard,-196,-120,392,17,Mint);
            lessonMeter.rectTransform.pivot=new Vector2(0,.5f);
            for(int i=0;i<LessonCount;i++)lessonMarks[i]=Fill(lessonCard,(i-3.5f)*119,218,108,8,Steel);
            int previous=buildingLayer;
            buildingLayer=ControllerPage;
            KeyAt(menu,200,-240,-291,464,84,"Přeskočit výcvik",29);
            KeyAt(menu,201,240,-291,464,84,"Další krok",29);
            buildingLayer=previous;
        }

        void StartControllerLessons(bool replay)
        {
            if(ControllerLessonActive||!replay&&PlayerPrefs.GetInt(LessonSeen,0)!=0)return;
            lessonBack=paused?page:-1;
            lessonHand=-1;lessonStep=0;lessonProgress=0;
            padHand=null;holdPad=false;
            for(int i=0;i<2;i++)
            {
                var d=hands[i].Device;
                lessonFaceDown[i]=FacePressed(d,"primaryButton")||FacePressed(d,"secondaryButton");
            }
            OpenPage(ControllerPage);
            FitGuide();
        }

        static bool FacePressed(XRController d,string path)=>d!=null&&d.TryGetChildControl<ButtonControl>(path)?.isPressed==true;

        Vector2 FilterLessonStick(bool left,Vector2 stick)
        {
            int side=left?0:1;
            if(!stickRelease[side])return stick;
            if(stick.sqrMagnitude<.045f)stickRelease[side]=false;
            return Vector2.zero;
        }

        void LessonButton(int id)
        {
            if(!ControllerLessonActive)return;
            lessonHand=-1;lessonProgress=0;refresh=0;
            if(id==201&&++lessonStep<LessonCount)
            {
                sounds.Play("press");
                return;
            }
            if(xr)
            {
                if(!verification){PlayerPrefs.SetInt(LessonSeen,1);PlayerPrefs.Save();}
                for(int i=0;i<2;i++)
                {
                    var stick=hands[i].Device?.TryGetChildControl<Vector2Control>("thumbstick")?.ReadValue()??Vector2.zero;
                    stickRelease[i]=stick.sqrMagnitude>.045f;
                }
            }
            if(id==201)sounds.Play("success");
            OpenPage(lessonBack);
        }

        void ShowControllerLessons()
        {
            lessonCard.gameObject.SetActive(ControllerLessonActive);
            if(!ControllerLessonActive)return;
            Header("Ovladače    /    "+(lessonStep+1)+" z "+LessonCount);
            ChangeLabel(200,xr&&lessonStep<7?"Ukončit výcvik   B / Y":"Ukončit výcvik");
            ChangeLabel(201,lessonStep==7?"Hotovo":xr?"Vynechat krok":"Další krok");
            int move=career.LeftHand?1:0;
            int side=lessonStep==3||lessonStep==5?move:lessonStep==4||lessonStep==6?1-move:lessonHand;
            int hot=lessonStep switch {0=>0,1 or 2=>1,3 or 4=>2,5 or 6=>3,_=>4};
            for(int i=0;i<2;i++)
            {
                bool live=!xr||hands[i].Active;
                lessonSignals[i].text=(i==0?"Levá":"Pravá")+(live?"":" • bez signálu");
                lessonSignals[i].color=Hue(!live?"FFAC8B":i==0?Aqua:Gold);
                for(int j=0;j<5;j++)controls[i,j].color=Hue((side<0||side==i)&&j==hot?Gold:QuietBlue);
            }
            for(int i=0;i<LessonCount;i++)lessonMarks[i].color=Hue(i<lessonStep?Mint:i==lessonStep?Gold:Steel);
            bool moving=lessonStep==1||lessonStep==2;
            lessonTrack.enabled=lessonMeter.enabled=moving;
            lessonMeter.rectTransform.sizeDelta=new Vector2(392*lessonProgress,17);
            string hand=side==0?"levou":"pravou";
            (string title,string action)=lessonStep switch {
                0=>("Výběr","Ukazováčkem stiskni spoušť."),
                1=>("Páka",lessonHand<0?"Stiskni a drž boční úchop.":"Drž úchop a táhni dolů."),
                2=>("Ventil",lessonHand<0?"Stiskni a drž boční úchop.":"Otoč zápěstím doprava."),
                3=>(career.Smooth?"Chůze":"Teleport","Nakloň "+hand+" páčku dopředu."),
                4=>("Otočení","Nakloň "+hand+" páčku do strany."),
                5=>("Mapa stanice","Stiskni "+(side==0?"X":"A")+"."),
                6=>("Ke stroji","Stiskni "+(side==0?"X":"A")+"."),
                _=>("Tablet","Stiskni B nebo Y.")};
            lessonTitle.text=title;lessonAction.text=action;
        }

        void ReadLessonController(Hand h,XRController d,bool left,Ray ray)
        {
            int side=left?0:1;
            float trigger=d.TryGetChildControl<AxisControl>("trigger")?.ReadValue()??0;
            float grip=d.TryGetChildControl<AxisControl>("grip")?.ReadValue()??0;
            h.Glove?.Pose(grip,trigger,trial,"");
            bool select=!h.Down&&trigger>.55f;
            h.Down=trigger>.32f||grip>.32f;
            bool primary=FacePressed(d,"primaryButton"),secondary=FacePressed(d,"secondaryButton");
            bool tapped=!lessonFaceDown[side]&&(primary||secondary);
            lessonFaceDown[side]=primary||secondary;
            // Gesture practice must not tap a button when the gripping hand
            // passes through the display. A free index finger can still select it.
            if(grip<.2f&&trigger<.2f&&lessonHand<0&&!primary&&!secondary)
            {
                int before=lessonStep;
                TouchScreen(h,grip,trigger);
                if(!ControllerLessonActive||lessonStep!=before)return;
            }
            h.Button=FindButton(ray,out float distance);
            if(h.Button<0&&new Plane(-hud.forward,hud.position).Raycast(ray,out float plane))distance=plane;
            distance=Mathf.Clamp(distance,.01f,2.2f);
            var rot=Quaternion.LookRotation(ray.direction);
            h.Line.SetPositionAndRotation(ray.GetPoint(distance*.5f),rot);
            h.Line.localScale=new Vector3(.0017f,.0017f,distance);
            h.Tip.SetPositionAndRotation(ray.GetPoint(distance-.008f),rot);
            h.Tip.localScale=Vector3.one;
            if(tapped&&secondary||FacePressed(d,"menuButton")||select&&h.Button==200)
            {
                h.Pulse(.26f);LessonButton(lessonStep==7&&secondary?201:200);return;
            }
            var stick=d.TryGetChildControl<Vector2Control>("thumbstick")?.ReadValue()??Vector2.zero;
            bool motion=left!=career.LeftHand;
            if(lessonStep==1||lessonStep==2)
            {
                if(lessonHand>=0&&!hands[lessonHand].Active){lessonHand=-1;lessonProgress=0;}
                if(lessonHand<0&&grip>.58f)
                {
                    lessonHand=side;lessonHeight=h.Palm.y;lessonWrist=h.Grip.rotation;h.Pulse(.12f);
                }
                if(lessonHand==side)
                {
                    if(grip<.32f){lessonHand=-1;lessonProgress=0;}
                    else
                    {
                        Quaternion rel=Quaternion.Inverse(lessonWrist)*h.Grip.rotation;
                        float turn=-Mathf.DeltaAngle(0,2*Mathf.Atan2(rel.z,rel.w)*Mathf.Rad2Deg);
                        lessonProgress=Mathf.Clamp01(lessonStep==1?(lessonHeight-h.Palm.y)/.10f:turn/32);
                    }
                }
            }
            bool done=lessonStep switch {
                0=>select,1 or 2=>lessonHand==side&&lessonProgress>=1,
                3=>motion&&stick.y>.62f,4=>!motion&&Mathf.Abs(stick.x)>.62f,
                5=>motion&&tapped&&primary,6=>!motion&&tapped&&primary,_=>false};
            if(done||select&&h.Button==201){h.Pulse(.34f);LessonButton(201);}
        }
    }
}
