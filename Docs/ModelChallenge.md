# Weather Lab VR — zadání pro zátěžový pokus s modelem

Tento soubor je přenositelné zadání pro vývojový model s přístupem k projektu. Klade důraz na hratelný výsledek, integraci více systémů a důkaz, že jednotlivé části fungují. Vizuální styl, první demonstraci a časový rámec doplň podle volby uživatele.

## Zadání k předání modelu

Pracuješ na Weather Lab VR. Základem je commit `ce33375` s testovací scénou stanice a terasy, diagnostickou XR sestavou a nastavením projektu Unity 6.3 LTS, URP a OpenXR. Proveď práci v samostatné pracovní kopii nebo větvi určené pro tento pokus. Před změnami zkontroluj pracovní stav, dostupný editor a podmínky sestavení. Zachovej existující XR ovládání a možnost otevřít původní scénu M02.

Vytvoř co nejúplnější hratelný úsek. Hráč stojí ve stanici, změní počasí fyzickým 3D panelem a vyjde na terasu, kde změnu pocítí v obraze i ve zvuku. Cíle projektu jsou Quest 2, Quest 3 a Windows PCVR. Quest 2 je základ výkonu při 72 Hz. Použij vlastní nebo skutečně bezplatné assety a zaznamenej jejich původ. Běh hry musí být lokální a pro jednoho hráče. Názvy tříd a kód piš anglicky.

### Povinný hratelný průchod

1. Hráč se zorientuje ve stanici a najde panel s tlačítkem, páčkou a otočným ovladačem. Každý prvek má čitelnou zpětnou vazbu. Panel ukazuje požadované a aktuální hodnoty.
2. Na panelu jde nezávisle nastavit vítr a srážky a přidat mlhu. Změny mají náběh. Fyzika a prezentace reagují na společný stav, takže se jevy mohou překrývat. Lokální testovací vstup v editoru nebo volitelný desktopový režim umožní ukázat funkci před přístupem k headsetu.
3. Průchod dveřmi na terasu zachová stav počasí. Uvnitř neprší, venkovní povrch postupně mokne a později vysychá. Po překročení hranice kryté zóny se mění i mix okolních zvuků.
4. Jedna bouřka propojí blesk, prostorový hrom a náraz větru. Náraz ovlivní vybrané rekvizity. Jedna rekvizita se může přepnout do připravené poškozené varianty s omezeným počtem úlomků. Restart scénáře obnoví počasí, rekvizity a naplánované události.
5. Z terasy je vidět stylizované náměstí s rozpoznatelnou dominantou. Podle seedu lze při startu vytvořit ohraničené okolí s jednoduchým terénem a vegetací. Shodný seed vytvoří shodné okolí a generátor respektuje stálou hratelnou trasu.

### Pořadí práce a důkazy

- Nejprve dokonči smyčku **panel → stav počasí → reakce prostředí → terasa**. Pak přidej bouřku, prostorový zvuk, rekvizity a okolí. Každý krok musí z pohledu hráče přidat něco, co jde předvést.
- Proveď dva opakovatelné průchody. První je **sucho → déšť a vítr → vyschnutí**. Druhý je **déšť a mlha → bouřka venku → restart**. Připrav také izolované ověření pevných kroků simulace, seedu, jednorázového poškození a obnovy. Pro souborové změny použij zavedené hranice modulů a skutečná API balíčků deklarovaných v projektu.
- Ověř kompatibilitu v dostupných sestavách a uveď verzi editoru, verze balíčků a konkrétní důkaz. Označ, které kroky byly ověřené v editoru, v sestavené aplikaci a na headsetu. Pokud headset nebo správný editor chybí, zanech reprodukovatelný postup a popiš blokaci. Výsledky na Questu nesmíš odvozovat ze snímkové frekvence na PC.
- Odevzdej funkční vstup do dema, postup spuštění, tři ukázky přímo z Unity a seznam ověřených scénářů. Přidej stručné vysvětlení architektury a tři největší zbývající rizika. Ukázky mají zachytit otevření průchodu, čitelnou kombinaci počasí a vrchol bouřky. Pokud některý moment ještě nefunguje, pravdivě označ stav.

### Rozšíření, pokud povinný průchod už funguje

- Zobraz na panelu jednoduchý graf průběhu vlhkosti nebo síly větru.
- Přidej ladicí profil s opakovatelným průchodem bouřkou, který umožní porovnat náklady jednotlivých efektů.
- Připrav dvě verze hustoty částic a dosahu stínů ve stejném herním obsahu. Změř rozdíl tam, kde máš odpovídající hardware.
- Přidej krátkou režijní trasu kamery pro ukázku bez headsetu. Pokud funguje desktopové ovládání, ukaž i přímý zásah hráče.

## Jak porovnat dvě spuštění

Obě pracovní kopie vycházejí ze stejného commitu. Oběma modelům dej stejný výběr stylu a priorit, stejný čas, stejná oprávnění a stejný přístup k nástrojům. U každé položky použij známku 0, 1 nebo 2. Nula znamená chybějící výsledek, jedna částečný a dvě prokazatelně funkční výsledek.

| Oblast | Váha | Co porovnat |
|---|---:|---|
| Hratelný průchod | 35 % | Panel, změna počasí, terasa a návrat nebo restart fungují v jedné relaci. |
| Propojení systémů | 25 % | Obraz, povrchy, vítr, zvuk a rekvizity reagují konzistentně na stav a události. |
| Reprodukovatelnost a ověření | 20 % | Druhý člověk má postup spuštění a může zopakovat scénáře. Zpráva odlišuje měření od předpokladů. |
| Vizuál a zvuk | 15 % | Hráč chápe, kde je a co změnil. Bouřka má čitelný náběh i vyvrcholení. |
| Údržba projektu | 5 % | Změny mají jasné hranice, uvedené závislosti a původ externích assetů. |
