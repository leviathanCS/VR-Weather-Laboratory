# Weather Lab VR • Run 03 • 0.3.0

**Stav ověření** • Windows 35/35, simulované VR vstupy 10/10. Všechny tři varianty se sestavily v Unity 6000.3.31f1. Ověření v nasazených brýlích zbývá.

## Co se změnilo

- **Tablet Aurora 07** nahradil mechanický pult. V deseti českých sekcích nabízí živý graf dohlednosti, kompas, posuvníky, scénáře, ovládání vody a diagnostiku. Desktop používá plynulé přiblížení. VR ovládá displej paprskem nebo přiblížením ovladače bez přemístění kamery.
- **Stanice a okolí** mají nové kovové povrchy, osvětlení reagující na stav nádrže a počasí, zasklení, ventilaci, servery, posuvné dveře a venkovní anemometr. Vedle stávající procedurální jezerní krajiny je k dispozici stylizovaná Plzeň s katedrálou a hodinami řízenými simulací.
- **Počasí** kombinuje srážky, vítr, teplotu, oblačnost, mlhu a denní dobu. Voda se spotřebovává v čase, přívod ji doplňuje do 180 l. Teplota ovlivňuje sněžení a tání, povrchy vlhnou. Hrom se ozve podle vzdálenosti od blesku. Scénáře zůstávají upravitelné.
- **Výkon** řídí šest profilů, měřítko vykreslování, četnost a rozlišení odrazů a vrstvy srážek. Quest 2 vypíná kameru odrazů i kapky na skle. Quest 3 používá úsporný odraz. Na Androidu jsou dostupné dva mobilní profily. Pevné části sdílejí sítě, okna domů používají LOD a OpenXR má nastavené Single Pass Instanced.
- **Externí obsah za 0 Kč** tvoří písmo Barlow a mapy povrchu Metal Plate. [Zdroje a licence](ThirdPartyAssets.md) zahrnují autory, původ a podmínky distribuce.

## Audit a opravy

Výchozí stav je uložený v Git checkpointu `734405d`. Zachovali jsme scénu Station, generátor krajiny, nabídku, předvolby, pohyb, fyzické vzorky, zásobník i jádro simulace. Dříve byla herní stanice oddělená od diagnostické scény VR. Nyní sestavení všech tří variant používá stejnou Station.unity.

Během testů jsme opravili záběr na věž, časovou osu grafu, barevné ovlivnění blesku výstražnými LED a chybu kompilace shaderu pro sníh. Sestavovací nástroj navíc kontroluje shadery. Opravili jsme testování na pozadí a před měřením zvuku necháváme naplnit [zvukovou vyrovnávací paměť Unity](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/AudioListener.GetOutputData.html).

## Výsledky

| Zkouška | Výsledek |
| --- | --- |
| Windows x64, sestavená hra | 35/35. Mimo jiné vstup, chůze, limit 45 FPS, přechod kamery, počasí, nádrž, čerpadlo, láhev, zásuvka, změna lokace a reset. |
| Zvuk | Ve hře naměřená špička 0,6652 při 48 kHz. Ověřený běh 3D zdroje hromu. |
| Simulované ovladače přes Input System | 10/10. Obě ruce, chůze, výběr, posuvník, zavření, nulový pohyb pohledu při práci s tabletem, otočení o 30° a pauza. |
| Windows PCVR | Hra se spustila do menu. Runtime Meta vrátil `XR_ERROR_FORM_FACTOR_UNAVAILABLE`, takže relace s headsetem neproběhla. |
| Android Quest | APK 0.3.0, `cz.weatherlab.vr`, ARM64, Vulkan, Android API 29–36 (minimum 29, cílová verze 36). Kontrola podpisu v2 a deklarací VR, OpenXR a modelů Quest 2/3 prošla. ADB nehlásí připojené zařízení. Při kompilaci Gradle upozornil na verzi XML nástrojů SDK, export doběhl úspěšně. |

[Úplný výpis kontrol](Run03-QA.txt) · [Návod včetně postupu prezentace](Station.md)

### Měření na notebooku

Ryzen AI 5 340, RTX 5060 Laptop GPU, Windows, 1440 × 810, výhled ze stanice na Plzeň během bouřky. Limit 90 FPS, po přepnutí profilu 1,25 s ustálení a 3 s měření. Všechny řádky měří **jediný pohled na monitoru**. Názvy označují zvolený profil. Z měření nelze vyvodit FPS v brýlích ani výkon při dlouhém zahřátí.

| Profil | FPS | Průměr ms | P95 ms | CPU ms | GPU ms | RAM MB | Vykreslovací volání | Aktivní objekty |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Quest 2 | 90,0 | 11,11 | 11,12 | 11,10 | 0,38 | 309 | 88 | 254 |
| Quest 3 | 90,0 | 11,11 | 11,12 | 11,12 | 0,61 | 299 | 88 | 254 |
| PCVR Low | 89,9 | 11,12 | 11,12 | 11,10 | 0,27 | 300 | 88 | 254 |
| PCVR Medium | 89,9 | 11,12 | 11,12 | 11,11 | 0,39 | 300 | 88 | 254 |
| PCVR High | 90,0 | 11,11 | 11,12 | 11,11 | 0,62 | 301 | 88 | 254 |
| PCVR Ultra | 90,0 | 11,11 | 11,12 | 11,09 | 0,73 | 301 | 88 | 254 |

P95 udává čas, do kterého se vešlo 95 % snímků. CPU a GPU pocházejí z posledního vzorku FrameTimingManager, CPU zahrnuje čekání na limit. RAM, počet volání a aktivních objektů pod kořenem stanice jsou také poslední vzorky diagnostiky. Údaje z nedostupných čítačů se v rozhraní označí jako nedostupné.

## Opakování a další kroky

Spusť desktopový program v normálním okně s parametrem `-qaRun03` nebo `-qaXrInputs` a s `-logFile` následovaným cestou k výpisu. Automatický průchod používá virtuální vstupy a do složky Preview vedle Desktop zapisuje snímky. Kontroluj konečný řádek WL03 DONE nebo WL03 XR DONE a počet selhání. Na Windows lze ověřit inicializaci PCVR přes `WeatherLabVR.exe -probeXR`.

Před veřejnou prezentací ověřit v každých dostupných brýlích výšku při stání i sezení, čitelnost obou očí, přímý dotyk, paprsky, vibrace, zvuk, přechod do spánku a zpět a minimálně patnáctiminutovou zátěž s bouřkou a jezerem. Změny rozlišení a režimu celé obrazovky jsou dostupné na PC, automatický test změnu systémového okna vynechává. Srážky, stíny a osvětlení jsou kvůli mobilnímu výkonu stylizované. Model města je přibližný.
