# M02 — ověření technického základu

Testovací scéna obsahuje jednoduše vyznačenou stanici a terasu, jeden XR Origin, jedno světlo a značky pro oba fyzické ovladače. Účelem je ověřit, že nastavení projektu funguje v sestavené aplikaci.

## Průchod na zařízení

1. Zapište commit, verzi OS headsetu a název a verzi aktivního OpenXR runtime. U PCVR zapište i CPU, GPU, headset a způsob připojení.
2. Spusťte Windows sestavu nebo lokálně nainstalovaný Android APK. V obou očích se má vykreslit místnost. Otočením i posunutím hlavy ověřte stereoskopii a poziční tracking.
3. Zvedněte ovladače a pohybujte každým samostatně. Levá značka je modrá a pravá oranžová. Každá se samostatně změní na žlutou při stisku spouště a po uvolnění se vrátí do identifikační barvy.
4. V logu vyhledejte `[WeatherLab M02]`. Záznam o startu obsahuje OpenXR runtime, obnovovací frekvenci, pokud ji runtime poskytne, a grafické API. Pro Quest potvrďte frekvenci také v OVR Metrics Tool.
5. Na Questu 2 při **72 Hz** po dvou minutách zahřátí zaznamenejte jednu minutu běhu. Nejdřív se dívejte do místnosti, potom na terasu a pohybujte ovladači. Zapište skutečnou frekvenci, GPU a CPU frame time a zmeškané snímky. Ideální interval při 72 Hz je **13,89 ms**. Tento záznam je výchozí měření prázdné scény. Zátěž počasí se bude měřit v pozdějším milníku.

Sestavu považujte za ověřenou po spuštění v headsetu, správném obrazu v obou očích, správném trackingu hlavy a ovladačů a odezvě obou spouští. Hlášku o chybějícím runtime nebo údaji o frekvenci zaneste do protokolu společně s logem.

| Cíl | Headset / OS / runtime | Start a stereo | Hlava / ovladače / spouště | Frekvence | Měření |
|---|---|---|---|---|---|
| Quest 2 | Plánovaný testovací headset. Test nativního APK a měření při 72 Hz po jeho zpřístupnění | — | — | — | — |
| Quest 3 | Cílová platforma. Fyzický headset zatím není k dispozici | — | — | — | — |
| Windows PCVR | RTX 5060 Laptop a plánovaný Quest 2 přes Meta Quest Link | — | — | — | — |

Při testu APK běží hra přímo na Questu. Při testu PCVR běží Windows sestava na notebooku a Quest přes Link přenáší polohu hlavy a ovladačů a zobrazuje obraz. Před startem Windows sestavy musí být v notebooku aktivní odpovídající OpenXR runtime.

## Provedené kontroly

- V izolované kopii se stejnými verzemi XR balíčků pod **Unity 6000.0.83f1 a URP 17.0.4** prošla kompilace, inicializace a sestavení Windows x64. Projekt míří na **6000.3.31f1 a URP 17.3.0**. Kontrolní sestava se proto do akceptace cílové verze nepočítá.
- Kontrolní sestava při spuštění detekovala RTX 5060 Laptop a runtime Oculus (Meta Quest Link). Runtime v okamžiku zkoušky neměl dostupný headset a vrátil `XR_ERROR_FORM_FACTOR_UNAVAILABLE`.
- Projektový `packages-lock.json` má vzniknout až v Package Manageru cílového editoru. Kontrolní lockfile ze 6.0 patří jeho izolované kopii.

[Aktivace Meta Quest Support a profily ovladačů](https://docs.unity3d.com/Packages/com.unity.xr.openxr@1.16/manual/features/metaquest.html) · [OVR Metrics Tool a Meta XR Developer Hub](https://developers.meta.com/vr/documentation/native/android/ts-mqdh-logs-metrics/).
