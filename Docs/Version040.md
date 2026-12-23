# Weather Lab VR 0.4.0 • Technická dokumentace

[Přehled verzí](../CHANGELOG.md) · [Ovládání](Station.md) · [Výpis kontrol](Version040-QA.txt) · [Zdroje a licence](ThirdPartyAssets.md)

## Průchod stanicí

1. Spusť scénu `Assets/WeatherLab/Scenes/Game/Station.unity`. Po volbě **Vstoupit** otevři tablet klávesou **F**. Na záložce **Počasí** nastav déšť, vítr a teplotu.
2. Na záložce **Obloha** posuň čas na odpoledne. U okna se podívej dolů na koleje. Za deště se otevřou deštníky. Večer se rozsvítí lampy a okna, později v noci ubude provoz.
3. Přes **Stanici** přepni na jezero. Ověř, že při změně výhledu zůstane nastavené počasí a zásoba vody. Vyzkoušej čerpání i vzorek z pravé zásuvky.
4. V **Měření** sleduj poslední minutu dohlednosti a směr větru. Na PC se přes **Esc → Nastavení → Výkon a zdroje dat** dostaneš k údajům o běhu hry.

| Tablet | Pohled od okna |
| --- | --- |
| ![Posuvníky počasí](Preview/v040/04-Tablet.png) | ![Zadní strana pultu bez prosvítajících popisků](Preview/v040/OdOkna.png) |
| ![Deštníky při dešti](Preview/v040/DestNaNamesti.png) | ![Osvětlená katedrála v noci](Preview/v040/08b-Night.png) |

## Kde co upravit

Zdroje jsou v [Assets/WeatherLab/Station](../Assets/WeatherLab/Station). Geometrie, kamery a rozhraní se vytvářejí při spuštění scény.

| Oblast | Soubory a odpovědnost |
| --- | --- |
| Spuštění a čas | `StationDemo.cs` sestaví scénu, přepíná město a jezero a předává stav počasí grafice i zvuku. `StationWeather.cs` počítá přechody, srážky, tání, dohlednost a spotřebu vody. |
| Ovládání | `DesktopVisitor.cs` zpracovává klávesnici, myš, ovladače a manipulaci s předměty. `InstrumentPanel.cs` staví pult a nádrž. |
| Tablet | `StationInterface.cs` sdílí ovládací plochy mezi myší a VR. `SurfaceShape.cs` kreslí zaoblené prvky, `SignalPlot.cs` graf a kompas, `StationMetrics.cs` sbírá údaje o výkonu. |
| Interiér | `StationRoom.cs` a `Geometry.cs` vytvářejí nábytek, stěny a vybavení. `WorldLabel.shader` testuje hloubku a skryje zadní stranu písma. `WindowFilm.shader` vykresluje sklo a kapky. |
| Světlo | `RoomSun.cs` a `RoomDepth.shader` počítají stíny v interiéru na desktopu od profilu Medium. `Observatory.shader` kombinuje materiály, světlo, počasí a sníh. |
| Okolí a zvuk | `Plzen.cs` načítá město a řídí hodiny i provoz. `LakeView.cs` generuje krajinu. `WeatherMast.cs` simuluje anemometr a `StationSound.cs` přehrává vítr, déšť a hrom. |
| Sestavení a kontrola | [StationBuild.cs](../Assets/WeatherLab/Editor/StationBuild.cs) nastavuje cílovou platformu. `RunChecks.cs` spouští volitelné testy ve Windows. Název nabídky **Run 03** a přepínače testů zůstaly zachované. |

## Přesnost města

Hra načítá hotová data ze složky `Resources`. [ImportSquare.py](../Tools/ImportSquare.py) je nástroj pro přípravu nového výřezu. Ke hraní ani sestavení není potřeba Python, síť nebo přístup k mapovým službám.

- **Budovy** pocházejí z dat města Plzně z roku 2024. Import zachoval metry, otočil souřadnice a posunul počátek nad jižní stranu náměstí. Výřez zahrnuje 367 identifikátorů budov. Soubor `CityShells.bytes` obsahuje 117 128 trojúhelníků včetně doplněných fasádních detailů. Mobilní varianta část vzdálených detailů vynechává.
- **Provoz** používá dvě trasy tramvají a dvanáct úseků komunikací z `CityRoutes.csv`. Ve špičce od 7 do 9 a od 15 do 18 hodin má desktopový profil 42 chodců a 5 aut. Od 22 do 5 hodin jich je 5 a 1. Mobilní profily zobrazují přibližně polovinu chodců.
- **Omezení** zahrnují rovný povrch náměstí, odhad výšky pozorovatelny a ilustrační barvy, okna, mobiliář a pohyb lidí. Vozidla sledují připravené trasy bez živých jízdních řádů. Při novém importu zkontroluj pořadí a návaznost úseků v `Plzen.cs`.

Datový podklad © SITMP a © OpenStreetMap contributors, [ODbL 1.0](https://opendatacommons.org/licenses/odbl/1-0/). [Podrobnosti včetně formátu souborů](ThirdPartyAssets.md).

## Jak zopakovat testy

Po sestavení přes **Weather Lab → Run 03 → Desktop** spusť z kořene projektu v PowerShellu každý průchod samostatně. První kontroluje hru, druhý simuluje oba VR ovladače a třetí vytvoří snímky. Soubory se stejnými názvy se přepíšou.

```powershell
$dir = (Resolve-Path 'Builds/v0.4.0').Path
$exe = Join-Path $dir 'Desktop/WeatherLab.exe'
foreach ($mode in 'qaRun03', 'qaXrInputs', 'stationCapture') {
    $log = Join-Path $dir "$mode.log"
    $argsForGame = "-force-d3d11 -screen-fullscreen 0 -screen-width 1440 -screen-height 810 -$mode -logFile `"$log`""
    if ($mode -ne 'stationCapture') { $argsForGame += ' -qaRender' }
    $process = Start-Process -FilePath $exe -ArgumentList $argsForGame -PassThru -Wait
    Select-String -Path $log -Pattern 'FAIL|DONE|Station capture complete|Exception'
    if ($process.ExitCode -ne 0) { throw "Chyba při testu $mode" }
}
```

### Výsledek verze 0.4.0

Unity 6000.3.31f1, Windows, Direct3D 11, RTX 5060 Laptop GPU, vykreslení do textury 1440 × 810. [Výpis](Version040-QA.txt) pochází ze sestavené hry. Testovací program stále používá předponu `WL03`.

| Průchod | Výsledek | Co ověřuje |
| --- | --- | --- |
| `-qaRun03 -qaRender` | 40/40 | Počasí, navigaci, nastavení, tablet, město, vodu, předměty, hrom a anemometr |
| `-qaXrInputs -qaRender` | 10/10 | Spouště obou ovladačů, posuvník, pohyb, otočení a polohu kamery při otevření tabletu |
| `-stationCapture` | Dokončeno | Referenční pohledy na místnost, náměstí, dopravu a jezero |

Měření proběhlo s limitem 90 FPS. Vzorky GPU ukázaly 0 ms, takže z nich nelze určit skutečnou dobu práce GPU. Profily pojmenované Quest 2 a Quest 3 běžely na notebooku.

**Zbývá ověřit na hardwaru** samotné sestavení 0.4.0 pro PCVR a Android, sledování polohy, dosah na ovládací prvky, čitelnost textu v obou očích a stabilitu při bouřce. Na Questu 2 porovnej dobu snímku s rozpočtem 13,89 ms při 72 Hz. Zaznamenej počet vynechaných snímků, CPU a GPU zvlášť po zahřátí headsetu. [M02](M02-Verification.md) poskytuje srovnávací postup pro základní scénu.
