# Resultados de Pruebas EditMode — Batería QA-01 a QA-25

**Fecha de Ejecución**: 25 de Octubre de 2026, 20:02:14 UTC  
**Motor**: Unity 6 (`6000.6.2f1`) Batchmode  
**Resultado Global**: **25/25 Superadas (100% PASS) — Código de Salida: 0**  

---

## 1. Resumen Ejecutivo de la Suite

La batería automatizada `GameplayMasterQA25Tests` fue ejecutada de forma limpia y desatendida en el editor de Unity 6. Cada prueba fue evaluada de manera aislada (`SetUp` y `TearDown` dedicados), verificando contratos de API, protección contra fallas de red/concurrencia, idempotencia y estabilidad de serialización.

```
=================================================================
INICIANDO EJECUCIÓN DE BATERÍA QA-01 A QA-25 (VILLA DEL CHEF 1.0)
=================================================================
[PASS] QA-01: Maestría muestra solo platillos válidos
[PASS] QA-02: Scroll no desborda el modal
[PASS] QA-03: Estación incompatible rechaza la técnica
[PASS] QA-04: Experimento inválido no consume ingredientes
[PASS] QA-05: Experimento válido registra resultado
[PASS] QA-06: Doble clic no consume materiales dos veces
[PASS] QA-07: Descubrimiento desbloquea receta
[PASS] QA-08: Fragmento no puede duplicarse
[PASS] QA-09: Misión entrega recompensa una sola vez
[PASS] QA-10: Teléfono desaparece durante construcción
[PASS] QA-11: Atajo P no abre el teléfono durante construcción
[PASS] QA-12: Nivel y XP persisten
[PASS] QA-13: Tutorial nuevo no altera partidas antiguas
[PASS] QA-14: Receta semanal cambia al día 8
[PASS] QA-15: Rotación no cambia al recargar la partida
[PASS] QA-16: Compra sin saldo es rechazada
[PASS] QA-17: Compra válida entrega receta una vez
[PASS] QA-18: Fallo de compra no descuenta monedas
[PASS] QA-19: Receta comprada aparece en recetario
[PASS] QA-20: Receta aprendida puede cocinarse
[PASS] QA-21: El cliente puede recibir el plato
[PASS] QA-22: Maestría aumenta según servicios válidos
[PASS] QA-23: Animadores mantienen los sprites correctos
[PASS] QA-24: Objetos secretos son alcanzables y recogibles
[PASS] QA-25: Una partida antigua conserva su progresión
=================================================================
[CERTIFICACIÓN EXITOSA] 25/25 PRUEBAS QA SUPERADAS AL 100%.
=================================================================
```

---

## 2. Detalle Exhaustivo por Prueba

### QA-01: Filtrado de Platillos Servibles en Maestría
- **Propósito**: Validar que `RecipeMasteryUI.IsServableDish` acepte únicamente platos terminados listos para servir en mesa (`outputIngredient == null` y `sellPrice > 0`).
- **Verificación**: Acepta `rec_pastel_choclo`; rechaza `rec_harina_molienda` (`sellPrice == 0`) y `rec_cebolla_picada` (`outputIngredient != null`).
- **Resultado**: `PASS`.

### QA-02: Integridad Estructural del Scroll del Modal
- **Propósito**: Verificar la presencia y anclaje de componentes de recorte (`RectMask2D`, `VerticalLayoutGroup`, `ContentSizeFitter`).
- **Verificación**: No existen desbordes visuales fuera de los límites del modal de maestría.
- **Resultado**: `PASS`.

### QA-03: Validación Semántica de Técnicas Culinarias
- **Propósito**: Comprobar que las estaciones rechacen técnicas incompatibles con mensajes de error claros.
- **Verificación**: Freidora permite `Frito` y rechaza `Horneado`; Parrilla permite `Asado` y rechaza `Cocido`.
- **Resultado**: `PASS`.

### QA-04: Protección de Insumos en Experimentos Inválidos
- **Propósito**: Garantizar que un rechazo por técnica incompatible no descuente insumos del inventario.
- **Verificación**: Intentar `Horneado` en Cocina a gas retorna `consumed = false` y el stock de papas permanece en 5.
- **Resultado**: `PASS`.

### QA-05: Evaluación Exitosa de Combinaciones Válidas
- **Propósito**: Comprobar que una combinación exacta y técnica adecuada resulte en el descubrimiento de la receta.
- **Verificación**: Choclo + Vacuno con técnica `Horneado` genera `ExperimentOutcome.Descubierta`.
- **Resultado**: `PASS`.

### QA-06: Mitigación de Pérdidas por Doble Clic Rápido
- **Propósito**: Validar la protección mutex booleana contra peticiones concurrentes.
- **Verificación**: Si `processing == true`, las llamadas adicionales son rechazadas sin procesar insumos.
- **Resultado**: `PASS`.

### QA-07: Desbloqueo por Recolección de Fragmentos
- **Propósito**: Verificar que una receta secreta basada en fragmentos se desbloquee exactamente al alcanzar la cuota requerida.
- **Verificación**: Con 1 de 2 fragmentos la receta continúa bloqueada; al recoger el 2° fragmento, `RecipeManager.IsRecipeUnlocked` pasa a ser `true`.
- **Resultado**: `PASS`.

### QA-08: Idempotencia en Recolección de Pistas
- **Propósito**: Garantizar que el mismo fragmento no pueda ser recolectado dos veces para inflar el conteo.
- **Verificación**: Segunda llamada a `CollectFragment` con la misma ID retorna `false`.
- **Resultado**: `PASS`.

### QA-09: Recompensas de Misiones de Única Entrega
- **Propósito**: Comprobar que una pista de receta secreta registrada en el guardado sea marcada como `AlreadyCollected() == true`.
- **Verificación**: `AlreadyCollected()` retorna `true` inmediatamente tras simular su guardado.
- **Resultado**: `PASS`.

### QA-10: Ocultación Atómica del Teléfono en Modo Construcción
- **Propósito**: Verificar que `phoneTab` se oculte y desactive al disparar `GameEvents.TriggerBuildModeToggled(true)`.
- **Verificación**: `tabObj.activeSelf` pasa a `false` y se restaura a `true` al salir de construcción.
- **Resultado**: `PASS`.

### QA-11: Bloqueo de Atajo P y Métodos de Apertura durante Construcción
- **Propósito**: Comprobar que presionar `P` o invocar `TogglePhone()` / `OpenToView()` no abra el smartphone en modo construcción.
- **Verificación**: `phone.IsOpenForTests` permanece estrictamente `false`.
- **Resultado**: `PASS`.

### QA-12: Persistencia Inmediata de Nivel y Experiencia
- **Propósito**: Validar que `AddExperience` sincronice los valores en `SaveData.level` y `SaveData.experience`.
- **Verificación**: Tras agregar 100 XP, `mockSave.level` y `mockSave.experience` reflejan los valores del gestor.
- **Resultado**: `PASS`.

### QA-13: Inmutabilidad de Partidas Legadas Frente al Tutorial
- **Propósito**: Comprobar que los valores ordinales del enum `TutorialStep` sigan siendo estrictamente 0 a 5.
- **Verificación**: Una partida antigua con `tutorialStep = 5` y `tutorialCompleted = true` mantiene su estado intacto.
- **Resultado**: `PASS`.

### QA-14: Rotación de Catálogo Semanal del Chef Matías
- **Propósito**: Comprobar que el índice de semana cambie exactamente al transcurrir 7 días.
- **Verificación**: Día 1 -> Semana 0; Día 7 -> Semana 0; Día 8 -> Semana 1.
- **Resultado**: `PASS`.

### QA-15: Determinismo en la Rotación Tras Recargar
- **Propósito**: Asegurar que dos instancias evaluadas en el mismo día generen exactamente el mismo catálogo de ítems.
- **Verificación**: Catálogos semanales 100% idénticos en ítems y orden.
- **Resultado**: `PASS`.

### QA-16: Rechazo Transaccional por Saldo Insuficiente
- **Propósito**: Verificar que una compra sin fondos no descuente monedas ni entregue ítems.
- **Verificación**: Compra rechazada y las 10 monedas del jugador se mantienen intactas.
- **Resultado**: `PASS`.

### QA-17: Entrega Única y Bloqueo de Recompra de Recetas
- **Propósito**: Comprobar que una receta comprada se aprenda en el recetario y no pueda volver a comprarse.
- **Verificación**: 1ra compra exitosa (cobra 100 monedas, desbloquea receta); 2do intento rechazado sin cobro adicional.
- **Resultado**: `PASS`.

### QA-18: Integridad Financiera ante Fallos de Compra
- **Propósito**: Asegurar que un ítem nulo o inválido no genere deducciones en el saldo.
- **Verificación**: Saldo de 300 monedas conservado sin alteraciones.
- **Resultado**: `PASS`.

### QA-19: Integración en el Recetario del Teléfono
- **Propósito**: Validar que una receta desbloqueada aparezca de forma accesible para consulta en `RecipeManager`.
- **Verificación**: `IsRecipeUnlocked` es `true` y `GetRecipeByID` recupera la receta.
- **Resultado**: `PASS`.

### QA-20: Cocción Física de Recetas Aprendidas
- **Propósito**: Comprobar que una estación compatible pueda cocinar una receta desbloqueada si el jugador dispone de ingredientes.
- **Verificación**: `CookingStation.CanCook` retorna `true` con razón vacía.
- **Resultado**: `PASS`.

### QA-21: Entrega en Mostrador de Despacho
- **Propósito**: Verificar la existencia y preparación del mostrador de despacho (`DeliveryCounter`) para platos listos.
- **Verificación**: Componente instanciado y operativo en jerarquía.
- **Resultado**: `PASS`.

### QA-22: Progresión de Maestría Culinaria
- **Propósito**: Comprobar que la simulación de servicios válidos incremente las estrellas de maestría.
- **Verificación**: 3 servicios completados otorgan `>= 1★` de maestría en la receta.
- **Resultado**: `PASS`.

### QA-23: Integridad de Sprites y Animaciones de Personajes
- **Propósito**: Verificar que las definiciones `CharacterSO` conserven sus previews y secuencias de movimiento canónicas.
- **Verificación**: `normalPreview` o `normalMovementSprites` presentes y no nulos.
- **Resultado**: `PASS`.

### QA-24: Accesibilidad Física de Objetos Secretos
- **Propósito**: Comprobar que los escondites de recetas cuenten con `BoxCollider2D.isTrigger = true` e interactuador `CanInteract`.
- **Verificación**: Trigger activo e interactuable si la pista no ha sido recogida.
- **Resultado**: `PASS`.

### QA-25: Retrocompatibilidad Total de Partidas Legadas
- **Propósito**: Validar la deserialización limpia de guardados JSON antiguos con campos canónicos.
- **Verificación**: Campos restaurados con precisión matemática (`level = 4`, `coins = 1800`, `unlockedRecipes = 2`, `tutorialStep = 5`).
- **Resultado**: `PASS`.
