# Iconos de Recetas — Auditoría de iconos en `rec_*.asset`

**Objetivo:** Verificar que cada receta ScriptableObject (`Assets/_Projet/Resources/Recipes/rec_*.asset`) tenga el icono correcto (PNG cuyo nombre coincida con el `recipeID` de la receta).
**Método:** Auditoría de solo lectura. Script `Temp/audit_iconos_recetas.ps1` construye un mapa `guid → .png` a partir de todas las líneas `^guid:` de los archivos `.meta` (14.655 metas leídas, 9.609 PNG mapeados) y audita los 82 archivos `rec_*.asset`, leyendo el campo `icon:` (Sprite) de `RecipeSO.cs:46`.

**Estados definidos:**
- `OK` — El PNG encontrado tiene el mismo nombre que el `recipeID` de la receta (`rec_X.png`).
- `ICONO_DE_OTRA_RECETA` — El PNG empieza con `rec_` pero corresponde a otra receta (a menudo porque dos `.asset` comparten el mismo `guid` de icono).
- `ICONO_GENÉRICO` — El PNG no empieza con `rec_` (es un sprite genérico de ingrediente o del catálogo numérico).
- `SIN_ICONO` — No hay icono asignado / no se encontró PNG.

---

## Resumen de conteos

| Estado | Cantidad |
|---|---:|
| OK | 37 |
| ICONO_DE_OTRA_RECETA | 9 |
| ICONO_GENÉRICO | 36 |
| SIN_ICONO | 0 |
| **Total** | **82** |

---

## Tabla completa de auditoría (82 recetas)

| # | Receta | GUID | PNG encontrado | Estado |
|---|---|---|---|---|
| 1 | rec_anticuchos | 2a5ffb3536944358b01b299db2cc6e25 | rec_anticuchos.png | OK |
| 2 | rec_apple_pie | 5bdefd35ed6f63246988b935d6ecb439 | 05_apple_pie.png | ICONO_GENÉRICO |
| 3 | rec_arroz_con_leche | 4392897289aa40548f3969bf81c12cb8 | rec_arroz_con_leche.png | OK |
| 4 | rec_as_italiano | de2c95467c604516879be20071a61012 | rec_as_italiano.png | OK |
| 5 | rec_asado_parrillero | 68ac6fd85905e6822634d77bdfb4053e | rec_asado_parrillero.png | OK |
| 6 | rec_ave_palta | 22954cbc572b4630a87ea0a0afa53362 | rec_ave_palta.png | OK |
| 7 | rec_barros_jarpa | 6b8f726202a44201bcb64610c1536a1f | rec_barros_jarpa.png | OK |
| 8 | rec_barros_luco | 66d211c2b30547b2b1ba0ceeefebd1b7 | rec_barros_luco.png | OK |
| 9 | rec_bebida_frutilla | d52341647e1e5685bea8b1d40ad0447e | prep_strawberry_cake.png | ICONO_GENÉRICO |
| 10 | rec_bebida_mandarina | bbed67ae18622d244829051d476b9552 | mandarin.png | ICONO_GENÉRICO |
| 11 | rec_bebida_manzana | 053b1536ade995e4e8e797bb20f4c25e | apple_red.png | ICONO_GENÉRICO |
| 12 | rec_burger | dfc7a2ffad7f6744a94b20189f4fc040 | 15_burger.png | ICONO_GENÉRICO |
| 13 | rec_cabrito_al_jugo | 072d0b5138eb4f5e8dca81384d7b5ede | rec_cabrito_al_jugo.png | OK |
| 14 | rec_cafe | b843c9ac32214ac3bbb373932bf4477e | ing_leche.png | ICONO_GENÉRICO |
| 15 | rec_caldillo_de_congrio | bcdc9b3105cc4b7a9cc24fd21cf42543 | rec_caldillo_de_congrio.png | OK |
| 16 | rec_calzones_rotos | e5f60718293a4b5c6d7e8f90a1b2c3d4 | rec_roscas.png | ICONO_DE_OTRA_RECETA |
| 17 | rec_carbonada | 47368ecc3e324bc0bb856890ffaeda6e | rec_carbonada.png | OK |
| 18 | rec_cazuela | 57e072501affe4437c409ce1655e197c | rec_cazuela.png | OK |
| 19 | rec_cazuela_pollo | 9d059565293b454b8741b2ccac972d73 | rec_cazuela_pollo.png | OK |
| 20 | rec_cazuela_vacuno | 57e072501affe4437c409ce1655e197c | rec_cazuela.png | ICONO_DE_OTRA_RECETA |
| 21 | rec_chacarero | dfc7a2ffad7f6744a94b20189f4fc040 | 15_burger.png | ICONO_GENÉRICO |
| 22 | rec_chapaleles | 13772b4429730af4ab63c10011d9fdaa | 65_loafbread.png | ICONO_GENÉRICO |
| 23 | rec_charquican | 9326c38c41c45b0bed3c66027200237e | rec_charquican.png | OK |
| 24 | rec_charquican_con_huevo | 9326c38c41c45b0bed3c66027200237e | rec_charquican.png | ICONO_DE_OTRA_RECETA |
| 25 | rec_chupe_de_jaiba | 3558f4b9f5a747a08845dccc36d1cd14 | rec_chupe_de_jaiba.png | OK |
| 26 | rec_churrasca_queso_cabra | 707f2ca876c2401093d792d3b84a88a7 | rec_churrasca_queso_cabra.png | OK |
| 27 | rec_churrasco_italiano | dfc7a2ffad7f6744a94b20189f4fc040 | 15_burger.png | ICONO_GENÉRICO |
| 28 | rec_completo_completo | 66189e681261a9744a7adec38e2069bf | 54_hotdog.png | ICONO_GENÉRICO |
| 29 | rec_completo_dinamico | 66189e681261a9744a7adec38e2069bf | 54_hotdog.png | ICONO_GENÉRICO |
| 30 | rec_completo_italiano | 3e0184eb3aea4694acbe58d38dba831a | rec_completo_italiano.png | OK |
| 31 | rec_costillar_de_cerdo | 202d3f8a6e2414f43a6ecf6e4a3e763f | 95_steak.png | ICONO_GENÉRICO |
| 32 | rec_curanto_en_olla | ee6c73322811186489feada1fee4e065 | 88_salmon.png | ICONO_GENÉRICO |
| 33 | rec_dobladitas | 13772b4429730af4ab63c10011d9fdaa | 65_loafbread.png | ICONO_GENÉRICO |
| 34 | rec_dulce_papaya_elqui | 50f3c8b759a2400183669eb7994bc592 | rec_dulce_papaya.png | ICONO_DE_OTRA_RECETA |
| 35 | rec_empanada_camaron_queso | 9409aaa1aa684c418a40eef1e2efb823 | rec_empanada_camaron_queso.png | OK |
| 36 | rec_empanada_mariscos | 269deb7410e2483996fe8f9fa7eac6ee | rec_empanada_mariscos.png | OK |
| 37 | rec_empanada_pino | 136580194180638081e30dfce520b865 | rec_empanada_pino.png | OK |
| 38 | rec_empanada_queso | 372a0d7acac94d058ee6267bcc84e0ce | rec_empanada_queso.png | OK |
| 39 | rec_empanada_secreta_elqui | 136580194180638081e30dfce520b865 | rec_empanada_pino.png | ICONO_DE_OTRA_RECETA |
| 40 | rec_ensalada_chilena | b5c1ebb4be3a42ffbf9dd9809e65c989 | rec_ensalada_chilena.png | OK |
| 41 | rec_fries | 501f931011674cf43b96ef4c7c066b87 | 44_frenchfries.png | ICONO_GENÉRICO |
| 42 | rec_hallulla | 13772b4429730af4ab63c10011d9fdaa | 65_loafbread.png | ICONO_GENÉRICO |
| 43 | rec_hotdog | 66189e681261a9744a7adec38e2069bf | 54_hotdog.png | ICONO_GENÉRICO |
| 44 | rec_humitas | fd3e23bacfcf4eb39fd156ed8e4e985e | rec_humitas.png | OK |
| 45 | rec_kuchen_de_manzana | 63ea17a6238c6ac489fcad8141303f63 | 90_strawberrycake.png | ICONO_GENÉRICO |
| 46 | rec_leche_asada | 72089d7a504358be5883181d6afa7080 | rec_leche_asada.png | OK |
| 47 | rec_lemon_pie | 72da4b53351223c40a5189a0f225cfca | 63_lemonpie.png | ICONO_GENÉRICO |
| 48 | rec_lentejas_con_longaniza | ea43733c4e4d4cb695d5622cf662c263 | rec_lentejas_con_longaniza.png | OK |
| 49 | rec_lomito_italiano | dfc7a2ffad7f6744a94b20189f4fc040 | 15_burger.png | ICONO_GENÉRICO |
| 50 | rec_longaniza_con_papas | a411000100024f9c84a176da6900f801 | rec_longaniza_con_papas.png | OK |
| 51 | rec_machas_a_la_parmesana | ee6c73322811186489feada1fee4e065 | 88_salmon.png | ICONO_GENÉRICO |
| 52 | rec_milcao | 6f77a8ab778ece44b8d6d3887d88f74e | 77_potatochips.png | ICONO_GENÉRICO |
| 53 | rec_mote_con_huesillos | c653c0b9d9ac90ef5d8b0a85306a777c | rec_mote_huesillos.png | ICONO_DE_OTRA_RECETA |
| 54 | rec_mote_huesillos | c653c0b9d9ac90ef5d8b0a85306a777c | rec_mote_huesillos.png | OK |
| 55 | rec_paila_marina | a411000100024f9c84a176da6900f807 | rec_paila_marina.png | OK |
| 56 | rec_pan_amasado | a411000100024f9c84a176da6900f805 | rec_pan_amasado.png | OK |
| 57 | rec_pantrucas | be96f52609354805b744c77cf7f31834 | rec_pantrucas.png | OK |
| 58 | rec_pastel_choclo | f9188a7b43a17680c2c2eceaf6b0bf5f | rec_pastel_choclo.png | OK |
| 59 | rec_pastel_choclo_abuela | f9188a7b43a17680c2c2eceaf6b0bf5f | rec_pastel_choclo.png | ICONO_DE_OTRA_RECETA |
| 60 | rec_pastel_de_choclo | f9188a7b43a17680c2c2eceaf6b0bf5f | rec_pastel_choclo.png | ICONO_DE_OTRA_RECETA |
| 61 | rec_pebre | dcefa23753b94a60a6a98a34cf572a44 | ing_pebre.png | ICONO_GENÉRICO |
| 62 | rec_pescado_frito | 95d4f18fba554428a680145424328010 | ing_pescado_frito.png | ICONO_GENÉRICO |
| 63 | rec_pizza | 725ba7d8f7791844597b7f99410d465b | 81_pizza.png | ICONO_GENÉRICO |
| 64 | rec_pollo_frito | 406308a678524cfeadd1b928c914499b | ing_pollo_frito.png | ICONO_GENÉRICO |
| 65 | rec_porotos_con_riendas | 910b8b5685f54ddca51fd9bc2ef4efb1 | rec_porotos_con_riendas.png | OK |
| 66 | rec_porotos_granados | 300b122b9de694ba6df7a680cebb96e1 | rec_porotos_granados.png | OK |
| 67 | rec_prietas_con_papas | a411000100024f9c84a176da6900f803 | rec_prietas_con_papas.png | OK |
| 68 | rec_pulmay | ee6c73322811186489feada1fee4e065 | 88_salmon.png | ICONO_GENÉRICO |
| 69 | rec_queque_chocolate | 48c394bce8be76d4a8de4b504f1b9293 | 26_chocolate.png | ICONO_GENÉRICO |
| 70 | rec_ramen | 4a3242773f57b9e4c8badc1f182b3bd7 | 87_ramen.png | ICONO_GENÉRICO |
| 71 | rec_roscas | e5f60718293a4b5c6d7e8f90a1b2c3d4 | rec_roscas.png | OK |
| 72 | rec_salmon_grill | aed4ea23fe624b098316464d950b29a3 | ing_salmon_asado.png | ICONO_GENÉRICO |
| 73 | rec_sopaipillas | 81ad00fb69ca49bc804128fa70fc9fea | rec_sopaipillas_pasadas.png | ICONO_DE_OTRA_RECETA |
| 74 | rec_sopaipillas_pasadas | 81ad00fb69ca49bc804128fa70fc9fea | rec_sopaipillas_pasadas.png | OK |
| 75 | rec_steak | 202d3f8a6e2414f43a6ecf6e4a3e763f | 95_steak.png | ICONO_GENÉRICO |
| 76 | rec_strawberry_cake | 63ea17a6238c6ac489fcad8141303f63 | 90_strawberrycake.png | ICONO_GENÉRICO |
| 77 | rec_sushi | 1dc963a52ed74b74fa37caeaaf4e0160 | 97_sushi.png | ICONO_GENÉRICO |
| 78 | rec_tacos | f0641148e6c23994cba0399745dd10b9 | 99_taco.png | ICONO_GENÉRICO |
| 79 | rec_te | 00494ee3b46e495c84a176da6900f8d6 | rec_te.png | OK |
| 80 | rec_tomatican | b30875a6fddb4e6dacd0bb83100bd845 | rec_tomatican.png | OK |
| 81 | rec_tostadas | 13772b4429730af4ab63c10011d9fdaa | 65_loafbread.png | ICONO_GENÉRICO |
| 82 | rec_waffle | 03193a36ca762094198cf0bbe5bd4f68 | 101_waffle.png | ICONO_GENÉRICO |

---

## Hallazgos principales

### GUIDs de icono compartidos entre recetas (ICONO_DE_OTRA_RECETA)

Estos pares de recetas apuntan al mismo `guid` de icono, por lo que una de ellas muestra el icono de la otra:

| GUID compartido | PNG | Receta OK (dueña del icono) | Receta con icono ajeno |
|---|---|---|---|
| `e5f60718293a4b5c6d7e8f90a1b2c3d4` | `rec_roscas.png` | `rec_roscas` | `rec_calzones_rotos` |
| `57e072501affe4437c409ce1655e197c` | `rec_cazuela.png` | `rec_cazuela` | `rec_cazuela_vacuno` |
| `9326c38c41c45b0bed3c66027200237e` | `rec_charquican.png` | `rec_charquican` | `rec_charquican_con_huevo` |
| `136580194180638081e30dfce520b865` | `rec_empanada_pino.png` | `rec_empanada_pino` | `rec_empanada_secreta_elqui` |
| `c653c0b9d9ac90ef5d8b0a85306a777c` | `rec_mote_huesillos.png` | `rec_mote_huesillos` | `rec_mote_con_huesillos` |
| `f9188a7b43a17680c2c2eceaf6b0bf5f` | `rec_pastel_choclo.png` | `rec_pastel_choclo` | `rec_pastel_choclo_abuela`, `rec_pastel_de_choclo` |
| `81ad00fb69ca49bc804128fa70fc9fea` | `rec_sopaipillas_pasadas.png` | `rec_sopaipillas_pasadas` | `rec_sopaipillas` |
| `50f3c8b759a2400183669eb7994bc592` | `rec_dulce_papaya.png` | (desconocida) | `rec_dulce_papaya_elqui` |

### Iconos genéricos repetidos (mismo PNG para varias recetas)

| PNG | Recetas que lo usan (ICONO_GENÉRICO) |
|---|---|
| `15_burger.png` | rec_burger, rec_chacarero, rec_churrasco_italiano, rec_lomito_italiano |
| `54_hotdog.png` | rec_completo_completo, rec_completo_dinamico, rec_hotdog |
| `65_loafbread.png` | rec_chapaleles, rec_dobladitas, rec_hallulla, rec_tostadas |
| `95_steak.png` | rec_costillar_de_cerdo, rec_steak |
| `88_salmon.png` | rec_curanto_en_olla, rec_machas_a_la_parmesana, rec_pulmay |
| `63ea17a6238c6ac489fcad8141303f63` → `90_strawberrycake.png` | rec_kuchen_de_manzana, rec_strawberry_cake |
| `a4110001...f801/5/7` → rec_*.png (OK) | rec_longaniza_con_papas, rec_paila_marina, rec_pan_amasado, rec_prietas_con_papas (mismo prefijo de guid pero distinto final, cada una con su propio PNG OK) |

### Casos pendientes del punto de control anterior (confirmados)

- `rec_milcao` → guid `6f77a8ab778ece44b8d6d3887d88f74e` → `77_potatochips.png` → **ICONO_GENÉRICO**
- `rec_humitas` → guid `fd3e23bacfcf4eb39fd156ed8e4e985e` → `rec_humitas.png` → **OK**

### Sin iconos faltantes

`SIN_ICONO: 0` — todas las 82 recetas tienen un sprite de icono asignado y resoluble.

---

**Nota de solo lectura:** Esta auditoría no modificó código, archivos `.asset`, `.meta` ni arte. Los datos provienen únicamente de lectura del repositorio y del CSV `Temp/iconos_recetas_audit.csv`.
