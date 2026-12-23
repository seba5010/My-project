# REV_CRUZADO_ELENCO — Revisión cruzada de `QA_ELENCO_CLIENTES`

- **Fecha**: 2026-12-23
- **Alcance revisado**: [CustomerManager.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Managers/CustomerManager.cs), [CastCustomerEligibilityEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/CastCustomerEligibilityEditModeTests.cs) y el informe [QA_ELENCO_CLIENTES.md](file:///D:/escritorio/juego%20creado/My%20project/Reports/L4_12/AGY/QA_ELENCO_CLIENTES.md).
- **Método**: auditoría estática de código, assets de `Resources/Characters` y pruebas EditMode; sin ejecutar Unity ni modificar archivos de código, arte, escenas o `SaveData`.
- **Veredicto**: **APROBADO SIN CAMBIOS** (0 bugs reales encontrados; no se requirieron parches).

---

## 1. Validación de las 2 correcciones en `CustomerManager.cs`

| Corrección | Ubicación | Resultado | Análisis |
| :--- | :--- | :--- | :--- |
| **C1** — Elegibilidad e identidad al restaurar comensales | `RestoreDinersAtTables` (`CustomerManager.cs:201-243`) | ✅ Correcta | Filtra `excluded.Contains(entry.characterID)` y `IsFriendCurrentlyCustomer(entry.characterID)`, valida `IsEligibleCustomerAppearance(friend)` (flag `canAppearAsCustomer`, `HasValidWalkAndIdle()`, `GetAnimator(CharacterOutfit.Normal, false) != null`) y revalida `IsFriendCurrentlyCustomer(friend.characterID)` tras resolver alias por `name`. Descarta comandas no restauradas vía `DiscardUnrestoredOrder`. |
| **C2** — Comparación de identidad con alias de save | `IsFriendCurrentlyCustomer` (`CustomerManager.cs:407-423`) | ✅ Correcta | Normaliza `charID.Trim()` y compara contra `appearance.characterID` y `appearance.name` con `OrdinalIgnoreCase`, evitando duplicados cuando un save antiguo guarda el nombre del asset. |

---

## 2. Verificación de regresiones solicitadas

1. **Exclusión demasiado amplia (riesgo de que dejen de llegar clientes)**: ✅ **Sin regresión.**
   - Se inspeccionaron los 36 `CharacterSO` en `Assets/_Projet/Resources/Characters/*.asset`: **29** tienen `canAppearAsCustomer: 1` y `normalAnimator` asignado; **7** tienen `canAppearAsCustomer: 0` (`amelia`, `bruno`, `elena`, `lucas`, `marina`, `sofia`, `tomas`).
   - Excluyendo protagonista y ayudante activo, quedan **27 Friends** elegibles en el pool normal.
2. **Pocos amigos disponibles (restaurante sin clientes)**: ✅ **Sin regresión.**
   - En `SpawnLoop()` (`CustomerManager.cs:450-476`), si se intenta un grupo (`TrySpawnCustomerParty(pSize)`) y `friends.Count < partySize`, el método devuelve `false` y el bucle cae al `else` llamando a `SpawnCustomer()` para admitir un comensal individual si hay al menos 1 Friend libre.
   - Solo devuelve `null` cuando `friends.Count == 0`, cumpliendo la regla de `AGENTS.md §4.5` de no inventar clientes genéricos/dummy.
3. **Grupos de varios comensales**: ✅ **Sin regresión.**
   - `TrySpawnCustomerParty(int partySize)` (`CustomerManager.cs:676-775`) exige `CanAdmitCustomers(partySize)` (capacidad de mesa compatible y `SpawnLimit - ActiveCustomerCount >= partySize`) y `friends.Count >= partySize`.
   - Para `partySize == 2`, la selección de pareja con afinidad `>= 90` remueve primero el índice mayor (`enamoredIdxB > enamoredIdxA`) antes del menor, sin desplazamiento de índices ni duplicados; el resto se elige sin reemplazo (`friends.RemoveAt(index)`).
   - Si falla cualquier instancia del grupo, el bloque `finally` revierte `activeCustomers`, despawnea miembros creados y destruye `partyObj`.
4. **Rendimiento (no buscar en `Resources` en cada frame)**: ✅ **Sin regresión.**
   - `Update()` (`CustomerManager.cs:270-285`) no invoca `GetEligibleFriends()` ni `Resources.Load*`.
   - `availableFriends` y `availableCustomerTypes` se cachean en `Start()` y solo usan `Resources.LoadAll` si están nulos o vacíos.
   - `GetExcludedDinerIdentities` llama a `CharacterSO.ResolveByID` únicamente al restaurar comensales o al evaluar un spawn (cada `minSpawnInterval..maxSpawnInterval` segundos), nunca por frame.

---

## 3. Revisión de `CastCustomerEligibilityEditModeTests.cs`

- **Compilación y `using`**: ✅ Todos los `using` y miembros reflejados (`RuntimeLifecycle.quitting`, `WorkerController.ShowHelperBubbles`, `SaveManager._instance`, `SaveManager._applicationQuitting`, `RecipeManager._instance`, `CustomerManager.<Instance>k__BackingField`, `WorkerManager.<Instance>k__BackingField`, `BuildManager.Instance`, `RestaurantOperatingManager.Instance`, `ProgressionManager.Instance`) existen con sus nombres y firmas exactas en los archivos fuente verificados.
- **Aislamiento**: ✅ Usa `MockSaveManager` en memoria sin persistencia real y restaura en `TearDown` todos los singletons/campos estáticos capturados y objetos creados.
- **Cobertura**: Las 9 pruebas cubren exclusión de protagonista/ayudante, rotación de ayudante, no duplicación, no creación de genéricos, restauración inválida, traje `Normal`, exclusión de mono/comerciantes, alias heredados y admisión de grupos.

---

## 4. Archivos modificados en esta revisión

- `Reports/L4_12/AGY/REV_CRUZADO_ELENCO.md` (este informe; ningún script, escena, arte ni `SaveData` fue modificado).
