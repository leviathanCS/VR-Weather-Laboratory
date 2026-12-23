# Weather Lab VR 0.5.0 • Náměstí Republiky

[Spuštění projektu](../README.md#práce-v-unity) · [Ovládání](Station.md) · [Protokol testů](Version050-QA.txt) · [Podklady a licence](ThirdPartyAssets.md) · [Předchozí verze](Version040.md)

## První spuštění po stažení

1. Pokud máš vlastní rozpracované změny, ulož je nejprve na své větvi. V čisté kopii z GitHubu přepni na `main` příkazem `git switch main` a aktualizuj ji pomocí `git pull --ff-only origin main`. Jestli Git hlásí rozdílnou historii, zachovej svoji kopii a stáhni aktuální projekt do nové složky.
2. V Unity Hub přidej kořen projektu a otevři ho v Unity **6000.3.31f1**. Při prvním otevření nech doběhnout import balíčků. Herní data jsou v repozitáři včetně souborů `.meta`. Pro běžnou práci není potřeba Python, účet u poskytovatele map ani vlastní stažení modelů.
3. Otevři `Assets/WeatherLab/Scenes/Game/Station.unity` a stiskni **Play**. Stanice a město vznikají za běhu. Pro samostatnou hru na PC nastav Windows x64 a vyber **Weather Lab → Run 03 → Desktop**. Spusť `Builds/v0.5.0/Desktop/WeatherLab.exe`. Název nabídky Run 03 zůstává stejný.
4. Pro další vývoj si z aktuálního `main` vytvoř vlastní větev, například `git switch -c feature/ulice`. Při změnách v Unity ulož i nové soubory `.meta`. Složky `Library` a `Builds` zůstávají na počítači.

## Co zkontrolovat ve hře

| Postup na Windows | Co má být vidět |
| --- | --- |
| Zvol profil **PCVR High**, vstup do stanice a stiskni **V**. | Katedrála má věžní hodiny, členěná okna, kamenný povrch a portál. Domy kolem náměstí mají barevné omítky, výlohy a střechy. |
| Přijdi k oknu, podívej se dolů a chvíli počkej. | Na jižní straně projíždí tramvaj pod vedením. Vedle stánků a kavárenských zahrádek jsou stromy, lampy a lavičky. |
| Přepínej pomocí **1–4** denní dobu. | Přes den se posouvají stíny budov. Za tmy svítí okna a lampy a ubývá chodců. |
| Stiskni **T** pro déšť, potom **C** pro vyjasnění. | Dlažba během deště tmavne, na povrchu přibývají odlesky a chodci používají deštníky. |
| Klávesou **F** otevři tablet a na záložce **Stanice** změň výhled na jezero a zpět. | Počasí a stav zásobníku se při přepnutí zachovají. |

### Srovnání se starší mapou

Po stažení otevři místně [Compare050.html](Compare050.html) v prohlížeči. Přepínej pět pohledů a táhni dělicí čáru. Na GitHubu lze obě verze porovnat přímo v tabulce.

| 0.4.0 | 0.5.0 |
| --- | --- |
| ![Původní výhled](Preview/v040/Namesti.png) | ![Nové stíny, zdivo a fasády](Preview/v050/Namesti.png) |
| ![Původní koleje](Preview/v040/Doprava.png) | ![Koleje, tržnice a vedení](Preview/v050/Doprava.png) |
| ![Původní déšť](Preview/v040/DestNaNamesti.png) | ![Mokrá dlažba](Preview/v050/DestNaNamesti.png) |
| ![Původní noc](Preview/v040/08b-Night.png) | ![Nové noční osvětlení](Preview/v050/08b-Night.png) |

[Detail katedrály](Preview/v050/Katedrala.png) · [Pohled do laboratoře](Preview/v050/Interier.png) · [Kontrolní pohled z výšky](Preview/v050/Nadhled.png)

Letecký pohled slouží ke kontrole pokrytí mapy. Při hraní zůstává hráč ve stanici. Za okrajem výřezu už chybí podrobná zástavba. Tvary budov vycházejí z dat města Plzně z roku 2024, ulice a koleje z OpenStreetMap. Vzhled výloh, fasád, vybavení náměstí a provoz jsou ilustrační. Snímek z Google Earth sloužil jako vizuální předloha.

## Kde upravit mapu

Soubory hry najdeš v [Assets/WeatherLab/Station](../Assets/WeatherLab/Station).

| Soubor | Odpovědnost |
| --- | --- |
| [StationDemo.cs](../Assets/WeatherLab/Station/StationDemo.cs) | Vytvoří samostatný materiál města, načte textury, nastaví světlo a předá počasí. V režimu snímání obsahuje také polohy kamer. |
| [Plzen.cs](../Assets/WeatherLab/Station/Plzen.cs) | Načte geometrii budov, sestaví komunikace, koleje a orientační body. Řídí pohyb aut, chodců a tramvají. |
| [SquareDetails.cs](../Assets/WeatherLab/Station/SquareDetails.cs) | Druhá část třídy Plzen. Doplňuje architekturu katedrály, mobiliář, tržnici, zahrádky a sdílené modely. |
| [Observatory.shader](../Assets/WeatherLab/Station/Resources/Observatory.shader) a [CityLighting.hlsl](../Assets/WeatherLab/Station/Resources/CityLighting.hlsl) | Varianta WL_CITY vybírá podle typu povrchu dlažbu, pískovec, omítku a dva druhy krytiny. Počítá vlhkost, sníh, dohlednost a noční světlo. |
| [RoomSun.cs](../Assets/WeatherLab/Station/RoomSun.cs) | Interiér a město mají samostatné mapy stínů. Na Windows bez aktivního VR má město při profilu Medium rozlišení 1536 × 1536, při High a Ultra 2048 × 2048. Nižší profily, aktivní VR a Android tuto mapu stínů nepoužívají. |
| [StationBuild.cs](../Assets/WeatherLab/Editor/StationBuild.cs) | Příkaz Desktop nastaví verzi 0.5.0 a po sestavení obnoví původní konfiguraci editoru. |

### Obnova dat při úpravě podkladů

Pouze při změně zdrojových dat pracuj v samostatné větvi. [Přehled licencí](ThirdPartyAssets.md) obsahuje odkazy, formát a souřadnice výřezu. Oba skripty přepisují výsledky přímo v `Assets/WeatherLab/Station/Resources`.

- [ImportSquare.py](../Tools/ImportSquare.py) potřebuje pracovní složku s `shapes/` a `square.osm` a knihovny NumPy, pyproj, pyshp a mapbox-earcut. V této verzi obsahuje `CityShells.bytes` 135 468 trojúhelníků včetně fasádních detailů. Po změně dat prověř návaznost tras v `CityRoutes.csv`, protože výběr segmentů závisí na pořadí zdrojových prvků.
- [ImportStreetProps.py](../Tools/ImportStreetProps.py) převádí dva modely glTF s binárními daty pomocí NumPy a fast-simplification. Výsledkem je `StreetTree.bytes` s 2 857 a `Lamp.bytes` s 1 216 trojúhelníky. Na mobilu se používá jednodušší geometrie. Podrobnost modelů závisí i na platformě, samotná volba profilu Quest na notebooku mobilní sestavení nenahradí.

## Opakování kontrol

Ve složce sestavené hry na Windows spusť v PowerShellu každý krok zvlášť. Před dalším krokem počkej na ukončení hry.

```powershell
.\WeatherLab.exe -force-d3d11 -screen-fullscreen 0 -screen-width 1440 -screen-height 810 -qaRun03 -qaRender -logFile desktop.log
.\WeatherLab.exe -force-d3d11 -screen-fullscreen 0 -screen-width 1440 -screen-height 810 -qaXrInputs -qaRender -logFile xr.log
.\WeatherLab.exe -batchmode -force-d3d11 -stationCapture -logFile photos.log
```

Hledej `WL03 DONE failures=0`, `WL03 XR DONE failures=0` a `Station capture complete`. Snímky vzniknou v sousední složce `Preview`. Porovnej je s obrázky nahoře, protože automatické kontroly samy nepoznají chybné umístění výloh nebo chybějící detail věže.

**Výsledek 0.5.0 na Windows** — 40 ze 40 herních kontrol a 10 z 10 kontrol se simulovanými VR ovladači. [Výpis testů](Version050-QA.txt) zachycuje běh na notebooku s limitem 90 FPS a vykreslováním do textury. Čas GPU nebyl dostupný. Hodnoty z profilů Quest na PC nevypovídají o výkonu headsetu.

**Zbývá ověřit na hardwaru** — sestavení této verze pro Android a PCVR, viditelnost povrchů v obou očích, čitelnost tabletu, dosah na ovládání a plynulost při bouřce. Na Questu 2 po zahřátí porovnej časy CPU a GPU s rozpočtem 13,89 ms na snímek při 72 Hz. Zaznamenej počet vynechaných snímků a použitý profil.
