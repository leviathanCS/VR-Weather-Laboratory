# Zdroje a licence • 0.4.0

Všechny přidané externí soubory jsou zdarma. Projekt nepoužívá placená API ani síťová připojení za běhu hry. Importované fonty a textury jsou v `Assets/WeatherLab/Station/Resources`.

| Soubory | Původ | Použití a licence |
| --- | --- | --- |
| Barlow-Medium.ttf a Barlow-SemiBold.ttf | [The Barlow Project Authors, Google Fonts](https://github.com/google/fonts/tree/main/ofl/barlow) | Nezměněná písma, [SIL Open Font License 1.1](https://github.com/google/fonts/blob/main/ofl/barlow/OFL.txt). Úplná licence v OFL.txt a v sestavení v StreamingAssets/Barlow-OFL.txt. |
| Metal_ARM.jpg a Metal_nor_gl.jpg | [Metal Plate, Rob Tuytel, Poly Haven](https://polyhaven.com/a/metal_plate) | ARM a normálová mapa OpenGL, JPEG 1K. [CC0](https://polyhaven.com/license). V Unity načtené jako lineární data, limit importu 512 px. |

Kontrolní součty JPEG souhlasí s údaji [API Poly Haven](https://api.polyhaven.com/files/metal_plate). Pro ARM je MD5 `13f064ffa4863a4170d902f675eb022e`, pro normály `d379e66130ad6ccff217ac9b13de935d`. Jde o kontrolu souborů při přenosu.

Balíčky Unity včetně URP, uGUI, OpenXR a Input Systemu používají licence uvedené u jednotlivých balíčků. Jejich verze jsou v [manifestu](../Packages/manifest.json) a [zámku](../Packages/packages-lock.json). Modely, generování krajiny, rozhraní, shadery a procedurální zvuky jsou součástí zdrojového kódu projektu.

## Plzeň a materiály ve verzi 0.4.0

- Herringbone Parquet (albedo, normály OpenGL, ARM) a Oak Veneer 01 (albedo), 1K JPG, [Poly Haven](https://polyhaven.com/license), CC0. [Parkety](https://polyhaven.com/a/herringbone_parquet) a [dýha](https://polyhaven.com/a/oak_veneer_01).
- CityShells.bytes vychází z [3D budov centra Plzně 2024](https://opendata.plzen.eu/public/opendata/detail/37), © statutární město Plzeň / SITMP, [otevřená data](https://mapy.plzen.eu/poskytovane-sluzby/open-data/). Výřez, rotace a převod ze S-JTSK do místních souřadnic v metrech, triangulace a doplnění ilustračních fasád. Každý záznam má 40 bajtů v little endian pořadí. První čtyři bajty jsou modrá, zelená, červená a typ povrchu. Následují tři trojice x,y,z (float32).
- CityRoutes.csv obsahuje osy komunikací a kolejí © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [výřez okolí náměstí](https://www.openstreetmap.org/#map=18/49.7475/13.3773). První dva řádky jsou trasy tramvají. Zbylých dvanáct řádků zachycuje komunikace na náměstí a navazující úseky ulic. Každý řádek tvoří dvojice x,z v metrech oddělené středníkem. Rozestupy souprav, počty lidí, doby provozu, odstupy kolejí a povrch vozovky jsou pro hru odhadnuté.
- Obě upravené datové sady jsou dostupné v balíčku ve složce Data pod [Open Database License 1.0](https://opendatacommons.org/licenses/odbl/1-0/). ImportSquare.py převádí podklady mimo hru. V adresáři s rozbaleným městským SHP v podsložce shapes a souborem square.osm použij skript z Tools v projektu. Souřadnice výřezu OSM v pořadí západ, jih, východ, sever jsou 13.3747, 49.7456, 13.3803, 49.7493. Katedrála má doplněné [věžní hodiny](https://farnostbartolomej.cz/katedrala?lang=cs). Tvary [kašen](https://eshop.visitplzen.eu/kasny-ze-zlata/) a morového sloupu jsou zjednodušené. Po aktualizaci map zkontroluj pořadí segmentů a návaznost tras.
