# VDC-WRK-QA-001 — Resultado Runtime

- Resultado global: **PASS**
- Friend ayudante: `alex`
- Salto máximo observado: `0,490` unidades/frame
- Errores de consola: `0`

| Caso | Estado | Duración | Evidencia |
|---|---:|---:|---|
| C0 | PASS | 0,24s | Friend real Alex (alex), outfit ChefBlack, un solo worker y sin dummy. |
| C1 | PASS | 8,72s | rec_queque_chocolate: cocción, mesón y entrega completados; consumo exacto. |
| C2 | PASS | 17,73s | rec_steak produjo dos elaboraciones intermedias, las recogió al inventario y sirvió el plato. |
| C3 | PASS | 16,50s | Retiro físico de ing_mezcla_chocolate desde refrigeración y pedido servido. |
| C7 | PASS | 7,15s | Pedido imposible permaneció bloqueado sin gasto, reserva, excepción ni despacho fantasma. |
| C8 | PASS | 0,05s | Despido/deactivación devuelve el plato al mostrador y libera reservas; movimiento continuo (máx. 0,490). |
