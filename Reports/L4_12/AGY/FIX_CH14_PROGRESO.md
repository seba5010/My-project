# FIX_CH14_PROGRESO (L4_12 / AGY)

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Alcance**: `Assets/_Projet/Scripts/Narrative/Chapters/` (CH01 a CH16) y prueba EditMode nueva en `Assets/_Projet/Scripts/Core/Editor/FixCh14ProgresoEditModeTests.cs`.
- **Nota de contrato de API**: Todos los capítulos CH03..CH16 exponen `public int GetProgress()` en rango `0..100` (y `Chapter01_02_PrimerFuego` expone `GetCombinedProgress()` en `0..100`), verificado por pruebas existentes (`FirstHelperEditModeTests` espera `0` y `20`). Se preserva la firma `int` en `[0, 100]`.
- **No ejecutado**: Unity EditMode/PlayMode (`NOT_RUN` por restricción de la tarea) ni comandos de escritura `git`.

## Tabla de capítulos revisados (CH01 a CH16)

| Capítulo | Archivo | Fórmula actual | Problema detectado | Corrección aplicada |
|---|---|---|---|---|
| CH01-CH02 | `Chapter01_02_PrimerFuego.cs` (`GetCombinedProgress`) | Suma discreta por `ChapterState` (50/25 para CH01 + 50/25/10 para CH02). | Ninguno: rango 0..100, sin divisiones, llega a 100 solo al completar ambos y es estable al reabrir. | Sin cambios. |
| CH03 | `Chapter03_IngredienteFaltante.cs` (`GetProgress`) | `30*uniqueSuppliers/3 + 30*stockedIngredients/criticalIngredients.Count + 40*ordersCompletedWithIngredients/10`, clamp `0..100`. | Posible división por cero si `criticalIngredients` está vacío o nulo. | Guarda `if (criticalIngredients != null && criticalIngredients.Count > 0)`. |
| CH04 | `Chapter04_HelperFriend.cs` (`GetProgress`) | `(helperContracted ? 20 : 0) + 50*helperOrdersServed/10 + 30*helperServiceTime/60`, clamp `0..100`. | Ninguno: denominadores constantes positivos, validado por `FirstHelperEditModeTests`. | Sin cambios. |
| CH05 | `Chapter05_MemoriaServicios.cs` (`GetProgress`) | `40*totalPlatosServidos/50 + 30*recetasMaestria5Estrellas/20 + 30*clientesUnicosAtendidos/25`, clamp `0..100`. | Ninguno: denominadores constantes positivos. | Sin cambios. |
| CH06 | `Chapter06_ModoFrenesi.cs` (`GetProgress`) | `40*frenzyActivations/1 + 30*totalFrenzyDurationMinutes/35 + 30*goldDuringFrenzy/100`, clamp `0..100`. | Ninguno: denominadores constantes positivos. | Sin cambios. |
| CH07 | `Chapter07_ReputacionResenas.cs` (`GetProgress`) | `40*reputacionEstrellas/3 + 30*totalClientesServidos/100 + 30*totalPropinas/500`, clamp `0..100`. | Ninguno: denominadores constantes positivos. | Sin cambios. |
| CH08 | `Chapter08_ResenasFeedback.cs` (`GetProgress`) | `40*totalReseñas/metaReseñas + 30*GetPorcentajeReseñasPositivas()*100f + 30*calificacionPromedio/5f`, clamp `0..100`. | **Bug claro**: `GetPorcentajeReseñasPositivas()` ya devuelve `0..1`; multiplicar por `100f` disparaba el término a `3000` y saturaba `GetProgress()` a `100` con una sola reseña positiva. Además faltaba guarda `metaReseñas > 0`. | Eliminado `* 100f` en el término de porcentaje positivo y agregada guarda `if (metaReseñas > 0)`. |
| CH09 | `Chapter09_InventoryIngredientes.cs` (`GetProgress`) | `50*totalIngredientesDiferentes/5 + 30*stockTotalAcumulado/100 + 20*ingredientesCriticos.Count/5`, clamp `0..100`. | Ninguno: denominadores constantes positivos (`ingredientesCriticos` inicializada inline). | Sin cambios. |
| CH10 | `Chapter10_SistemaPedidos.cs` (`GetProgress`) | `50*totalPedidosProcesados/30 + 30*(1 - pedidosEnColaActual/tamanioMaximoCola) + 20*(1 - tiempoPromedio/tiempoMaximoEspera)`, clamp `0..100`. | Posible división por cero si `tamanioMaximoCola <= 0` o `tiempoMaximoEspera <= 0f`. | Agregadas guardas `if (tamanioMaximoCola > 0)` e `if (tiempoMaximoEspera > 0f)`. |
| CH11 | `Chapter11_ProgresionFinal.cs` (`GetProgress`) | `40*nivelActual/nivelMaximoCampaña + 30*experienciaActual/experienciaSiguienteNivel + 30*totalPlatosCampaña/500`, clamp `0..100`. | Posible división por cero si `nivelMaximoCampaña <= 0` o `experienciaSiguienteNivel <= 0`. | Agregadas guardas `if (nivelMaximoCampaña > 0)` e `if (experienciaSiguienteNivel > 0)`. |
| CH12 | `Chapter12_CampanaCompleta.cs` (`GetProgress`) | `40*capitulosDesbloqueados/totalCapítulosCampaña + 30*estrellasFinales/estrellasMaximas + 30*puntuacionFinalTotal/100`, clamp `0..100`. | Posible división por cero si `totalCapítulosCampaña <= 0` o `estrellasMaximas <= 0`. | Agregadas guardas `if (totalCapítulosCampaña > 0)` e `if (estrellasMaximas > 0)`. |
| CH13 | `Chapter13_SistemaMisiones.cs` (`GetProgress`) | `50*totalMisionesCompletadas/totalMisionesCampaña + 25*totalMisionesActivas/5 + 25*progresoPromedio`, clamp `0..100`. | Posible división por cero si `totalMisionesCampaña <= 0`. | Agregada guarda `if (totalMisionesCampaña > 0)`. |
| **CH14** | `Chapter14_LogrosTrofeos.cs` (`GetProgress` + `ActualizarProgresoLogro`) | `60*totalLogrosDesbloqueados/totalLogrosDisponibles + 40*RoundToInt(progresoGeneral*100f)`, clamp `0..100`. | **Múltiples bugs**: (1) `progresoGeneral` ya está en `0..1`, por lo que `* 100f` multiplicaba `40` hasta `4000` y saturaba `GetProgress()` a `100` con 1 solo logro tras reabrir; (2) `totalLogrosDisponibles = 30` vs `17` logros reales en `InicializarLogrosPorDefecto()`, impidiendo llegar a `100` al completar los 17; (3) `ActualizarProgresoLogro` no actualizaba `progresoGeneral`, causando salto al reabrir; (4) posible división por cero si `total <= 0`. | `GetProgress()` calcula `Mathf.Clamp(Mathf.RoundToInt(100f * desbloqueados / total), 0, 100)` usando `definicionesLogros.Count` (fallback `totalLogrosDisponibles`), con guarda `total <= 0` (retorna `ch14Unlocked ? 100 : 0`) y reconciliación de `desbloqueados` contra `definicionesLogros`. Además `ActualizarProgresoLogro` actualiza `progresoGeneral = CalcularProgresoGeneral()` (y `save.progresoGeneral`). |
| CH15 | `Chapter15_EventosEstacionales.cs` (`GetProgress`) | `50*eventosEstacionalesActivados/totalEstacionesAño + 30*porcentajeCompletados + 20*(int)estacionActual/3`, clamp `0..100`. | Posible división por cero si `totalEstacionesAño <= 0` y posible NRE si `historialEventos` o algún elemento es nulo. | Agregada guarda `if (totalEstacionesAño > 0)` y validación de nulidad en `historialEventos`. |
| CH16 | `Chapter16_MiniJuegosOpcionales.cs` (`GetProgress`) | `60*totalMiniJuegosGanados/totalMiniJuegosMeta + 25*totalMiniJuegosJugados/(totalMiniJuegosMeta*2) + 15*tasaExito`, clamp `0..100`. | Posible división por cero si `totalMiniJuegosMeta <= 0`. | Agregada guarda `if (totalMiniJuegosMeta > 0)` cubriendo ambos términos. |

## Pruebas agregadas

- `Assets/_Projet/Scripts/Core/Editor/FixCh14ProgresoEditModeTests.cs` (`[Category("VDC_L4_12_FIX_CH14_PROGRESO")]`):
  - `CH14_GetProgress_IsProportional_Reaches100OnFullCompletion_AndIsStableOnReopen`
  - `CH14_GetProgress_ZeroTotals_DoesNotDivideByZero`
  - `CH08_GetProgress_OnePositiveReview_DoesNotJumpTo100`
  - `Chapters03To16_GetProgress_ZeroDenominators_StayWithin0And100`
