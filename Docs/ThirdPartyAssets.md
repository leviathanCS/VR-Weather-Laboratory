# Zdroje a licence • Run 03

Všechny přidané externí soubory jsou zdarma. Projekt nepoužívá placená API ani síťová připojení za běhu hry. Importované fonty a textury jsou v `Assets/WeatherLab/Station/Resources`.

| Soubory | Původ | Použití a licence |
| --- | --- | --- |
| Barlow-Medium.ttf a Barlow-SemiBold.ttf | [The Barlow Project Authors, Google Fonts](https://github.com/google/fonts/tree/main/ofl/barlow) | Nezměněná písma, [SIL Open Font License 1.1](https://github.com/google/fonts/blob/main/ofl/barlow/OFL.txt). Úplná licence v OFL.txt a v sestavení v StreamingAssets/Barlow-OFL.txt. |
| Metal_ARM.jpg a Metal_nor_gl.jpg | [Metal Plate, Rob Tuytel, Poly Haven](https://polyhaven.com/a/metal_plate) | ARM a normálová mapa OpenGL, JPEG 1K. [CC0](https://polyhaven.com/license). V Unity načtené jako lineární data, limit importu 512 px. |

Kontrolní součty JPEG souhlasí s údaji [API Poly Haven](https://api.polyhaven.com/files/metal_plate). Pro ARM je MD5 `13f064ffa4863a4170d902f675eb022e`, pro normály `d379e66130ad6ccff217ac9b13de935d`. Jde o kontrolu souborů při přenosu. Z externích výtvarných zdrojů jsme převzali pouze fonty a obrázky.

Balíčky Unity včetně URP, uGUI, OpenXR a Input Systemu používají licence uvedené u jednotlivých balíčků. Jejich verze jsou v [manifestu](../Packages/manifest.json) a [zámku](../Packages/packages-lock.json). Modely, generování krajiny, rozhraní, shadery a procedurální zvuky jsou součástí zdrojového kódu projektu. Město je stylizovaná interpretace náměstí, rozměry a okolní zástavba jsou výtvarně upravené.
