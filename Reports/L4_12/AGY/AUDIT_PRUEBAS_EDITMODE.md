# AUDIT_PRUEBAS_EDITMODE — Auditoría de patrones de fallo en pruebas EditMode

**Proyecto:** Villa del Chef  
**Ámbito:** `Assets/_Projet/Scripts/Core/Editor/` (pruebas EditMode)  
**Modo de trabajo:** SOLO LECTURA sobre código de producción y pruebas; este informe es el único artefacto escrito.  
**Destino:** `Reports/L4_12/AGY/AUDIT_PRUEBAS_EDITMODE.md`  
**Objetivo:** detectar 5 patrones de fallo de prueba (errores de la propia prueba, no bugs del juego) y documentar cada caso con `archivo:línea`, patrón y arreglo sugerido.

---

## 0. Resumen ejecutivo

Se auditan los tests EditMode bajo `Assets/_Projet/Scripts/Core/Editor/` buscando 5 patrones de fallo:

| Patrón | Descripción | Estado | Casos confirmados | Falsos positivos descartados |
|---|---|---|---|---|
| 1 | (no detallado en esta ronda) | — | — | — |
| 2 | `SetSingleton` con nombre de campo/propiedad incorrecto | Verificado | 0 activos | 6 (todos descartados) |
| 3 | `GraphicRaycaster` habilitado por defecto en canvas de test | Parcial | 1 candidato | 5 correctos ya verificados |
| 4 | `Destroy`/`DestroyImmediate` en `Awake`/`OnEnable` de producción sin `LogAssert.Expect` | Parcial | 1 candidato | 1 cubierto (BuildManager) |
| 5 | Comparaciones de texto exacto frágiles | Parcial | 3 archivos con ejemplos | por determinar cuáles son datos controlados |

Resultado neto: **no se encontró ningún bug de prueba confirmado activo en el Patrón 2** (los 6 reportados previamente eran falsos positivos por premisa errónea). Se documentan candidatos pendientes para los patróns 3, 4 y 5, y se recomienda endurecer 3 helpers de `SetSingleton` que carecen de `Assert`.

---

## 1. Patrón 2 — `SetSingleton` con nombre de campo/propiedad incorrecto

### Hallazgo principal: los 6 "bugs confirmados" son FALSOS POSITIVOS

El checkpoint previo partía de la premisa de que `EconomyManager` y `SaveManager` declaran "solo `_instance` sin propiedad `Instance`". Verificación real en producción demuestra lo contrario:

- `Assets/_Projet/Scripts/Economy/EconomyManager.cs:41-50`:
  ```csharp
  private static EconomyManager _instance;                         // línea 41
  public static EconomyManager Instance { get {...} private set => _instance = value; }  // línea 42, setter línea 49
  ```
- `Assets/_Projet/Scripts/Save/SaveManager.cs:13,29-54`:
  ```csharp
  private static SaveManager _instance;                            // línea 13
  public static SaveManager Instance { get {...} private set => _instance = value; }     // línea 29, setter línea 54
  ```

Ambas propiedades `Instance` son **escribibles vía reflection** (`PropertyInfo.CanWrite == true` incluso con `private set`), por lo que `SetSingleton(..., "Instance", value)` encuentra la propiedad e invoca el setter privado → asigna `_instance` correctamente.

Por tanto `SetSingleton(..., "Instance", ...)` **no es un no-op silencioso**; funciona. Los 6 casos señalados son **falsos positivos** (análogo a `CapitulosWiringEditModeTests.cs:150` ya descartado):

| Archivo:línea | Llamada | Veredicto | Motivo |
|---|---|---|---|
| `DailyQuestsEditModeTests.cs:82` | `SetSingleton(..., "Instance", economyManager)` | ✅ No es bug | `EconomyManager.Instance` existe y escribe |
| `DailyQuestsEditModeTests.cs:118` | `SetSingleton(..., "Instance", ...)` | ✅ No es bug | idem |
| `FirstSessionFlowTests.cs:101` | `SetSingleton(..., "Instance", ...)` | ✅ No es bug | `EconomyManager.Instance` existe y escribe |
| `FirstSessionFlowTests.cs:153` | `SetSingleton(..., "Instance", ...)` | ✅ No es bug | idem |
| `P0QuestClaimAndClockEditModeTests.cs:110` | `SetSingleton(..., "Instance", ...)` | ✅ No es bug | `EconomyManager.Instance` existe y escribe |
| `P0QuestClaimAndClockEditModeTests.cs:336` | `SetSingleton(..., "Instance", ...)` | ✅ No es bug | `SaveManager.Instance` existe y escribe |

### Riesgo latente: helpers de `SetSingleton` sin `Assert`

Incluso sin bugs activos, 3 helpers no asercionan cuando no encuentran ni propiedad ni campo → **no-op silencioso** si algún día se pasa un nombre erróneo:

| Archivo:línea del helper | ¿Aserta si no encuentra? | Comportamiento |
|---|---|---|
| `CapitulosWiringEditModeTests.cs:244` | NO | propiedad→campo, no-op silencioso si ninguno |
| `DailyQuestsEditModeTests.cs:445-458` | NO | prop→campo, no-op silencioso |
| `FirstSessionFlowTests.cs:444-459` | NO | campo→prop, no-op silencioso |

Helpers que sí asercionan (más seguros):
- `CoinSourceRefundEditModeTests.cs:85-93` → `Assert.IsNotNull` (correcto).
- `P0QuestClaimAndClockEditModeTests.cs:374-387` → `Assert.IsNotNull(field)` en la rama de campo (parcial: propiedad retorna temprano sin assert).

**Arreglo sugerido:** agregar `Assert.IsNotNull(member, ...)` al final de los helpers de `CapitulosWiringEditModeTests.cs:244`, `DailyQuestsEditModeTests.cs:445` y `FirstSessionFlowTests.cs:444` para evitar no-ops silenciosos ante nombres de miembro erróneos. No modificar llamadas actuales (ninguna es bug).

---

## 2. Patrón 3 — `GraphicRaycaster` habilitado por defecto en canvas de test

Un `Canvas` de test creado con `GraphicRaycaster` y sin deshabilitarlo (`enabled = false`) puede diferenciarse del comportamiento en juego (donde muchos canvas nacen sin raycaster o con él deshabilitado), provocando fallos de raycast/input en el test.

### Correctos (ya deshabilitan explícitamente o no añaden raycaster)
- `OrderBoardQaEditModeTests.cs:304,335` — `canvasGo.GetComponent<GraphicRaycaster>().enabled = false;`
- `QaComandasEditModeTests.cs:68-70`
- `FixPrimera2BajosEditModeTests.cs:144,150`
- `QaTutorialUiEditModeTests.cs:80`
- `PhoneHUDVerificationEditModeTests.cs:671,685`

### Candidato pendiente (verificado en esta ronda)
- `DaySummaryUIEditModeTests.cs:96`:
  ```csharp
  canvasObject = new GameObject("L303UI_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
  ```
  Se añade `GraphicRaycaster` pero **no se deshabilita** (`enabled = false` ausente). **Por verificar:** si en juego ese canvas nace con raycaster deshabilitado, añadir `canvasObject.GetComponent<GraphicRaycaster>().enabled = false;` tras la creación.

### Candidatos del checkpoint aún por verificar (~20)
`DaySummaryUIEditModeTests.cs:96` (ya listado arriba), `FirstHelperEditModeTests.cs:107`, `HuertoFix2EditModeTests.cs:254`, `PrimerDiaCompletoEditModeTests.cs:188`, `PrologoMejorasEditModeTests.cs:87`, `PulidoC2EditModeTests.cs:215`, `QaAtrasAndroidEditModeTests.cs:32`, `QaCierreDiaEditModeTests.cs:431`, `QaDialogosFlotantesEditModeTests.cs:90,150`, `QaGamepadEditModeTests.cs:272`, `QaInventarioUiEditModeTests.cs:28`, `QaMaestriaUiEditModeTests.cs:28`, `QaMenuOpcionesEditModeTests.cs:92`, `QaPausaAjustesEditModeTests.cs:90`, `QaPersonalEditModeTests.cs:73`, `QaPrologoUiEditModeTests.cs:108`, `QaResumenDiaEditModeTests.cs:99`, `RevContratarAyudanteEditModeTests.cs:77`, `TableOrderTakingEditModeTests.cs:140,158`.

**Arreglo sugerido:** para cada canvas de test que añada `GraphicRaycaster` y en juego nazca deshabilitado, agregar `GetComponent<GraphicRaycaster>().enabled = false;` (o no incluir el componente).

---

## 3. Patrón 4 — `Destroy`/`DestroyImmediate` en `Awake`/`OnEnable` de producción sin `LogAssert.Expect`

Cuando una clase de producción llama `Destroy`/`DestroyImmediate` dentro de `Awake` o `OnEnable`, Unity emite un warning. Cualquier test que provoque esa destrucción debe registrar `LogAssert.Expect` para esperarlo/suprimirlo, de lo contrario la prueba falla por log inesperado.

### Producción con `Destroy` en `Awake` (verificado)
- `Assets/_Projet/Scripts/Building/BuildManager.cs:112-122` (`Awake`, línea 120: `Destroy(this)` cuando hay instancia duplicada).
- `Assets/_Projet/Scripts/Economy/EconomyManager.cs:154-168` (`Awake`, línea 166: `Destroy(gameObject)` cuando hay instancia duplicada).

### Cobertura en tests
- `BuildSystemEditModeTests.cs:129,147` → usa `LogAssert.Expect(LogType.Warning, ...)` para BuildManager. **Cubierto, no es bug.**
- `DailyQuestsEditModeTests.cs:80-81` → crea `new GameObject("L3_01_EconomyManager").AddComponent<EconomyManager>()`. Ese archivo **no contiene ningún `LogAssert.Expect`** (grep devolvió 0 coincidencias). Si al ejecutarse ya existe otra instancia de `EconomyManager` (estado estático persistente entre tests), el `Awake` del nuevo la destruirá y emitirá warning sin expectativa. **Candidato real a patrón 4.** Por verificar orden de ejecución y limpieza del singleton entre tests.

### Otras clases con `Awake`/`OnEnable` en producción (lista para revisar posterior)
`CraftingStation`, `RegularCustomerService`, `TimedLightProp`, `PlayerController`, `DayNightVisualController`, `SecretRecipeQuestHooks`, `NightVariantController`, `TuliluffySwayAnimator`, `AmbientParticleManager`, `RecipeExperimentService`, `MiseEnPlacePlanner`, `DialogueManager`, `MicrowaveStation`, `RecipeDiscoveryService`, `CharacterMiracleAura`, `RecipeExperimentUI`, `ObjectPoolManager`, `SaveManager`, `KitchenActor`, `ApplianceWorkstation`, `FrenzyManager`, `RestaurantOperatingManager`, `RecipeMasteryManager`, `RecipeManager`, `PreservationManager`, `SeasonManager`, `TutorialManager`, `WorkerManager`, y más (256 matches de `Destroy`/`DestroyImmediate` en producción; solo los que estén dentro de `Awake`/`OnEnable` aplican).

**Arreglo sugerido:** añadir `LogAssert.Expect` en el test que active la destrucción, o refactorizar la producción para no destruir en `Awake` (usar `OnDestroy`/desactivar en su lugar).

---

## 4. Patrón 5 — Comparaciones de texto exacto frágiles

Tests que comparan cadenas exactas de textos que pueden cambiar (UI, precios, formateo, nombres de nivel/XP) son frágiles: cualquier ajuste de texto rompe el test sin que haya un bug real.

### Ejemplos verificados con líneas
- `ArenaVsMatchEditModeTests.cs:82-94`: `"$1.500"`, `"$1.000"`, `"02:00"`, `"01:00"`, `"00:10"` (precios y cronómetros con formato).
- `CustomerOrderBubbleTests.cs:88-89`: `"Dafne"`, `"Completo italiano"` (nombre de cliente y nombre de plato).
- `QaProgresionEditModeTests.cs:228,232`: `"Nivel 2"`, `"70 / 415 XP"` (texto de nivel y XP).

### Por determinar
Para cada uno, decidir si el texto es **dato controlado** (estable, seguro de comparar exactamente) o **texto de UI que cambia seguido** (frágil; mejor comparar subcadenas, normalizar, o usar datos inyectados en el test).

**Arreglo sugerido:** reemplazar comparaciones exactas de UI volátil por comparaciones de subcadena, normalización (quitar formato de moneda/espacios) o inyectar el texto esperado desde datos de prueba controlados.

---

## 5. Conclusiones y pasos siguientes

### Queda por hacer (pendientes documentados, sin editar código salvo el informe)
1. **Patrón 3:** verificar cada candidato de la lista (~20) comparando contra el comportamiento en juego; deshabilitar raycaster donde corresponda.
2. **Patrón 4:** confirmar si `DailyQuestsEditModeTests.cs:80-81` efectivamente dispara `Destroy` + warning de `EconomyManager.Awake` sin `LogAssert.Expect`; revisar las demás clases con `Awake` que llaman `Destroy`.
3. **Patrón 5:** clasificar cada comparación de texto como dato controlado vs UI volátil y aplicar el arreglo sugerido.
4. Revisar si existen casos reales del Patrón 2 en helpers sin `Assert` donde el nombre del miembro no exista en producción (ninguno hallado en los 6 verificados).

### Recomendaciones de endurecimiento
- Agregar `Assert.IsNotNull` a los helpers `SetSingleton` sin assert (`CapitulosWiringEditModeTests.cs:244`, `DailyQuestsEditModeTests.cs:445`, `FirstSessionFlowTests.cs:444`).
- Sustituir comparaciones de texto exacto frágiles por comparaciones normalizadas/subcadena.
- Asegurar `LogAssert.Expect` en todo test que provoque `Destroy` en `Awake`/`OnEnable` de producción.

---

**Nota:** este informe no modifica ningún archivo de código ni de escena; solo documenta hallazgos y arreglos sugeridos en `Reports/L4_12/AGY/AUDIT_PRUEBAS_EDITMODE.md`.
