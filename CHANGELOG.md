# Weather Lab VR • Přehled vývoje

Přehled zachycuje postupné změny školního projektu. Čísla verzí označují sestavení hry. Historické etapy mají vlastní podklady i tam, kde nevznikl samostatný commit.

## 0.5.0 • Detailnější mapa Plzně pro Windows

[Spuštění, srovnání map a popis úprav](Docs/Version050.md) · [Výsledky kontrol](Docs/Version050-QA.txt)

- Windows x64 prošlo 40 kontrolami hry a 10 kontrolami simulovaných vstupů VR. Testy na fyzických headsetech zatím neproběhly.
- Rozšířená zástavba, nový povrch náměstí, omítky, pálené a břidlicové krytiny, podrobnější katedrála a výlohy s markýzami.
- Zahrádky, tržnice, zeleň, tramvajové vedení a odlehčené modely historických lamp a stromů. [Původ materiálů a způsob převodu](Docs/ThirdPartyAssets.md).
- Samostatná mapa stínů podle geometrie města pro Windows bez headsetu od profilu PCVR Medium. Na mobilních zařízeních se stále používá levnější varianta osvětlení, stromů a lamp.
- Zdroje nových detailů jsou v `SquareDetails.cs` a `Resources/CityLighting.hlsl`. Nástroje pro přípravu dat jsou v `Tools`.

## 0.4.0 • Laboratoř a náměstí Republiky

- **Ovládání** – nové hlavní menu, světlý tablet, čtyři horní záložky a posuvníky pro myš a VR ovladače. Diagnostika je v nastavení. Zachovali jsme graf dohlednosti, kompas a rychlé scénáře.
- **Interiér** – přibližně 16 × 13 m, souvislá prosklená stěna, parkety, dubová dýha, upravené zásuvky a rostliny při okrajích. Popisky respektují hloubku scény. Zmizely původní sloupky a volné světelné pásky před oknem.
- **Plzeň** – místo původní procedurální zástavby se načítá městský 3D model z roku 2024. Projekt obsahuje výřez dat, trasy podle OpenStreetMap a nástroj pro převod podkladů. Přibyly kašny, sloup, osvětlení, auta, tramvaje a chodci s deštníky. Počet lidí a vozidel se mění během dne.
- **Ověření** – na Windows prošlo 40 kontrol hry a 10 kontrol simulovaných VR vstupů. Přibyly kontroly geometrie města, odpolední špičky, popisků, deštníků a nočního provozu.

[Technický přehled a omezení](Docs/Version040.md) · [Ovládání](Docs/Station.md) · [Data a licence](Docs/ThirdPartyAssets.md)

## 0.3.1 • Světlo a materiály na notebooku

- Přibyla mapa stínů vybavení podle směru slunce, odlesky kovu a osvětlení pracovní lampou. Nižší profily a VR používají jednodušší výpočet světla.
- Zpoždění hromu vychází ze vzdálenosti od posluchače. Automatické snímky lze vykreslit i při skrytém okně.
- Na Windows prošlo 35 kontrol hry a 10 kontrol simulovaných vstupů. Změny této meziverze jsou ve zdrojích 0.4.0.

## 0.3.0 • Run 03

- Společná scéna stanice pro desktop, PCVR a Quest. Přibyly dotykový tablet, volba mezi Plzní a jezerem, kombinace jevů, sněhová pokrývka, blesky, prostorový hrom a šest grafických profilů.
- Vznikla sestavení pro všechny tři cíle. [Dobový popis](Docs/Run03.md) a [výsledky testů](Docs/Run03-QA.txt) se vztahují k původnímu rozhraní.

## 0.2.0 • Stanice a hospodaření s vodou

Rozšíření místnosti a pohybu, výdejní skříňky a zásuvka se vzorkem, doplňování vody, volby výkonu a zobrazení na počítači. Hráč si mohl projít stanici bez připojeného headsetu.

## První prototyp a M02

Základ projektu Unity s URP a OpenXR, samostatná scéna pro kontrolu pohybu hlavy a ovladačů, později interaktivní stanice s výhledem na jezero, lesy a chatu. [Postup kontroly M02](Docs/M02-Verification.md) popisuje původní testovací scénu.
