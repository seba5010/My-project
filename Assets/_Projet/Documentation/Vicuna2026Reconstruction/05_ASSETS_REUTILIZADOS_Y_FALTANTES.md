# 05 — Assets reutilizados y faltantes

## Reutilizables sin intervención gráfica

| Familia | Assets localizados | Decisión |
|---|---|---|
| Patrimonio inmutable | `decor_monumento_mistral.png`, `decor_torre_bauer.png`, `decor_torre_bauer_night_lit.png` | Reutilizar por referencia; prohibido editar PNG/meta. |
| Iglesia | `facade_iglesia_inmaculada_vicuna.png` y variante nocturna | Candidato reutilizable; validar escala y fachada en captura. |
| Pavimentos | `road_asphalt_vicuna`, `road_cobblestone_elqui`, `floor_vereda_vicuna`, `floor_vereda_podotactil`, `floor_solera_vicuna` | Usar para terreno prototipo sin deformar textura. |
| Mobiliario | `decor_banca_vicuna`, `street_lamp_vicuna`, `_lit`, bolardos y señalética | Reutilizar tras validar orientación, base/collider y emplazamiento. |
| Vegetación | `decor_arbol_pimiento`, `decor_planter_bougainvillea` | Reutilizar; están protegidos por el estándar de calidad, no regenerar. |
| Escenario cultural | `cand_decor_escenario_plaza_mistral.png` | Sigue siendo candidato; no promover sin comparación fotográfica. |

## Faltantes o pendientes de validación

- Tile assets configurados para los pavimentos existentes; hoy se usan principalmente como SpriteRenderer.
- Geometría de encuentros de esquina, cruces, soleras y accesos basada en el trazado final.
- Huellas verificadas de iglesia, Torre, escenario y fachadas.
- Variantes direccionales o puntos de asiento asociados a bancas concretas.
- Revisión visual del escenario cultural y su escala.
- Material de captura aérea/geolocalizada suficiente para clasificar jardines y esculturas por A/B.

No se generó ni modificó arte en este ciclo.
