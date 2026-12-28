# TEMPEST: Meridian 7.8.0

## Výkon na Macu

Mac s čipem Apple M5, macOS, Metal, 1600 × 1000, limit 72 snímků/s. Obě verze běžely postupně na stejném stroji. Každá hodnota je medián ze tří běhů. V každé scéně se po 38 zahřívacích snímcích měří 128 intervalů mezi snímky včetně prezentace. Poté se měří zvlášť 128 volání Station.Draw s krokem 1/72 s. P95 označuje mez, pod kterou leží přibližně 95 % vzorků. Nižší čas je lepší.

Sloupce CPU nezahrnují vykreslení na GPU, čtení ovladačů ani celý herní cyklus. Změnu tohoto času nelze číst jako procentuální zvýšení FPS. Všechny časy jsou v milisekundách.

| Scéna | Interval P50 / P95 ve 7.7 | Interval P50 / P95 ve 7.8 | CPU P50 / P95 ve 7.7 | CPU P50 / P95 ve 7.8 |
|---|---:|---:|---:|---:|
| Věž | 13,893 / 14,037 | 13,899 / 14,141 | 0,436 / 1,439 | 0,243 / 0,780 |
| Déšť | 13,893 / 14,116 | 13,891 / 14,256 | 0,526 / 1,449 | 0,296 / 0,751 |
| Ulice za deště | 13,894 / 14,038 | 13,893 / 14,332 | 0,511 / 1,567 | 0,297 / 0,814 |
| Radar | 13,892 / 14,179 | 13,895 / 14,086 | 0,431 / 1,540 | 0,237 / 0,716 |
| Tablet | 13,895 / 14,171 | 13,893 / 14,160 | 0,034 / 0,042 | 0,034 / 0,069 |
| Tornádo, nastavení Quest 2 | 13,895 / 14,106 | 13,895 / 14,402 | 0,299 / 1,034 | 0,294 / 0,763 |
| Tornádo, nastavení Quest 3 | 13,892 / 14,219 | 13,896 / 14,090 | 0,446 / 1,234 | 0,302 / 0,759 |
| Tornádo, nastavení Mac | 13,894 / 14,100 | 13,894 / 14,178 | 0,561 / 1,395 | 0,403 / 0,936 |

## Simulované ruce

Průměrný čas obou rukou ve dvou průchodech za jeden snímek, 160 kroků po zahřátí v každém běhu. Stejná trajektorie rukou pro obě verze.

| Místo | 7.7 (ms) | 7.8 (ms) | Pokles času |
|---|---:|---:|---:|
| Hlavní páka | 0,348 | 0,218 | 37 % |
| Radar | 1,347 | 0,581 | 57 % |
| Rozvaděč | 0,378 | 0,210 | 44 % |

Volba `./Verification/check-player.sh --profile` zopakuje měření aktuální verze. Záznamy PROFILE a COST se vypíší do terminálu. Test používá samostatnou kopii bez hráčova uloženého postupu.

Mobilní profily pouze mění parametry scény v přehrávači na Macu. Skutečný výkon ve stereoskopickém režimu, teplotu po delším hraní a pohodlí při držení ovladačů je potřeba ověřit na Questu 2 a 3.
