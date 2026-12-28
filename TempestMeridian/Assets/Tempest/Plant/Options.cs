using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        string Controls()
        {
            string hand=career.LeftHand?"Pravá":"Levá",turn=career.LeftHand?"Levá":"Pravá";
            return "Drž úchop a pohni rukou. Další krok je na hodinkách.\n"+
                hand+" páčka   /   "+(career.Smooth?"chůze":"vychyl vpřed, namiř na zem a pusť")+"\n"+
                turn+" páčka otáčí. "+(career.LeftHand?"A   Přesun     X":"X   Přesun     A")+"   Ke stroji     B / Y   Tablet\n"+
                (career.RayControl?"Paprsek a spoušť fungují i na strojích.":"Tablet ovládej spouští. Stroje ovládej rukou.");
        }
        void MakeOptions()
        {
            buildingLayer=0;
            KeyAt(menu,88,-360,-202,224,70,"Pohodlí a VR",26);
            KeyAt(menu,202,-120,-202,224,70,"Výcvik ovladačů",26);
            KeyAt(menu,203,120,-202,224,70,"Trénink radaru",26);
            KeyAt(menu,204,360,-202,224,70,"Trénink oprav",26);
            buildingLayer=RepairPage;
            KeyAt(menu,205,-240,120,452,137,"Přepálená pojistka",33);
            KeyAt(menu,206,240,120,452,137,"Vybitá baterie",33);
            KeyAt(menu,207,-240,-43,452,137,"Přehřátí",33);
            KeyAt(menu,208,240,-43,452,137,"Vadný modul",33);
            buildingLayer=6;
            // Each column belongs to one physical room, with independent
            // facing positions to avoid requiring the player to spin in a chair.
            KeyAt(menu,70,-358,130,214,104,"Technika\nVodárna");
            KeyAt(menu,74,-358,7,214,104,"Rozvaděč");
            KeyAt(menu,71,-120,130,214,104,"Klima\nLaboratoř");
            KeyAt(menu,72,120,130,214,104,"Věž\nVýpusť");
            KeyAt(menu,75,120,7,214,104,"Radar");
            KeyAt(menu,76,358,130,214,104,"Obchod\nDílna");
            KeyAt(menu,73,-315,-137,299,95,"Město   /   Vstup",21);
            KeyAt(menu,77,0,-137,299,95,"Centrum",21);
            KeyAt(menu,78,315,-137,299,95,"Vyhlídka",21);
            KeyAt(menu,79,-120,7,214,104,"K úkolu");
            buildingLayer=7;
            KeyAt(menu,209,-322,139,304,78,"Vibrace",23);
            KeyAt(menu,210,0,139,304,78,"Hudba",23);
            KeyAt(menu,211,322,139,304,78,"Obraz",23);
            KeyAt(menu,80,-322,42,304,72,"Manipulace");
            KeyAt(menu,81,0,42,304,72,"Přesun");
            KeyAt(menu,212,322,42,304,72,"Paprsek",23);
            KeyAt(menu,82,-240,-47,454,72,"Ovladače");
            KeyAt(menu,83,240,-47,454,72,"Otočení");
            KeyAt(menu,84,-320,-144,286,70,"Níže");
            KeyAt(menu,85,0,-144,313,70,"Výchozí výška");
            KeyAt(menu,86,320,-144,286,70,"Výše");
        }
        bool Options(int id)
        {
            if(id==63||id==89){NextClue();refresh=0;return true;}
            if(id==65){OpenPage(0);return true;}
            if(id==87||id==88){OpenPage(id==87?6:7);return true;}
            if(id==79){ResumeTask();return true;}
            if(id>=70&&id<=78)
            {
                if(id==76&&trial.Over){VisitShop();return true;}
                OpenPage(-1);
                int zone=id>=77?3:id-70;
                Travel(zone);
                if(zone==3&&id!=79)town=id==77?1:id==78?2:0;
                return true;
            }
            switch(id)
            {
                case 210:
                    career.MusicLevel=(career.MusicLevel+1)%3;
                    sounds.SetMusic(career.MusicLevel);
                    break;
                case 211:
                    if(xr)career.FixedReach=!career.FixedReach;
                    else career.SteadyView=!career.SteadyView;
                    break;
                case 212:
                    career.RayControl=!career.RayControl;
                    foreach(var hand in hands)
                    {
                        hand.WaitRelease=true;
                        if(hand.Line)hand.Line.localScale=hand.Tip.localScale=Vector3.zero;
                    }
                    break;
                case 209:
                    career.Vibration=(career.Vibration+1)%3;
                    foreach(var hand in hands)
                    {
                        hand.CancelFeedback();
                        if(hand.Button==209)hand.Pulse(.38f,.06f);
                    }
                    break;
                case 80:career.Precise=!career.Precise;break;
                case 81:career.Smooth=!career.Smooth;CancelArc();ignoreStick=true;break;
                case 82:career.LeftHand=!career.LeftHand;CancelArc();ignoreStick=true;break;
                case 83:career.SmallTurns=!career.SmallTurns;break;
                case 84:case 85:case 86:
                    int previous=career.HeightOffset;
                    career.HeightOffset=id==85?0:Mathf.Clamp(previous+(id==84?-1:1),Career.MinHeightStep,Career.MaxHeightStep);
                    if(xr)
                    {
                        float applied=FittedOffset(feet.y-heightApplied);
                        Vector3 change=Vector3.up*(applied-heightApplied);
                        heightApplied=applied;
                        rig.position+=change;feet+=change;
                        if(instruments.CloseRadar)instruments.SetRadarReach(true,heightApplied+reachOffset);
                        FitGuide();
                    }
                    break;
                default:return false;
            }
            SaveProgress();refresh=0;return true;
        }
        bool ExtraPages()
        {
            switch(page)
            {
                case RepairPage:
                    Header("Trénink oprav");
                    footer.text="Vyber poruchu. Trénink je bez času a bodů.";
                    return true;
                case 6:
                    pageHead.text="Přesun po stanici";
                    copy.text="";
                    footer.text=Calibrating?"Nejdřív dokonči nebo přeskoč úvod.":xr?
                        "Výběr tě přenese před stroj. "+(career.LeftHand?"X":"A")+" tě přiblíží k ovladači.":"Technika a věž mají ovladače na obou stranách.";
                    return true;
                case 7:
                    pageHead.text="Pohodlí a ovládání ve VR";
                    copy.text="";
                    ChangeLabel(210,career.MusicLevel==0?"Hudba   /   Tiše":career.MusicLevel==1?"Hudba   /   Hlasitěji":"Hudba   /   Vypnuto");
                    ChangeLabel(211,xr?(career.FixedReach?"Dosah   /   Pevný":"Dosah   /   Auto"):
                        (career.SteadyView?"Otřes   /   Vypnuto":"Otřes   /   Zapnuto"));
                    ChangeLabel(209,career.Vibration==0?"Vibrace   /   Silné":career.Vibration==1?"Vibrace   /   Střední":"Vibrace   /   Vypnuto");
                    ChangeLabel(212,career.RayControl?"Stroje   /   S paprsky":"Stroje   /   Dotyk");
                    ChangeLabel(80,career.Precise?"Přesné zasouvání":"Přichycení dílů");
                    ChangeLabel(81,career.Smooth?"Plynulá chůze":"Teleport na podlahu");
                    ChangeLabel(82,career.LeftHand?"Pohyb pravou páčkou":"Pohyb levou páčkou");
                    ChangeLabel(83,career.SmallTurns?"Otáčení po 15°":"Otáčení po 30°");
                    ChangeLabel(84,career.HeightOffset==Career.MinHeightStep?"Minimum":"− 8 cm");
                    ChangeLabel(85,"Srovnat   /   "+career.HeightOffset*8+" cm");
                    ChangeLabel(86,career.HeightOffset==Career.MaxHeightStep?"Maximum":"+ 8 cm");
                    bool reachTip=hands[0].Button==211||hands[1].Button==211;
                    bool beamTip=hands[0].Button==212||hands[1].Button==212;
                    bool adjustingHeight=hands[0].Button>=84&&hands[0].Button<=86||hands[1].Button>=84&&hands[1].Button<=86;
                    footer.text=adjustingHeight?"Výška očí   −48 až +16 cm. Srovnat vrátí výchozí výšku.":beamTip?(career.RayControl?"Paprsky fungují na tabletu i u strojů.":"Paprsky fungují jen na tabletu."):
                        reachTip?(xr?"Auto přizpůsobí výšku a dosah při přiblížení.":"Krátké zatřesení při vypuštění počasí."):
                        hands[0].Button==80||hands[1].Button==80?
                        (career.Precise?"Díl pusť přesně v modrém kruhu.":"Když se ukáže zelená fajfka, pusť díl."):
                        xr?"Výška očí   −48 až +16 cm. Srovnat vrátí výchozí výšku.":"";

                    return true;
                default:return false;
            }
        }
    }
}
