# Clasificación de warnings — Build Windows x64 (20/10/2026)

**Build auditado:** `build_6e75931116e9` — `StandaloneWindows64`  
**Resultado:** `Succeeded` — **0 errores**, **7 warnings**  
**Reporte:** `Logs/QA_Build_20261020/Build_Status_Final.json` (arreglo `warnings`, líneas 80409-80436)  
**Modo:** solo lectura; no se ejecutaron builds ni Unity.

---

## 1. Resumen

| # | Código | Warning | Archivo / línea | Tipo | Severidad | ¿Bloquea el build actual? | ¿Bloquea release 1.0? |
|---:|---|---|---|---|---|---|---|
| 1 | `Pipeline` | No `RuntimePipelineConfig` asset found; pipeline disabled in Player builds | — (`Build_Status_Final.json:76044-76045`) | Paquete/config experimental | Baja/media | No | No, si se retira o configura el paquete |
| 2 | `CS0219` | Variable `interval` asignada y no usada | `Assets/_Projet/Scripts/Cooking/MiseEnPlacePlanner.cs(249,34)` | Compilador / código muerto | Baja | No | No |
| 3 | `CS0618` | `Object.FindObjectOfType<T>()` obsoleto | `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs(24,33)` | Compilador / API obsoleta | Baja | No | No; corregir antes de actualizar Unity |
| 4 | `CS0414` | `ChefSpecialService._hydrated` asignado y no usado | `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs(43,22)` | Compilador / campo muerto | Baja | No | No; deuda técnica |
| 5 | `CS0414` | `RegularCustomerService._hydrated` asignado y no usado | `Assets/_Projet/Scripts/Customers/RegularCustomerService.cs(96,22)` | Compilador / campo muerto | Baja | No | No; deuda técnica |
| 6 | `UAC1015` | Diccionario `metrics` sin `[SerializeField]` | `Assets/_Projet/Scripts/Restaurant/RestaurantIdentityEvaluator.cs(34,42)` | Analyzer de serialización | **Media** | No | **Corregir o aceptar antes de 1.0** por riesgo de persistencia |
| 7 | `Bee` | `System.Windows.Forms.dll` referenciado por código de usuario, no soportado en Windows Player | `Library/Bee/artifacts/WinPlayerBuildProgram/ManagedStripped/System.Windows.Forms.dll` (`Build_Status_Final.json:80365-80366`) | Plataforma / dependencia | **Media/alta** | No (build terminó) | **Resolver o aceptar formalmente**; alto riesgo para Android IL2CPP |

**Conclusión:** los 7 warnings están explicados. Ninguno es un error de compilación ni impidió el build Windows. Los únicos que requieren decisión de release son **UAC1015** (persistencia de `metrics`) y **System.Windows.Forms** (dependencia no soportada, especialmente para Android). Los demás son higiene/deuda técnica.

---

## 2. Clasificación por categoría

### 2.1. Paquete / configuración (1)

**W-01 — `RuntimePipelineConfig` ausente**

Texto exacto:

> `Pipeline: No RuntimePipelineConfig asset found (Project Settings > Pipeline > Runtime). Pipeline will be disabled in Player builds.`

- Paquete: `com.unity.pipeline 0.7.0-exp.1` (`Packages/manifest.json:18`).
- No existe ningún asset `RuntimePipelineConfig` en `Assets/`.
- No se encontraron referencias a `Unity.Pipeline` ni `RuntimePipelineConfig` en C# de `Assets`, escenas o prefabs.
- **Impacto:** si el proyecto no usa la funcionalidad de Pipeline, el warning es ruido y el Player queda sin pipeline; si se esperaba usarla, la funcionalidad no está activa.
- **Bloqueante:** no para el build actual. **Recomendación:** retirar el paquete experimental si no se usa, o crear el asset de configuración y documentar su propósito. No dejar un paquete experimental sin decisión en 1.0.

### 2.2. Compilador / código muerto (4)

**W-02 — `CS0219` variable `interval`**

- Archivo: `Assets/_Projet/Scripts/Cooking/MiseEnPlacePlanner.cs(249,34)`.
- La variable `MealTimeInterval interval` se asigna en ramas pero no se lee después.
- **Impacto:** ninguno en runtime; ruido de compilación y posible señal de lógica incompleta en la simulación de franjas.
- **Bloqueante:** no. **Recomendación:** eliminar la variable o usarla en la lógica prevista; si la franja no se usa, borrar el bloque.

**W-03 — `CS0618` `FindObjectOfType<T>()` obsoleto**

- Archivo: `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs(24,33)`.
- Unity recomienda `Object.FindAnyObjectByType<T>()`.
- **Impacto:** funciona en Unity 6000.6.2f1, pero es API obsoleta; puede desaparecer o cambiar en una actualización mayor.
- **Bloqueante:** no. **Recomendación:** migrar a `FindAnyObjectByType<OrderBoardUI>()` y repetir la búsqueda de usos similares.

**W-04 — `CS0414` `ChefSpecialService._hydrated`**

- Archivo: `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs(43,22)`.
- Se asigna `true` en `HydrateFromSave()` (línea 110) y en `OnLoadGame()` (línea 367), pero nunca se lee.
- **Impacto:** no hay guard real de hidratación; si la intención era evitar doble hidratación, la lógica no se está aplicando. No se observó un fallo en el build actual.
- **Bloqueante:** no. **Recomendación:** usar el flag en la condición de hidratación o eliminarlo; documentar la decisión.

**W-05 — `CS0414` `RegularCustomerService._hydrated`**

- Archivo: `Assets/_Projet/Scripts/Customers/RegularCustomerService.cs(96,22)`.
- Se asigna en `HydrateFromSave()` (línea 147), nunca se lee.
- **Impacto:** mismo patrón que W-04; posible doble hidratación o flag muerto.
- **Bloqueante:** no. **Recomendación:** igual que W-04.

### 2.3. Analyzer de serialización (1)

**W-06 — `UAC1015` diccionario `metrics` sin `[SerializeField]`**

Texto exacto (resumido):

> `Field 'metrics' is a dictionary type 'System.Collections.Generic.Dictionary<string, float>' but is missing [SerializeField]. Unity's dictionary serialization backend skips dictionary fields without [SerializeField], even when the field is public...`

- Archivo: `Assets/_Projet/Scripts/Restaurant/RestaurantIdentityEvaluator.cs(34,42)`.
- `IdentityProfile` es `[Serializable]` y se guarda en `SaveData.restaurantIdentity` (`SaveData.cs:331-332`).
- **Problema adicional:** `SaveManager` serializa con `JsonUtility.ToJson` / `FromJson` (`SaveManager.cs:233,261,534`), y `JsonUtility` **no serializa `Dictionary<,>`** aunque se añada `[SerializeField]`. Por tanto, `metrics` no se persiste en el save JSON.
- **Impacto:** al cargar, `metrics` puede quedar vacío; `GetIdentity()` reevalúa si `metrics` está vacío (`RestaurantIdentityEvaluator.cs:485-488`), por lo que la identidad puede recuperarse, pero el detalle de métricas guardado no es fiel. Es una brecha de persistencia, no un crash demostrado en este build.
- **Bloqueante:** no para compilar; **corregir o aceptar antes de 1.0**. **Recomendación:** persistir `metrics` como lista de pares serializable o DTO, o declarar explícitamente que no se persiste y que se recalcula; añadir prueba de save/load de identidad.

### 2.4. Plataforma / dependencia no soportada (1)

**W-07 — `System.Windows.Forms.dll` no soportado**

Texto exacto:

> `warning: Library/Bee/artifacts/WinPlayerBuildProgram/ManagedStripped/System.Windows.Forms.dll assembly is referenced by user code, but is not supported on current platform. Various failures might follow.`

- `System.Windows.Forms.dll` (2.883.072 B) está en `VillaDelChef_Data/Managed` y en el reporte (`Build_Status_Final.json:305`).
- **Búsqueda realizada:** no hay ninguna referencia textual a `System.Windows.Forms` en `Assets/**/*.cs`, `Packages/**/*.cs`, `.asmdef`, escenas o prefabs. `findstr` sobre los DLLs del player sólo muestra referencias internas entre DLLs BCL (`System.dll`, `System.Configuration.Install.dll`, `System.ServiceProcess.dll`, `System.Windows.Forms.dll`).
- **Origen exacto:** `NO_VERIFICABLE` sin un análisis del grafo de dependencias del player. El warning de Bee atribuye la referencia a “user code”, pero no se localizó el assembly de usuario que la introduce.
- **Impacto:** el build Windows Mono terminó y no se probó una ruta de runtime que use Windows Forms. En Android IL2CPP esta assembly no es soportada; puede provocar fallos de build/stripping o `TypeLoadException` si alguna ruta la toca. También suma ~2,8 MB.
- **Bloqueante:** no para el build Windows actual; **alto riesgo para Android/release**. **Recomendación:** identificar el paquete/assembly que la arrastra (candidatos a revisar: `com.unity.microsoft.gdk`/`.tools`, `com.unity.purchasing`, `com.unity.pipeline`, BCL completo por Mono), retirar la dependencia o aislarla; repetir build y verificar que la DLL desaparezca. No aceptar el warning como “benigno” sin decisión.

---

## 3. ¿Son bloqueantes?

| Nivel | Warnings | Decisión |
|---|---|---|
| **No bloquea build ni release** | W-02, W-03, W-04, W-05 | Higiene/deuda técnica; corregir cuando se toque cada archivo. |
| **No bloquea el build; sí requiere decisión antes de 1.0** | W-01, W-06 | W-01: retirar/configurar pipeline. W-06: corregir persistencia de `metrics` o aceptar explícitamente que no se guarda. |
| **No bloquea Windows actual; alto riesgo Android/release** | W-07 | Resolver o aceptar formalmente; no es un warning benigno. |

Ninguno de los 7 warnings es un error de compilación. El build report tiene `errors: []` y `result: Succeeded`. La política de aceptación de warnings para 1.0 corresponde a dirección/propietario; esta auditoría no la cambia.

---

## 4. Evidencia

- Lista completa: `Logs/QA_Build_20261020/Build_Status_Final.json:80409-80436`.
- Pipeline: `Build_Status_Final.json:76044-76045`.
- CS0219: `Build_Status_Final.json:76095-76096`.
- CS0618: `Build_Status_Final.json:76099-76100`.
- CS0414 ChefSpecial: `Build_Status_Final.json:76103-76104`.
- CS0414 RegularCustomer: `Build_Status_Final.json:76107-76108`.
- UAC1015: `Build_Status_Final.json:76111-76112`.
- System.Windows.Forms: `Build_Status_Final.json:80365-80366` y `:80433-80435`.
- Código: rutas y líneas indicadas en cada sección.
- Persistencia: `Assets/_Projet/Scripts/Save/SaveManager.cs:233,261,534`; `Assets/_Projet/Scripts/Save/SaveData.cs:331-332`.

---

## 5. Nota de alcance

Esta clasificación se basa en el build Windows x64 Development del 20/10/2026. **No** se probó Android, iOS, un build Release, ni una ruta de runtime que ejercite `System.Windows.Forms` o la identidad persistida. Para Android, el warning W-07 debe reevaluarse en un build IL2CPP; para release, W-06 debe verificarse con una prueba de guardado/carga real.
