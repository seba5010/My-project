# Pruebas obligatorias — visibilidad condicional de los objetos

| Caso | Preparación | Resultado esperado |
|---|---|---|
| 01 | Nueva partida, nivel < 12, misión no aceptada | 0/3 escondites, 0 brillitos, 0 marcadores, 0 colliders interactuables |
| 02 | Forzar nivel 12, SIN hablar con Nico | Sigue invisible absolutamente todo |
| 03 | Hablar con Nico y pulsar AHORA NO | Sigue invisible absolutamente todo |
| 04 | Nivel 12 + aceptar misión con Nico | Aparecen exactamente 3 escondites exclusivos |
| 05 | Recoger fragmento rojo | Rojo desaparece, verde y azul siguen, progreso 1/3 |
| 06 | Recoger rojo nuevamente / doble tap Android | No se duplica; progreso sigue 1/3 |
| 07 | Guardar, cerrar Unity/APK y cargar | Rojo no reaparece; verde y azul sí |
| 08 | Recoger 3 fragmentos | Progreso 3/3, no se entrega aún collar equipable |
| 09 | Volver a Nico y cobrar una sola vez | Collar desbloqueado; desaparecen los 3 escondites |
| 10 | Guardar y cargar misión terminada | Ningún escondite reaparece |
| 11 | Cambio de escena antes de aceptar | Los escondites nunca aparecen ni un frame |
| 12 | Cambiar escena durante misión | Se muestra solo lo pendiente; no duplica componentes |
| 13 | Acceder por toque, ratón e interacción móvil | Antes de aceptar no interactúa; después interactúa dentro de rango |
| 14 | Abrir teléfono, inventario, construcción | No aparecen pistas de hallazgo prematuramente |
| 15 | Validar recorrido caminando | Ningún escondite está detrás de colisión ni encima de patrimonio |
| 16 | Nico seleccionado como personaje jugable | No aparece copia incongruente del mismo personaje |
| 17 | Falta QuestManager o SaveManager durante bootstrap | Regla fail-closed: escondites ocultos |
| 18 | Pausa + autoguardado tras recoger | IDs persistidos, objetos ya recolectados ocultos |

**QA automatizada incluida:** `NicoMiracleFragmentVisibilityTests.cs` valida la tabla de verdad de visibilidad. **Pendiente**: PlayMode real/Android, integración con NPC Nico y recompensas, inspección de escenas y posiciones; estas validaciones no están ejecutadas aquí.
