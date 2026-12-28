# TEMPEST: Meridian 7.9.0

## Výkon na Macu

Mac s čipem Apple M5, macOS, Metal, 1600 × 1000, limit 72 snímků/s. Obě verze běžely postupně na stejném stroji. Každá hodnota je medián ze tří běhů. V každé scéně se po 38 zahřívacích snímcích měří 128 intervalů mezi snímky včetně prezentace. Poté se měří zvlášť 128 volání Station.Draw s krokem 1/72 s. P95 označuje mez, pod kterou leží přibližně 95 % vzorků. Nižší čas je lepší.

Sloupce CPU nezahrnují vykreslení na GPU, čtení ovladačů ani celý herní cyklus. Změnu tohoto času nelze číst jako procentuální zvýšení FPS. Všechny časy jsou v milisekundách.

| Scéna | Interval P50 / P95 ve 7.8 | Interval P50 / P95 ve 7.9 | CPU P50 / P95 ve 7.8 | CPU P50 / P95 ve 7.9 |
|---|---:|---:|---:|---:|
| Věž | 13,899 / 14,141 | 13,892 / 14,050 | 0,243 / 0,780 | 0,226 / 0,718 |
| Déšť | 13,891 / 14,256 | 13,893 / 14,046 | 0,296 / 0,751 | 0,297 / 0,779 |
| Ulice za deště | 13,893 / 14,332 | 13,892 / 14,049 | 0,297 / 0,814 | 0,297 / 0,879 |
| Radar | 13,895 / 14,086 | 13,893 / 14,008 | 0,237 / 0,716 | 0,230 / 0,654 |
| Tablet | 13,893 / 14,160 | 13,892 / 13,971 | 0,034 / 0,069 | 0,042 / 0,044 |
| Tornádo, nastavení Quest 2 | 13,895 / 14,402 | 13,892 / 14,060 | 0,294 / 0,763 | 0,298 / 0,758 |
| Tornádo, nastavení Quest 3 | 13,896 / 14,090 | 13,894 / 14,004 | 0,302 / 0,759 | 0,320 / 0,782 |
| Tornádo, nastavení Mac | 13,894 / 14,178 | 13,891 / 14,004 | 0,403 / 0,936 | 0,363 / 0,852 |

## Simulované ruce

Průměrný čas obou rukou ve dvou průchodech za jeden snímek, 160 kroků po zahřátí v každém běhu. Stejná trajektorie rukou pro obě verze.

| Místo | 7.8 (ms) | 7.9 (ms) | Změna času |
|---|---:|---:|---:|
| Hlavní páka | 0,218 | 0,221 | +1,4 % |
| Radar | 0,581 | 0,583 | +0,3 % |
| Rozvaděč | 0,210 | 0,214 | +1,9 % |

Volba `./Verification/check-player.sh --profile` zopakuje měření aktuální verze. Záznamy PROFILE a COST se vypíší do terminálu. Test používá samostatnou kopii bez hráčova uloženého postupu.

Mobilní profily pouze mění parametry scény v přehrávači na Macu. Skutečný výkon ve stereoskopickém režimu, teplotu po delším hraní a pohodlí při držení ovladačů je potřeba ověřit na Questu 2 a 3.
