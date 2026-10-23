# 01 — Auditoría inicial de reconstrucción Vicuña 2026

La auditoría técnica detallada y las diez respuestas obligatorias están en [AUDITORIA_ESCENARIO_VICUNA_ANTES.md](AUDITORIA_ESCENARIO_VICUNA_ANTES.md).

## Resultado ejecutivo

- **NO-GO** para sustituir `02_Restaurant.unity`.
- **GO controlado** para desarrollar `02_Restaurant_Vicuna2026_Prototype.unity` como copia aislada y fuera de Build Settings.
- Riesgo principal: `VicunaCityWorldManager.BuildOrRebuildCity` borra todas sus raíces aun cuando el llamador solicita `false`, y `RestaurantBootstrap` puede crear ese gestor en runtime.
- La escena alternativa actual es una maqueta horneada de 1.188 GameObjects/1.164 SpriteRenderers y no contiene el jugador funcional.
- Los hashes de Gabriela Mistral v5 y Torre Bauer v4 fueron comprobados y continúan intactos.
- Se añadió una autoridad espacial sin efectos automáticos sobre escenas: `VicunaWorldCoordinateSystem`.
- Se añadieron siete pruebas focales que cubren topología, Torre fuera de plaza, bounds, conversión y hashes patrimoniales.

## Estado por ciclo

| Ciclo | Estado | Evidencia |
|---|---|---|
| 1 — Auditoría | Completado técnicamente; pendiente captura baseline nueva | Informe detallado y mediciones YAML/JSON. |
| 2 — Cartografía | En curso | OSM local verificado; falta cerrar comparativa fotográfica y huellas. |
| 3 — Terreno | No iniciado | No existe aún prototipo seguro. |
| 4–10 | No iniciados | Prohibido declararlos completos sin escena jugable y evidencia Unity. |

La aprobación estética sigue perteneciendo exclusivamente al propietario.
