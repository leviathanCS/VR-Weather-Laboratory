# Weather Lab VR • Run 03

Meteorologická stanice nad stylizovanou Plzní a procedurálně generovaným jezerem. Jedna scéna pro Windows, OpenXR a samostatný Quest 2/3. Projekt používá Unity **6000.3.31f1**, URP, Input System a OpenXR.

**[Ovládání a prezentace](Docs/Station.md)** · [Vývoj a testy](Docs/Run03.md) · [Licence](Docs/ThirdPartyAssets.md)

![Pohled do stanice a na plzeňské náměstí](Docs/Preview/03-Station.png)

[Úvodní obrazovka](Docs/Preview/01-Menu.png) · [Detail tabletu](Docs/Preview/04-Tablet.png) · [Ovládání v simulaci VR](Docs/Preview/12-TabletVR.png) · [Bouřka nad Plzní](Docs/Preview/08-Storm.png)

## Spuštění

Pro hraní bez brýlí otevři `Builds/Run03/Desktop/WeatherLab.exe`. Soubory sestavení jsou mimo Git. ZIP rozbal celý, včetně složek s knihovnami. Pro VR připoj headset před spuštěním PCVR nebo použij samostatné APK.

## Práce v Unity

1. V Unity Hub přidej složku s `Assets`, `Packages` a `ProjectSettings`. Použij editor [6000.3.31f1](https://unity.com/releases/editor/whats-new/6000.3.31f1). Pro Android jsou potřeba Android Build Support, SDK, NDK a OpenJDK.
2. Otevři **Assets → WeatherLab → Scenes → Game → Station.unity** a zapni **Play**. Stanice, krajina i rozhraní se vytvoří za běhu. Prázdný pohled v editoru před spuštěním je očekávaný.
3. Přes **File → Build Profiles** nastav cílovou platformu. V nabídce **Weather Lab → Run 03** použij požadovaný příkaz.

| Příkaz | Platforma | Cíl v Builds/Run03 |
| --- | --- | --- |
| Desktop | Windows x64, myš a klávesnice | `Desktop/WeatherLab.exe` |
| PCVR | Windows x64, DX11, OpenXR a Touch | `PCVR/WeatherLabVR.exe` |
| Quest | Android, Vulkan, ARM64, IL2CPP, Touch a Touch Plus | `Quest/WeatherLab.apk` |

Původní `Main.unity` a nástroje M02 zůstávají pro [diagnostiku XR](Docs/M02-Verification.md). Pro hru používej scénu Station. Vlastní sestavení přes Run 03 nastaví cílovou scénu i režim XR.

## Práce ve dvou

Kopii pro spolupráci lze rozbalit z Git balíčku příkazem `git clone -b codex/weatherlab-run03 WeatherLab-Run03.bundle WeatherLabVR`. Balíček obsahuje celou historii větve včetně checkpointu původní verze. Pro přímé sdílení změn potřebujete adresu společného vzdáleného repozitáře.

Pro úpravy vycházejte z větve `codex/weatherlab-run03`. Ukládejte i soubory `.meta` a zámek balíčků. Před sloučením otestujte postup v [reportu](Docs/Run03.md). Změny scény a nastavení projektu si domluvte předem. Složky Library a Builds zůstávají lokální.
