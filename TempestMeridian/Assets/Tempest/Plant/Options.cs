using UnityEngine;
using static Tempest.RainTrial;

namespace Tempest
{
    public sealed partial class Station
    {
        int shiftCity;
        string Controls()
        {
            string hand=career.LeftHand?"Pravá":"Levá",turn=career.LeftHand?"Levá":"Pravá";
            return "Drž úchop nebo spoušť. Předměty ovládáš rukou i paprskem.\n"+
                hand+" páčka   /   "+(career.Smooth?"chůze":"vychyl vpřed, namiř na zem a pusť")+"\n"+
                turn+" páčka otáčí. "+(career.LeftHand?"A   Mapa     X":"X   Mapa     A")+"   Ke stroji     B / Y   Tablet\n"+
                "Menu    Nastavení     /     Na tablet sáhni prstem nebo namiř.";
        }
        void MakeOptions()
        {
            buildingLayer=0;
            KeyAt(menu,88,0,-203,471,60,"Pohodlí a VR",25);
            buildingLayer=6;
            // Each column belongs to one physical room, with independent
            // facing positions to avoid requiring the player to spin in a chair.
            KeyAt(menu,70,-358,130,214,104,"Technika\nVodárna");
            KeyAt(menu,74,-358,7,214,104,"Rozvaděč");
            KeyAt(menu,71,-120,130,214,104,"Klima\nLaboratoř");
            KeyAt(menu,72,120,130,214,104,"Věž\nVýpusť");
            KeyAt(menu,75,120,7,214,104,"Radar");
            KeyAt(menu,76,358,130,214,104,"Dílna\nZásilky");
            KeyAt(menu,73,-315,-137,299,95,"Město   /   Vstup",21);
            KeyAt(menu,77,0,-137,299,95,"Centrum",21);
            KeyAt(menu,78,315,-137,299,95,"Vyhlídka",21);
            KeyAt(menu,79,-120,7,214,104,"K úkolu");
            buildingLayer=7;
            KeyAt(menu,80,-240,42,454,72,"Manipulace");
            KeyAt(menu,81,240,42,454,72,"Přesun");
            KeyAt(menu,82,-240,-47,454,72,"Ovladače");
            KeyAt(menu,83,240,-47,454,72,"Otočení");
            KeyAt(menu,84,-320,-144,286,70,"Níže");
            KeyAt(menu,85,0,-144,313,70,"Výchozí výška");
            KeyAt(menu,86,320,-144,286,70,"Výše");
            buildingLayer=8;
            KeyAt(menu,92,-356,-45,227,71,"<   Město");
            KeyAt(menu,93,356,-45,227,71,"Město   >");
            KeyAt(menu,94,0,-45,449,71,"Spustit směnu");
            KeyAt(menu,95,-317,-166,302,86,"Zdroje",21);
            KeyAt(menu,96,0,-166,302,86,"Poruchy",21);
            KeyAt(menu,97,317,-166,302,86,"Příroda",21);
            buildingLayer=9;
            for(int i=0;i<10;i++)KeyAt(menu,i==9?119:100+i,(i%5-2)*192,i<5?-25:-121,180,83,"",22);
        }
        bool Options(int id)
        {
            if(id==63||id==89){OpenPage(-1);NextClue();return true;}
            if(id==64){shiftCity=level;OpenPage(8);return true;}
            if(id==65){OpenPage(9);return true;}
            if(id==87||id==88){OpenPage(id==87?6:7);return true;}
            if(id==79){ResumeTask();return true;}
            if(id>=70&&id<=78)
            {
                OpenPage(-1);
                int zone=id>=77?3:id-70;
                Travel(zone);
                if(zone==3&&id!=79)town=id==77?1:id==78?2:0;
                return true;
            }
            if(id==92||id==93){shiftCity=(shiftCity+(id==93?1:9))%10;refresh=0;return true;}
            if(id==94){training=0;Begin(true,shiftCity,-1,true);return true;}
            if(id>=100&&id<=108||id==119){PreviewCity(id==119?9:id-100);return true;}
            switch(id)
            {
                case 80:career.Precise=!career.Precise;break;
                case 81:career.Smooth=!career.Smooth;CancelArc();ignoreStick=true;break;
                case 82:career.LeftHand=!career.LeftHand;CancelArc();ignoreStick=true;break;
                case 83:career.SmallTurns=!career.SmallTurns;break;
                case 84:case 85:case 86:
                    int previous=career.HeightOffset;
                    career.HeightOffset=id==85?0:Mathf.Clamp(previous+(id==84?-1:1),-2,2);
                    if(xr)
                    {
                        Vector3 change=Vector3.up*((career.HeightOffset-previous)*.08f);
                        rig.position+=change;feet+=change;FitGuide();
                    }
                    break;
                case 95:career.Infinite=!career.Infinite;break;
                case 96:career.Protected=!career.Protected;break;
                case 97:career.Wild=!career.Wild;break;
                default:return false;
            }
            SaveProgress();refresh=0;return true;
        }
        bool ExtraPages()
        {
            switch(page)
            {
                case 6:
                    pageHead.text="Přesun po stanici";
                    copy.text="";
                    footer.text=Calibrating?"Nejdřív dokonči nebo přeskoč úvod.":xr?
                        "Výběr tě přenese před stroj. "+(career.LeftHand?"X":"A")+" tě přiblíží k ovladači.":"Technika a věž mají ovladače na obou stranách.";
                    return true;
                case 7:
                    pageHead.text="Pohodlí a ovládání ve VR";
                    copy.text="";
                    ChangeLabel(80,career.Precise?"Ruční manipulace":"Manipulace s asistencí");
                    ChangeLabel(81,career.Smooth?"Plynulá chůze":"Teleport na podlahu");
                    ChangeLabel(82,career.LeftHand?"Pohyb pravou páčkou":"Pohyb levou páčkou");
                    ChangeLabel(83,career.SmallTurns?"Otáčení po 15°":"Otáčení po 30°");
                    ChangeLabel(84,"− 8 cm");ChangeLabel(85,"Srovnat   /   "+career.HeightOffset*8+" cm");ChangeLabel(86,"+ 8 cm");
                    footer.text=career.Precise?"Otáčej a pumpuj ručně. Díly usazuj přesně.":"Ventily reagují i na stisk. Podrž pumpu. Díly se přichytí u cíle.";
                    return true;
                case 8:
                    pageHead.text="Krizová směna   /   "+Forecast.Cities[shiftCity];
                    copy.text="Tři životy. Udržuj správné počasí pět sekund.\nRekord   "+career.ShiftRecord+" bodů   •   "+career.ShiftBest+" zásahů\nSpodní tři volby platí jen pro volnou hru.";
                    ChangeLabel(95,career.Infinite?"Zdroje\nNeomezené":"Zdroje\nOmezené");
                    ChangeLabel(96,career.Protected?"Poruchy\nVypnuté":"Poruchy\nZapnuté");
                    ChangeLabel(97,career.Wild?"Přirozené počasí\nZapnuté":"Přirozené počasí\nVypnuté");
                    footer.text="Spodní tři volby platí pouze pro volnou hru.";
                    return true;
                case 9:
                    int count=0,total=0;
                    for(int i=0;i<10;i++)
                    {
                        int stars=0;for(int j=0;j<4;j++)stars+=career.Stars[i*4+j];
                        total+=stars;ChangeLabel(i==9?119:100+i,Forecast.Cities[i]+"\n"+stars+" / 12");
                    }
                    for(int j=0;j<8;j++)if(career.Has(j))count++;
                    pageHead.text="Síň úspěchů   /   Stanice "+career.Rank+" z 5";
                    copy.text="Mise   "+career.StarsCount+" ze 40     •     Hvězdy   "+total+" ze 120\nModuly   "+count+" z 8     •     Objevy   "+trial.Sim.Profile.Count+" z 30\nNejdelší série   "+career.ShiftBest+" zásahů";
                    footer.text="Vyber město pro mise nebo správu.";return true;
                default:return false;
            }
        }
    }
}
