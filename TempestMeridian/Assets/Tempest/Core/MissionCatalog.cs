using static Tempest.Forecast;
using static Tempest.Phenomena;

namespace Tempest
{
    // One sustained weather condition. The same ranges drive the instruments,
    // the optional hints and success checks. Temperature is in °C, all other
    // controls in percent. A negative effect means local dial limits alone
    // define the weather, e.g. a 30–40 % breeze below gale strength.
    public sealed class WeatherStage
    {
        public readonly string Name;
        public readonly int Effect, Seconds;
        // A live leg couples one physical instrument to the active output.
        // A front can change the weather, never the position of a held handle.
        public readonly int LiveDial,FrontValue;
        public readonly string Signal;
        public readonly bool Stop, Dry, ProtectDam;
        readonly (int low,int high)[] limits;
        public WeatherStage(string name,int seconds,int effect=-1,
            (int,int)? t=null,(int,int)? h=null,(int,int)? c=null,(int,int)? w=null,(int,int)? e=null,
            bool dry=false,bool stop=false,bool protectDam=false,
            int live=-1,int front=-1,string signal=null)
        {
            Name=name;Seconds=seconds;Effect=effect;Dry=dry;Stop=stop;ProtectDam=protectDam;
            LiveDial=live;FrontValue=front;Signal=signal;
            limits=new[]{t??(-15,35),h??(0,100),c??(0,100),w??(0,100),e??(0,100)};
        }
        public bool Charged=>limits[Field].low>0;
        public bool Rainbow=>Effect==Bow || Effect==DoubleBow;

        public int Control(int[] dial)
        {
            for(int i=0;i<limits.Length;i++)
            {
                int value=i==Temp?Degrees(dial[i]):dial[i];
                if(value<limits[i].low||value>limits[i].high)
                    return i==Field?RainTrial.Charge:RainTrial.Heat+i;
            }
            if(Dry && dial[Humidity]>=60 && dial[Cloud]>=60)return RainTrial.Moisture;
            return -1;
        }
        public bool Meets(int[] live,int mask)=>
            Control(live)<0 && (Effect<0||Has(mask,Effect)) && (!ProtectDam||!Has(mask,Flood));

        // Normalised handle travel uses the same inclusive limits as Control.
        // Degrees() maps two adjacent dial values to the same temperature.
        public (int low,int high) DialBand(int control)
        {
            int index=control==RainTrial.Charge?Field:control-RainTrial.Heat;
            var (low,high)=limits[index];
            if(index==Humidity&&Dry)high=System.Math.Min(high,59);
            if(index==Temp)return ((low+15)*2,System.Math.Min(100,(high+15)*2+1));
            return (low,high);
        }

        public string Setting(int control)
        {
            int index=control==RainTrial.Charge?Field:control-RainTrial.Heat;
            var (low,high)=limits[index];
            if(index==Humidity&&Dry&&high>=60)high=59;
            string name=index switch {Temp=>"Teplota",Humidity=>"Vlhkost",Cloud=>"Mraky",Wind=>"Vítr",_=>"Náboj"};
            string value=low==high?low.ToString():
                low==(index==Temp?-15:0)?"do "+high:high==(index==Temp?35:100)?"od "+low:low+"–"+high;
            return name+"   /   "+value+(index==Temp?" °C":" %");
        }
        public float Thermostat
        {
            get
            {
                var (low,high)=limits[Temp];
                int degrees=low<=17&&high>=17?17:(low+high)/2;
                return (degrees+15)*.02f;
            }
        }
    }

    internal static class MissionCatalog
    {
        static WeatherStage Mild(int seconds,bool stop=false,bool dam=false)=>
            new WeatherStage("Mírný déšť",seconds,Rain,t:(1,35),h:(65,85),c:(65,85),w:(0,30),e:(0,45),stop:stop,protectDam:dam);
        static WeatherStage Rainfall(int seconds,bool stop=false)=>
            new WeatherStage("Déšť",seconds,Rain,t:(1,35),h:(60,100),c:(60,100),e:(0,45),stop:stop);
        static WeatherStage Sprinkle(int seconds)=>
            new WeatherStage("Mrholení",seconds,Drizzle,t:(1,35),h:(60,65),c:(60,70),w:(0,30));
        static WeatherStage Shower()=>
            new WeatherStage("Přeháňka",4,Showers,t:(1,35),h:(65,100),c:(65,100),w:(35,55),e:(0,35));
        static WeatherStage Sunny(int seconds)=>
            new WeatherStage("Slunečno",seconds,Clear,t:(10,35),c:(0,25));
        static WeatherStage Shade(int seconds)=>
            new WeatherStage("Zataženo",seconds,Overcast,h:(0,59),c:(65,100));
        static WeatherStage Rainbow()=>
            new WeatherStage("Slunce po dešti",1,Bow,t:(10,35),c:(0,25));
        static WeatherStage Thunder(int seconds,bool stop=false)=>
            new WeatherStage("Bouřka bez tornáda",seconds,Storm,t:(1,35),h:(60,100),c:(60,100),w:(45,80),e:(50,100),stop:stop);

        // Orders are saved by city * 5 + slot. Each site is a Front.Places index.
        internal static Order[] Create()=>new[]{

            // Porto Luma
            new Order("Záchrana úrody", 0, "Vysychá nám obilí, pošli mírný déšť.", "rain",
                "Při 90 % závlahy stáhni STOP.", "Zvedni teplotu nad nulu. Vlhkost i mraky nastav na 75 % a nech slabý vítr.",
                0, 150, 10, Rain, new WeatherStage("Závlaha do 90 %",5,Rain,t:(1,35),h:(70,85),c:(70,85),w:(0,50),e:(0,45),stop:true)),
            new Order("Slavnost v přístavu", 3, "Rozežeň mraky, ať můžeme zahájit slavnost.", "sun",
                "Udrž slunečno 8 sekund.", "Nastav aspoň 10 °C a stáhni oblačnost pod 25 %.",
                0, 120, 14, Clear, Sunny(8)),
            new Order("Roztoč lopatky", 1, "Potřebujeme vítr, než se rozsvítí lampy.", "wind",
                "Nech turbíny běžet 10 sekund bez deště.", "Nastav vítr na 70 % a stáhni vlhkost pod 60 %.",
                0, 150, 17, Gale, new WeatherStage("Silný vítr bez deště",10,Gale,w:(70,100),dry:true)),
            new Order("Stín pro plavce", 5, "Zastiň nám břeh, ale nech osušky suché.", "cloud",
                "Udrž zataženo bez deště 8 sekund.", "Zvedni oblačnost nad 65 % a nech vlhkost pod 60 %.",
                0, 140, 12, Overcast, Shade(8)),
            new Order("Duha nad loděmi", 4, "Ukážeš dětem po dešti duhu?", "bow",
                "Po krátkém dešti přivolej slunce.", "Nech dvě sekundy pršet. Pak stáhni mraky, zvedni teplotu nad 10 °C a znovu spusť stroj.",
                0, 190, 15, Bow, Rainfall(2), Rainbow()),

            // Bílý štít
            new Order("První prašan", 3, "Na sjezdovce nám chybí čerstvý sníh.", "snow",
                "Nech 10 sekund sněžit bez vánice.", "Ochlaď vzduch pod nulu, přidej vlhkost i mraky a zeslab vítr.",
                0, 160, 8, Snow, new WeatherStage("Sníh bez vánice",10,Snow,t:(-15,0),h:(60,100),c:(60,100),w:(0,64))),
            new Order("Poslední kabinka", 4, "Kabinka čeká nahoře, utiš prosím vítr.", "wind",
                "Udrž vítr do 10 % bez srážek 8 sekund.", "Stáhni vítr a oblačnost, potom znovu spusť stroj.",
                190, 180, 16, Clear, new WeatherStage("Sucho a vítr do 10 %",8,w:(0,10),dry:true)),
            new Order("Zrcadlo na ledě", 5, "Potřebujeme pevný led na první trénink.", "ice",
                "Nech kluziště 8 sekund promrzat.", "Sniž teplotu pod −9 °C a nech suchý vzduch s malou oblačností.",
                0, 175, 7, Ice, new WeatherStage("Zamrznutí",8,Ice,t:(-15,-9),h:(0,55),c:(0,45))),
            new Order("Bílé střechy", 1, "Pokryj střechy jinovatkou, ať máme co fotit.", "snow",
                "Vytvoř jinovatku na 6 sekund.", "Zkus −5 °C, vysokou vlhkost, málo mraků a slabý vítr.",
                0, 185, 8, Hoarfrost, new WeatherStage("Jinovatka",6,Hoarfrost,t:(-15,-3),h:(80,100),c:(0,35),w:(0,20))),
            new Order("Kruh kolem slunce", 2, "Rádi bychom z hřebene viděli sluneční halo.", "sun",
                "Vytvoř halo nad hřebenem.", "V mrazu nastav vlhkost kolem 50 % a oblačnost na 35 %.",
                0, 200, 11, Halo, new WeatherStage("Sluneční halo",2,Halo,t:(-15,0),h:(35,60),c:(25,45))),

            // Nova City
            new Order("Zahrady mezi domy", 0, "Nové sazenice potřebují jen jemně zalít.", "rain",
                "Udrž mrholení 8 sekund.", "Zkus 15 °C, vlhkost 60 %, mraky 65 % a slabý vítr.",
                0, 180, 9, Drizzle, Sprinkle(8)),
            new Order("Město v mlze", 1, "Natáčíme film, schovej patra věží v mlze.", "fog",
                "Zahal věže mlhou na 7 sekund.", "Ochlaď vzduch na 8 °C, zvyš vlhkost nad 85 % a nech vítr do 20 %. Mraky stačí na 40 %.",
                0, 200, 6, Fog, new WeatherStage("Mlha",7,Fog,t:(1,12),h:(85,100),c:(30,55),w:(0,20))),
            new Order("Ranní spoj", 3, "Déšť zatéká do metra, zastav ho prosím.", "sun",
                "Udrž sucho a jasnou oblohu 10 sekund.", "Sniž oblačnost na 20 %, nastav 15 °C a utiš vítr.",
                175, 205, 8, Clear, Sunny(10)),
            new Order("Tančící fontány", 5, "Potřebujeme dvě krátké přeháňky do rytmu fontán.", "rain",
                "Vytvoř dvě přeháňky po 4 sekundách s pauzou.", "Přidej vlhkost a mraky nad 65 % a vítr na 40 %. Mezi přeháňkami použij STOP.",
                0, 225, 17, Showers, new WeatherStage("První přeháňka",4,Showers,t:(1,35),h:(65,100),c:(65,100),w:(35,55),e:(0,35),stop:true), Shower()),
            new Order("Za světly bulváru", 4, "Na večerní závod potřebujeme suchou trať a mírný vítr.", "wind",
                "Udrž vítr na 30–40 % bez deště 12 sekund.", "Vlhkost i oblačnost drž pod 60 % a sniž náboj na nulu.",
                0, 195, 20, Gale, new WeatherStage("Sucho a vítr 30–40 %",12,w:(30,40),dry:true)),

            // Solis
            new Order("Start regaty", 4, "Pošli nám do plachet stálý vítr.", "wind",
                "Vítr 50–60 %. Před obratem ho za chodu ztiš.", "Začni na 50 %. Po signálu stáhni vítr na 30 %. Páku už netahej.",
                165, 210, 11, Gale,
                new WeatherStage("Start • vítr 50–60 %",6,w:(50,60),dry:true),
                new WeatherStage("Obrat • vítr 20–30 %",6,w:(20,30),dry:true,live:Wind,signal:"Obrat! Stáhni vítr na 20–30 %.")),
            new Order("Sluneční lázeň", 0, "Po chladném ránu už se chceme opalovat.", "sun",
                "Udrž slunečno při 22–28 °C po dobu 8 sekund.", "Zkus 25 °C a nejvýše čtvrtinovou oblačnost.",
                0, 185, 10, Clear, new WeatherStage("Slunce při 22–28 °C",8,Clear,t:(22,28),c:(0,25))),
            new Order("Sůl na prknech", 3, "Opláchni nám molo deštěm a pak ho vysuš.", "rain",
                "Po 5 sekundách deště přivolej suché vedro.", "Začni mírným deštěm. Pak nastav 30 °C, nízkou vlhkost a skoro jasnou oblohu.",
                0, 230, 14, Heat, Rainfall(5), new WeatherStage("Suché vedro",2,Heat,t:(30,35),h:(0,35),c:(0,25))),
            new Order("Oko hurikánu", 2, "Potřebujeme nad prázdnými útesy otestovat čidla v hurikánu.", "vortex",
                "Udrž hurikán 4 sekundy a zastav ho.", "Nastav 27 °C, vlhkost a mraky na 90 %, vítr na maximum a náboj na nulu.",
                0, 245, 13, Hurricane, new WeatherStage("Hurikán",4,Hurricane,t:(25,35),h:(85,100),c:(85,100),w:(90,100),e:(0,49),stop:true)),
            new Order("Dva oblouky", 5, "V laguně jsme ještě dvojitou duhu neviděli.", "bow",
                "Vytvoř dvojitou duhu.", "Po krátkém dešti stáhni mraky pod 10 % a vrať slunce.",
                0, 240, 15, DoubleBow, Rainfall(2), new WeatherStage("Dvojitá duha",1,DoubleBow,t:(10,35),c:(0,10))),

            // Borov
            new Order("Jiskra v lese", 1, "V lese doutná jehličí, rychle nám pomoz deštěm.", "rain",
                "Nech 10 sekund mírně pršet bez blesků.", "Zvol vlhkost a mraky kolem 75 %, slabý vítr a nulový náboj.",
                155, 235, 16, Rain, Mild(10)),
            new Order("Suchá prkna", 0, "Potřebujeme vysušit várku řeziva.", "sun",
                "Nejdřív vysuš povrch, pak sniž vlhkost za chodu.", "Nastav 33 °C, vlhkost 25 % a málo mraků. Po změně sniž vlhkost na 10 %.",
                0, 215, 13, Heat,
                new WeatherStage("Vedro • vlhkost 20–30 %",5,Heat,t:(30,35),h:(20,30),c:(0,25)),
                new WeatherStage("Vlhkost do 10 %",5,Heat,t:(30,35),h:(0,10),c:(0,25),live:Humidity,front:65,signal:"Vlhký vzduch! Stáhni vlhkost na 10 %.")),
            new Order("Světla na kolejích", 3, "V mlze nevidíme návěstidla, vyčisti nám vzduch.", "wind",
                "Rozpusť mlhu a udrž 8 sekund jasno s větrem na 30 %.", "Sniž vlhkost, uber oblačnost a nastav aspoň 10 °C.",
                155, 220, 7, Clear, new WeatherStage("Jasno a vítr 30 %",8,Clear,t:(10,35),c:(0,25),w:(30,30))),
            new Order("Sběrači hub", 2, "Dopřej podhoubí vláhu a pak trochu stínu.", "cloud",
                "Po 5 sekundách mrholení nech 6 sekund zataženo.", "Začni na 60 % vlhkosti a 65 % mraků. Potom uber pouze vlhkost.",
                0, 235, 11, Overcast, Sprinkle(5), Shade(6)),
            new Order("Padající hvězdy", 5, "Dnes spíme pod širákem, odkryj nám hvězdy.", "stars",
                "Odhal meteorický roj nad jezerem.", "Stáhni oblačnost na 10 % a vítr na první stupeň.",
                0, 255, 23, Meteors, new WeatherStage("Meteorický roj",2,Meteors,c:(0,10),w:(0,15))),

            // Green Valley
            new Order("Kapky v trávě", 2, "Potřebujeme ranní rosu pro čerstvě osetou louku.", "rain",
                "Nech na pastvinách vzniknout rosu.", "Zvol 12 °C, vysokou vlhkost, slabý vítr a téměř jasnou oblohu.",
                0, 220, 6, Dew, new WeatherStage("Ranní rosa",2,Dew,t:(5,17),h:(75,100),c:(0,25),w:(0,15))),
            new Order("Poslední pytel", 1, "Do odjezdu vozu musíme ještě domlít mouku.", "wind",
                "Roztoč mlýn větrem na 70–80 %. Hlídej poryvy.", "Nech sucho. Až přijde poryv, za chodu sniž vítr na 40–50 %.",
                150, 240, 9, Gale,
                new WeatherStage("Mlýn • vítr 70–80 %",6,Gale,w:(70,80),dry:true),
                new WeatherStage("Brzdi • vítr 40–50 %",6,w:(40,50),dry:true,live:Wind,front:100,signal:"Poryv! Zpomal mlýn na 40–50 %.")),
            new Order("Seno pod střechu", 3, "Dopřej nám chvíli slunce bez větru na svoz sena.", "sun",
                "Udrž jasno a úplné bezvětří 12 sekund.", "Zvedni teplotu nad 10 °C a stáhni mraky i vítr na minimum.",
                145, 230, 14, Clear, new WeatherStage("Jasno a bezvětří",12,Clear,t:(10,35),c:(0,25),w:(0,0))),
            new Order("Plný rybník", 5, "Doplň rybník, ale nepřelij hráz.", "rain",
                "Udrž mírný déšť 9 sekund bez povodně a stáhni STOP.", "Nastav vlhkost i mraky na 70 % a hlídej čas deště.",
                0, 245, 11, Rain, Mild(9,stop:true,dam:true)),
            new Order("Zkouška sítí", 0, "Otestuj naše ochranné sítě krátkým krupobitím.", "ice",
                "Vytvoř kroupy na 3 sekundy a potom vyjasni.", "Zkus 5 °C, vlhkost a mraky na 80 %, vítr na 50 %. Potom vrať slunce.",
                0, 265, 15, Hail, new WeatherStage("Kroupy",3,Hail,t:(1,9),h:(80,100),c:(80,100),w:(50,100)), Sunny(2)),

            // Aridia
            new Order("Prach na panelech", 1, "Omyj panely a vrať nám plný sluneční svit.", "sun",
                "Po 4 sekundách deště udrž jasno 8 sekund.", "Nejdřív déšť bez větru. Potom stáhni mraky pod 10 % a nastav 25 °C.",
                140, 250, 10, Clear, Rainfall(4), Sunny(8)),
            new Order("Stín pro karavanu", 4, "Naše karavana potřebuje chládek bez deště.", "cloud",
                "Začni v polostínu při 15–22 °C. Pak přidej mraky.", "Začni s mraky na 70 % a vlhkostí pod 60 %. Za chodu zvedni oblačnost na 90 %.",
                0, 230, 13, Overcast,
                new WeatherStage("Polostín • mraky 65–75 %",6,Overcast,t:(15,22),h:(0,59),c:(65,75)),
                new WeatherStage("Stín • mraky od 90 %",6,Overcast,t:(15,22),h:(0,59),c:(90,100),live:Cloud,front:35,signal:"Mraky se trhají! Zvedni oblačnost na 90 %.")),
            new Order("Ztracená cesta", 0, "Zastav písečnou bouři, ať najdeme cestu domů.", "wind",
                "Utiš vítr na 10 % a udrž jasno 10 sekund.", "Zchlaď vzduch pod 25 °C a stáhni vítr i mraky.",
                130, 260, 16, Clear, new WeatherStage("Jasno a vítr do 10 %",10,Clear,t:(10,35),c:(0,25),w:(0,10))),
            new Order("Nabité mraky", 2, "Při měření suché bouřky nám nesmí zmoknout přístroje.", "bolt",
                "Vyvolej suchou bouřku na 5 sekund.", "Zapoj cívky. Zkus 20 °C, vlhkost 30 %, mraky 70 %, vítr 50 % a náboj 75 %.",
                0, 275, 19, DryStorm, new WeatherStage("Suchá bouřka",5,DryStorm,t:(15,35),h:(0,35),c:(65,100),w:(45,100),e:(70,100))),
            new Order("Déšť pro studnu", 5, "Prosím o dvě malé dávky deště pro naši studnu.", "rain",
                "Nech dvakrát 5 sekund pršet s přestávkou bez srážek.", "Na začátku i po pauze zkus 70 % vlhkosti a oblačnosti. Mezitím zatáhni za STOP.",
                0, 255, 10, Rain, Rainfall(5,stop:true), Rainfall(5)),

            // Iron District
            new Order("Přehřáté hutě", 2, "Zchlaď rozpálený areál, ať stihneme další směnu.", "rain",
                "Nech 9 sekund pršet při 10–15 °C bez blesků.", "Nastav 12 °C, slabý vítr, mírný déšť a vypni náboj.",
                130, 255, 14, Rain, new WeatherStage("Déšť při 10–15 °C",9,Rain,t:(10,15),h:(60,100),c:(60,100),e:(0,45))),
            new Order("Rozfoukej kouř", 3, "Potřebujeme odvětrat kouř od vysokých komínů.", "wind",
                "Rozfoukej kouř, potom za chodu utiš vítr.", "Nech sucho a zvedni vítr na 80 %. Až se kouř rozplyne, stáhni ho na 10 %.",
                125, 265, 12, Gale,
                new WeatherStage("Silný suchý vítr",8,Gale,w:(70,100),dry:true),
                new WeatherStage("Vítr do 10 %",6,w:(0,10),dry:true,live:Wind,signal:"Kouř je pryč. Stáhni vítr do 10 %.")),
            new Order("Mrazírny", 0, "Než opravíme chlazení, potřebujeme suchý mráz.", "ice",
                "Udrž mráz pod −9 °C bez sněžení 10 sekund.", "Stáhni vlhkost pod 50 % a oblačnost pod 40 %.",
                0, 235, 18, Ice, new WeatherStage("Suchý mráz pod −9 °C",10,t:(-15,-10),dry:true)),
            new Order("Zkouška svodů", 5, "Vyzkoušej naše hromosvody v krátké bouřce.", "bolt",
                "Udrž bouřku 6 sekund bez tornáda, pak ji zastav.", "Zapoj cívky, nastav déšť, vítr na 60 % a náboj na 70 %.",
                0, 285, 17, Storm, Thunder(6,stop:true)),
            new Order("Světlo nad kolejemi", 4, "Chceme zachytit kulový blesk nad prázdnou vlečkou.", "bolt",
                "Vyvolej kulový blesk.", "Nech pršet při větru na 50 % a zvedni náboj alespoň na 90 %.",
                0, 300, 22, BallLightning, new WeatherStage("Kulový blesk",2,BallLightning,t:(1,35),h:(65,100),c:(65,100),w:(45,60),e:(90,100))),

            // Polaris
            new Order("Návrat hlídky", 0, "Zastav vánici, ať se hlídka dostane do tábora.", "snow",
                "Ztiš vítr a udrž suchý mráz 10 sekund.", "Zkus −5 °C, vítr do 10 % a mraky do 20 %.",
                125, 275, 8, Snow, new WeatherStage("Suchý mráz a klid",10,t:(-15,-1),w:(0,10),dry:true)),
            new Order("Ledový most", 5, "Potřebujeme, aby průliv mezi krami znovu zamrzl.", "ice",
                "Zmraz hladinu se slabým větrem. Pak ho zastav.", "Nastav −11 °C, suchý vzduch a vítr na 30 %. Jakmile se objeví led, stáhni vítr na nulu.",
                120, 290, 11, Ice,
                new WeatherStage("Mráz • vítr 20–30 %",7,Ice,t:(-15,-9),h:(0,55),c:(0,45),w:(20,30)),
                new WeatherStage("Led • bezvětří",7,Ice,t:(-15,-9),h:(0,55),c:(0,45),w:(0,0),live:Wind,front:60,signal:"Led praská! Stáhni vítr na nulu.")),
            new Order("Ztracený signál", 1, "Potřebujeme jasný výhled na družici.", "stars",
                "Za bezvětří dvakrát pročisti oblohu pro družici.", "Nastav 15 °C, vítr na nulu a mraky na 20 %. Při výpadku signálu stáhni mraky na 5 %.",
                115, 270, 22, Clear,
                new WeatherStage("Bezvětří • mraky 15–25 %",6,Clear,t:(10,35),c:(15,25),w:(0,0)),
                new WeatherStage("Mraky do 10 %",6,Clear,t:(10,35),c:(0,10),w:(0,0),live:Cloud,front:85,signal:"Signál slábne! Stáhni mraky pod 10 %.")),
            new Order("Zátěžová zkouška", 2, "Ověř odolnost meteorologické sondy ve vánici.", "snow",
                "Po 5 sekundách vánice přejdi na klidné sněžení.", "Při mrazu zvedni vlhkost a mraky nad 65 %. Nejdřív nastav vítr na 70 %, potom ho utiš.",
                0, 295, 13, Blizzard, new WeatherStage("Vánice",5,Blizzard,t:(-15,0),h:(60,100),c:(60,100),w:(65,100)), new WeatherStage("Sníh • vítr do 20 %",3,Snow,t:(-15,0),h:(60,100),c:(60,100),w:(0,20),live:Wind,signal:"Sonda drží. Za chodu ztiš vítr na 20 %.")),
            new Order("Zelená obloha", 4, "Rozsviť nám nad základnou polární záři.", "stars",
                "Vyvolej polární záři.", "Zapoj cívky, ochlaď vzduch pod −5 °C, stáhni oblačnost a zvedni náboj nad 55 %.",
                0, 320, 23, Aurora, new WeatherStage("Polární záře",2,Aurora,t:(-15,-5),c:(0,25),e:(55,100))),

            // Vulkan
            new Order("Čistý vzduch", 4, "Prach se dostává do stanice, spláchni ho deštěm.", "rain",
                "Nech 10 sekund mírně pršet, potom zastav srážky.", "Zvol 18 °C, vlhkost i mraky na 75 % a slabý vítr.",
                115, 280, 8, Rain, Mild(10,stop:true)),
            new Order("Odběr popela", 3, "Potřebujeme krátký oblak popela pro odběr vzorků.", "cloud",
                "Vyvolej sopečný popel na 4 sekundy a utiš vítr.", "Nastav přes 30 °C, vlhkost pod 30 %, mraky na 50 % a vítr na 40 %.",
                0, 305, 15, Ash, new WeatherStage("Sopečný popel",4,Ash,t:(30,35),h:(0,30),c:(45,100),w:(35,65)), new WeatherStage("Vítr do 10 %",2,w:(0,10),live:Wind,signal:"Vzorek odebrán. Stáhni vítr na 10 %.")),
            new Order("Vítr v kaldeře", 2, "Otestuj kotvení sondy v tornádu uvnitř kaldery.", "vortex",
                "Udrž tornádo v kaldeře 4 sekundy a stáhni STOP.", "Zapoj rotor i cívky. Spusť déšť s větrem na 90 % a nábojem 85 %.",
                150, 350, 13, Tornado, new WeatherStage("Tornádo v kaldeře",4,Tornado,t:(1,35),h:(60,100),c:(60,100),w:(85,100),e:(80,100),stop:true)),
            new Order("Čelo bouře", 1, "Chceme změřit supercelu nad lávovým polem.", "bolt",
                "Udrž supercelu 5 sekund bez tornáda.", "Zvol 18 °C, vlhkost a mraky na 80 %, vítr na 70 % a náboj 85 %.",
                125, 325, 17, Supercell, new WeatherStage("Supercela",5,Supercell,t:(12,35),h:(80,100),c:(80,100),w:(65,80),e:(80,100))),
            new Order("Barvy nad pramenem", 5, "Vrať po bouřce k prameni klid a duhu.", "bow",
                "Přejdi z bouřky přes mírný déšť ke slunci a duze.", "Spusť bouřku, vypni náboj a ztiš vítr. Po 2 sekundách mírného deště vyjasni.",
                0, 365, 14, Bow, Thunder(2), Mild(2), Rainbow()),
        };
    }
}
