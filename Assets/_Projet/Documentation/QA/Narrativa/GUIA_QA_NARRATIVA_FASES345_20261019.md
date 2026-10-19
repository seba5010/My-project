# Guía de QA — Narrativa de Comerciantes, Fases 3-5 (Play Mode)

**Fecha:** 19 de octubre de 2026
**Autor:** OpenCode (apoyo) — entrega `VDC-NARRATIVA-FASES345-01`
**Versión objetivo:** Unity 6000.6.2f1 · escena `02_Restaurant` (o ruta normal `00_Boot → 01_MainMenu → 02_Restaurant`)
**Vigencia:** nueva (complementa `GUIA_QA_GENERADOR_COMERCIANTES_20261018.md` y `GUIA_QA_ARCOS_COMERCIANTES_20261018.md`)

---

## 1. Alcance

Verificar en Play Mode la experiencia narrativa completa de los 7 comerciantes tras las Fases 3-5:

1. **Aceptación de misiones de arco desde el puesto del comerciante** (las misiones de arco ya **no** aparecen solas en el diario).
2. **Orden correlativo** `_01 → _02 → _03` y **actitud requerida** en el capítulo final.
3. **Relación (0-10)** y **capítulo de historia (0-3)** visibles en la interfaz.
4. **Selector de actitud** del jugador (Pragmático / Curioso / Acogedor) y sus variantes de diálogo en español chileno.
5. **Persistencia** del estado narrativo al guardar/cargar.

> La parte automatizada ya está cubierta: `MerchantNarrativeEditModeTests` (10/10) y suite EditMode completa (20/20), ejecutada en batch headless el 19/10/2026. Esta guía cubre lo **visual e interactivo**.

---

## 2. Precondiciones

- Editor de Unity con el proyecto abierto (solo lectura + Play Mode; no se edita escena).
- Partida nueva recomendada para P1-P7 (borrar `villadelchef_save.json` de `Application.persistentDataPath` o usar el flujo de partida nueva).
- No se requiere desbloquear niveles: los 7 puestos están colocados en la escena.

**Comandos de referencia (fuera del Play Mode):**

```
# Re-ejecutar generadores (si se toca contenido)
Tools > Villa del Chef > Generar CharacterSO de Comerciantes
Tools > Villa del Chef > Generar Quests de Arcos de Comerciantes

# Tests automatizados (headless)
Unity.exe -batchmode -nographics -projectPath "<proyecto>" -runTests -testPlatform EditMode -testResults "<ruta>/editmode.xml" -logFile "<ruta>/tests.log"
```

---

## 3. Pruebas

### P1 — Confusión cero: el diario ya no muestra arcos sin aceptar

1. Iniciar partida nueva.
2. Abrir el panel de misiones (`QuestUI`).
3. **Esperado:** se ven las misiones laterales de siempre, **ninguna** tarjeta con línea `Comerciante · Relación +1 · Historia 0/3`.

### P2 — Interacción en el puesto: saludo + vínculo + oferta

1. Caminar hasta el puesto de **Elena** (verdulería) e interactuar (clic/toque).
2. **Esperado:**
   - Saludo autoral según la actitud actual (por defecto Pragmático: *"¡Buenas! Diga no más qué necesita para el menú de hoy…"*).
   - Línea de vínculo bajo el rol: `❤ Relación 0/10 · 📖 capítulo 0/3`.
   - **Tarjeta de misión de arco** al inicio del catálogo: `📜 Misión de arco: La caja justa` con descripción, recompensa y botón **Aceptar**.
3. Pulsar **Aceptar**.
4. **Esperado:** la tarjeta pasa a `📜 En curso: La caja justa (0/3)`.

### P3 — La misión aceptada aparece en el diario

1. Cerrar el puesto y abrir el diario de misiones.
2. **Esperado:** tarjeta `La caja justa` con línea `Elena · Relación +1 · Historia 0/3` y progreso `0/3`.

### P4 — Progreso real y gating por orden

1. Conseguir **3 lechugas costinas** (`ing_lettuce`) comprándolas/obteniéndolas.
2. **Esperado:** la misión se completa (recompensas de monedas/XP/receta y `¡LISTA!`).
3. Volver al puesto de Elena.
4. **Esperado:**
   - `❤ Relación 1/10 · 📖 capítulo 1/3`.
   - Siguiente tarjeta: `📜 Misión de arco: Antes de que se eche a perder` con botón Aceptar.
   - **No** debe poder ofrecerse ni aceptarse `_03` todavía.

### P5 — Actitud requerida en el capítulo final (Elena = Curioso)

1. Aceptar y completar `_02` (cocinar 1 ensalada chilena).
2. Con la actitud **Pragmático** (por defecto), volver al puesto de Elena.
3. **Esperado:** la tarjeta del capítulo final muestra el requisito, p. ej. `Requiere actitud: Curioso.` **sin** botón Aceptar.
4. Abrir el diario y pulsar el botón **Curioso** en la fila de actitud (bajo el título).
5. Volver al puesto (reabrir).
6. **Esperado:** `📜 Misión de arco: La lista compartida` con botón Aceptar. El saludo también cambia a la variante curiosa (*"¿Sabía que las verduras de la temporada salen más dulcecitas?…"*).

### P6 — Cierre de arco: capítulo 3 y bono de relación

1. Aceptar y completar `_03` (3 manzanas de huerta).
2. Volver al puesto.
3. **Esperado:**
   - `❤ Relación 5/10 · 📖 historia completa 💮` (3 misiones × +1 + bono de cierre +2).
   - Ya **no** aparece tarjeta de misión (arco completo).

### P7 — Persistencia (guardar → salir → volver a entrar)

1. Con un `_02` **aceptado y sin completar** (o cualquier estado intermedio), forzar guardado (salida limpia o `OnApplicationPause`/`OnApplicationQuit` en escritorio).
2. Reabrir el juego y cargar la partida.
3. **Esperado:**
   - El diario mantiene la misión de arco aceptada con su progreso.
   - Relación/capítulo por comerciante intactos.
   - La **actitud** elegida se mantiene (saludo correcto al reabrir el puesto).
4. Caso de migración: con una partida anterior a esta entrega (arcos ya activos sin `isAccepted`), verificar que las misiones activas con progreso **siguen** en el diario y completarlas actualiza relación/capítulo.

### P8 — Cobertura de los 7 comerciantes (spot check)

1. Repetir P2 con **Bruno, Tomás, Marina, Amelia, Lucas y Sofía** (basta el paso de la tarjeta + saludo).
2. **Esperado:** los 7 ofrecen su `_01`, cada uno con línea de vínculo y saludo propio.
3. Cambiar la actitud (diario) y reabrir 2-3 puestos.
4. **Esperado:** cada comerciante tiene 3 saludos claramente distintos (21 variantes es-CL autoradas).

### P9 — Misiones laterales intactas

1. Revisar que las misiones laterales (p. ej. `quest_elena_garden`) siguen activas desde el arranque y se completan como antes.
2. **Esperado:** sin cambios de comportamiento.

---

## 4. Criterios de aprobación

- P1-P9 sin fallos bloqueantes.
- La fila de actitud del diario resalta la opción activa (naranjo) y el cambio se refleja al reabrir el puesto.
- Ninguna tarjeta muestra los antiguos marcadores `[P]`, `[C]` o `[A]`.
- No hay errores nuevos en consola (`Exception`, `NullReferenceException`) durante los flujos.

## 5. Notas y límites conocidos

- **Relación 0-10:** las fuentes actuales llegan a **5** por comerciante (3 misiones + bono). Los niveles 6-10 y los saludos de nivel 8 quedan reservados a contenido futuro (compras/eventos) — no es un fallo de QA.
- **Apariencia por historia:** no implementada (requiere arte nuevo; no solicitada).
- **Escenas/arte:** esta entrega no modificó escenas ni sprites; todos los elementos nuevos de UI se construyen por código en runtime.
- Si el puesto de un comerciante no está desbloqueado por nivel en la partida usada, usar una partida nueva o el flujo previsto por `unlockLevel`.
- Reportar hallazgos en `AI_SESSION_LOG.md` con captura y pasos.
