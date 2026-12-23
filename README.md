# Weather Lab VR • Stanice Aurora 07

Meteorologická stanice nad 3D výřezem centra Plzně a procedurálně generovaným jezerem. Jedna scéna pro Windows, OpenXR a samostatný Quest 2/3. Projekt používá Unity **6000.3.31f1**, URP, Input System a OpenXR.

**[Ovládání a prezentace](Docs/Station.md)** · [Historie úprav](CHANGELOG.md) · [Dokumentace a testy 0.5.0](Docs/Version050.md) · [Licence](Docs/ThirdPartyAssets.md)

![Pohled do stanice a na plzeňské náměstí](Docs/Preview/v050/Interier.png)

[Úvodní obrazovka](Docs/Preview/v040/01-Menu.png) · [Detail tabletu](Docs/Preview/v040/04-Tablet.png) · [Ovládání v simulaci VR](Docs/Preview/v040/12-TabletVR.png) · [Bouřka nad Plzní](Docs/Preview/v040/08-Storm.png)

## Verze 0.5.0 pro Windows

**[První spuštění po stažení a přehled změn](Docs/Version050.md)** · [Porovnání grafiky 0.4.0 a 0.5.0](Docs/Version050.md#srovnání-se-starší-mapou) · [Výpis testů](Docs/Version050-QA.txt)

[Výhled z okna](Docs/Preview/v050/Namesti.png) · [Detail katedrály](Docs/Preview/v050/Katedrala.png) · [Celé náměstí z testovací kamery](Docs/Preview/v050/Nadhled.png)

Pro pohled na celou katedrálu stiskni **V**. Když dojdeš k oknu a podíváš se dolů, uvidíš tržnici a tramvaje. V nastavení vyber **PCVR Medium** nebo vyšší profil pro stíny okolních budov. Při aktivním VR a na Androidu se tato mapa stínů nevytváří.

Výřez zahrnuje 454 identifikátorů budov z městského modelu. Okna, obchody, zahrádky a vybavení náměstí jsou ilustrační. Snímky vznikly v sestavení pro Windows příkazem `WeatherLab.exe -stationCapture`. Nadhled je určený pro kontrolu zástavby.

Kontrolami pro Windows prošlo 40 scénářů hry a 10 kontrol se simulovanými ovladači. Plynulost na fyzickém Questu 2 a 3 a hraní přes PCVR zatím zbývá změřit.

[Změny mapy](CHANGELOG.md) · [Materiály a modely](Docs/ThirdPartyAssets.md)

## Verze 0.4.0

[Technická dokumentace a testy 0.4.0](Docs/Version040.md)

Tablet má čtyři záložky a velké posuvníky. V prosklené laboratoři lze dojít až k oknu a sledovat, jak se s denní dobou a počasím mění ruch v ulicích. **F** otevře tablet, **V** výhled a **Esc** nabídku.

Na Windows prošlo 40 kontrol hry a 10 kontrol se simulovanými VR ovladači. Pro tuto verzi zbývá ověřit PCVR a samostatný Quest 2/3 na skutečných zařízeních.

Pohled od jihu na náměstí v metrech. Budovy jsou z městského 3D modelu 2024 © SITMP, uliční síť a koleje © OpenStreetMap contributors, [ODbL](https://opendatacommons.org/licenses/odbl/1-0/). Doplňkové detaily, okna a provoz jsou ilustrační. Reálné jízdní řády ani živé dopravní informace hra nevyužívá.

[Náměstí](Docs/Preview/v040/Namesti.png) · [Tramvaj](Docs/Preview/v040/Doprava.png) · [Déšť a deštníky](Docs/Preview/v040/DestNaNamesti.png)

## Spuštění

Po stažení z GitHubu otevři projekt podle [postupu pro Unity](#práce-v-unity). Pokud už máš sestavený balíček pro Windows, rozbal celý ZIP včetně knihoven a spusť **WeatherLab.exe**. Hotová sestavení zůstávají mimo Git.

### Světlo v interiéru ve verzi 0.4.0 pro Windows

Zvol **PCVR Medium** nebo vyšší profil a vstup do stanice. Při chůzi přepínej klávesami **1–4** ráno, poledne, večer a noc. Všímej si, kam dopadají stíny vybavení na podlahu, jak se mění odlesky kovu a jak pracovní lampa osvětluje dřevo. Zvedni hrnek nebo lahvičku klávesou **E** a vyzkoušej jejich stín na slunci.

Simulace času a oblačnosti řídí směr a sílu světla. Na notebooku od profilu Medium počítá `RoomSun` stíny podle geometrie interiéru. Nižší profily, mobilní zařízení a aktivní VR používají zjednodušený výpočet průchodu světla oknem. Venkovní město a krajina do mapy stínů interiéru nevstupují.

V testu na pozadí lze k přepínači `-qaRun03` přidat `-qaRender`. Hra vykreslí scénu do samostatné textury, i když systém nevykresluje skryté okno. Snímky uloží vedle složky Desktop do Preview. Výsledek se týká vykreslování na PC bez headsetu.

## Práce v Unity

1. V Unity Hub přidej složku s `Assets`, `Packages` a `ProjectSettings`. Použij editor [6000.3.31f1](https://unity.com/releases/editor/whats-new/6000.3.31f1). Pro Android jsou potřeba Android Build Support, SDK, NDK a OpenJDK.
2. Otevři **Assets → WeatherLab → Scenes → Game → Station.unity** a zapni **Play**. Stanice, krajina i rozhraní se vytvoří za běhu. Prázdný pohled v editoru před spuštěním je očekávaný.
3. Přes **File → Build Profiles** nastav cílovou platformu. V nabídce **Weather Lab → Run 03** použij požadovaný příkaz.

| Příkaz | Platforma | Cíl v Builds |
| --- | --- | --- |
| Desktop | Windows x64, myš a klávesnice | `v0.5.0/Desktop/WeatherLab.exe` |
| PCVR | Windows x64, DX11, OpenXR a Touch | `Run03/PCVR/WeatherLabVR.exe` |
| Quest | Android, Vulkan, ARM64, IL2CPP, Touch a Touch Plus | `Run03/Quest/WeatherLab.apk` |

Původní `Main.unity` a nástroje M02 zůstávají pro [diagnostiku XR](Docs/M02-Verification.md). Pro hru používej scénu Station. Vlastní sestavení přes Run 03 nastaví cílovou scénu i režim XR.

## Práce ve dvou

Společná větev na GitHubu je `main`. Pro novou pracovní kopii použij aktuální Git s podporou repozitářů SHA-256 a příkaz `git clone https://github.com/leviathanCS/VR-Weather-Laboratory.git`. Původní balíček Run 03 obsahuje starší lokální historii.

Před novým úkolem aktualizuj `main` pomocí `git pull --ff-only` a založ si vlastní větev. Změny scény a nastavení projektu si domluvte předem. Ukládejte i soubory `.meta` a zámek balíčků. Před sloučením zopakujte [ověření hry](Docs/Version050.md). Složky Library a Builds zůstávají lokální.
