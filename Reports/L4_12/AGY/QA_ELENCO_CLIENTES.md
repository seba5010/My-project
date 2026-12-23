# QA_ELENCO_CLIENTES — Reglas del elenco social (AGENTS.md §4.5)

- **Fecha**: 2026-12-23
- **Alcance**: `CustomerManager`, `CustomerController`, `WorkerManager`, `CharacterSO`, `CustomerSO`.
- **Método**: revisión estática del código, de los `.asset` del elenco y de las escenas relevantes; sin ejecutar Unity (lo corre Claude después).
- **Resultado**: **2 correcciones** en `CustomerManager.cs`, **0 cambios** en `CustomerController`, `WorkerManager`, `CharacterSO` y `CustomerSO` (sin bug demostrable), y **9 pruebas EditMode** nuevas.

---

## 1. Resumen ejecutivo

| # | Regla AGENTS 4.5 | Veredicto | Evidencia principal |
| :-- | :--- | :--- | :--- |
| 1 | El protagonista elegido en la intro nunca aparece como cliente | ✅ Cumple | `CustomerManager.GetExcludedDinerIdentities` agrega el ID crudo + `characterID` + nombre de asset del jugador (`CustomerManager.cs` ~510-532). |
| 2 | El ayudante activo nunca aparece como cliente | ✅ Cumple | La misma exclusión agrega `save.ResolveHelper()`, que valida `selectableAsHelper`, uniforme completo y que no sea el jugador (`SaveData_Chapters.cs` 73-84). |
| 3 | Al cambiar de ayudante, el anterior vuelve a poder ser cliente | ✅ Cumple | La exclusión se recalcula en cada llamada desde `SaveData`; no hay caché del ayudante. Cubierto además por prueba.
| 4 | Los clientes usan ropa casual (`rnormal`), no uniforme de chef | ✅ Cumple | `CustomerController.Setup` aplica `CharacterOutfit.Normal` con `allowCrossOutfitFallback: false` (`CustomerController.cs` ~1380). |
| 5 | Nunca se crea un cliente dummy/genérico si hay amigos disponibles | ✅ Cumple | `CreateSingleCustomerInstance` retorna `null` si no hay Friend elegible; el fallback genérico de `InstantiateCustomer` solo se alcanza con un Friend real y sin prefab. |
| 6 | Dos clientes iguales no coexisten si hay otros amigos libres | ✅ Cumple (con corrección de identidad) | `GetEligibleFriends` excluye a los comensales activos; se corrigió la comparación de identidad para alias de save.
| 7 | El mono Tomás (`worker_helper`, `npc_tomas`, `worker_tomas`) no aparece en el restaurante | ✅ Cumple | No existe `CharacterSO` del mono; `tomas.asset` (comerciante humano) tiene los 3 flags en 0; `WorkerSO worker_tomas` no puede entrar sin contrato; el dummy de escena `Worker_Tomas` está inactivo (`m_IsActive: 0`) y `RestaurantBootstrap` lo desactiva.

---

## 2. Correcciones aplicadas (solo en `CustomerManager.cs`)

### C1 — La restauración de comensales guardados no validaba elegibilidad del Friend

- **Ubicación**: `Assets/_Projet/Scripts/Managers/CustomerManager.cs`, `RestoreDinersAtTables` (~línea 222).
- **Antes**: se restauraba una entrada guardada si existían mesa, silla, `CustomerSO` y receta. No se comprobaba que el Friend siguiera siendo elegible como comensal.
- **Riesgo real**: un save antiguo (o un asset cuyo estado cambió) podía reinsertar en el restaurante al mono de escena, a un NPC comerciante o a una ficha sin caminata/reposo ni animador `rnormal`, violando las reglas 4, 5 y 7.
- **Después**: se extrajo `internal static bool IsEligibleCustomerAppearance(CharacterSO)` (flag `canAppearAsCustomer`, `HasValidWalkAndIdle()` y animador `Normal` estricto) y se usa tanto en `GetEligibleFriends` como en la restauración. También se revalida la identidad canónica ya resuelta con `IsFriendCurrentlyCustomer(friend.characterID)`.
- **Impacto**: saves normales no cambian; las entradas inválidas se descartan y su comanda de episodio se libera por el flujo ya existente (`DiscardUnrestoredOrder`).

### C2 — `IsFriendCurrentlyCustomer` solo comparaba `characterID`

- **Ubicación**: `Assets/_Projet/Scripts/Managers/CustomerManager.cs`, `IsFriendCurrentlyCustomer` (~líneas 407-423).
- **Antes**: la identidad del comensal activo se comparaba únicamente contra `characterAppearance.characterID`.
- **Riesgo real**: otras rutas del propio sistema toleran que un save/asset se refiera al Friend por **nombre de asset** (`GetExcludedDinerIdentities`, `RestoreDinersAtTables`). Con un alias, un Friend ya sentado podía volver a seleccionarse como cliente duplicado.
- **Después**: se normaliza (`Trim`) y se compara `characterID` **o** `name` del asset con `OrdinalIgnoreCase`.
- **Impacto**: mismo resultado en el caso normal; cubre alias heredados.

---

## 3. Hallazgos revisados que resultaron falsos positivos (sin cambio)

1. **El mono entra como cliente o ayudante** → *Falso positivo.* No existe `CharacterSO` para `worker_helper`; el mono es `Resources/Workers/worker_tomas.asset` (WorkerSO). `CharacterSO.ResolveByID("tomas")` devuelve al comerciante humano, cuya ficha tiene `selectableAsPlayer: 0`, `selectableAsHelper: 0` y `canAppearAsCustomer: 0` (`Resources/Characters/tomas.asset` 15-19). `WorkerManager.SpawnWorker` rechaza el WorkerSO si no coincide con el ayudante contratado (`WorkerManager.cs` 81-89).
2. **El dummy `Worker_Tomas` convive con el ayudante** → *Falso positivo en el estado actual.* El objeto de `02_Restaurant.unity` está inactivo (`m_IsActive: 0`) y sin `WorkerController`; además `RestaurantBootstrap.DisableRestaurantSceneDummyWorkers()` lo desactiva (fuera del alcance editable de esta tarea, verificado).
3. **Clientes vistiendo uniforme de chef** → *Falso positivo.* `CustomerController.Setup` usa `Normal` con fallback estricto deshabilitado; `GetEligibleFriends` exige el animador `Normal`; `CharacterAppearanceController` con `allowCrossOutfitFallback = false` no toma uniformes de chef.
4. **Se instancia un cliente genérico cuando el elenco está ocupado** → *Falso positivo.* `CreateSingleCustomerInstance` retorna `null` sin Friend elegible; los grupos exigen `friends.Count >= partySize`. El fallback de `InstantiateCustomer` crea la estructura mínima pero siempre recibe un Friend real.
5. **Dos veces el mismo Friend en el local** → *Falso positivo en el flujo normal.* `GetEligibleFriends` excluye a los activos y deduplica por `characterID`; la corrección C2 cierra el caso de alias.
6. **El ayudante anterior no vuelve al pool** → *Falso positivo.* La exclusión se recalcula desde el save vigente; `WorkerManager.ApplyHelper` desinstala al anterior (`WorkerManager.cs` 234-273).
7. **El protagonista aparece como ayudante** → *Falso positivo.* `SaveData.ResolveHelper()` retorna `null` si `helper == player` (`SaveData_Chapters.cs` 82-83).
8. **`CharacterSO` / `CustomerSO` / `WorkerManager` con bug de elenco** → *Sin evidencia.* `CharacterSO` solo declara banderas y resolución estricta de trajes; `CustomerSO` define comportamiento/arquetipo (su `characterSprite` es un fallback heredado que no se usa cuando hay Friend); `WorkerManager` valida el contrato antes de instanciar. No se modificaron.

---

## 4. Pruebas EditMode agregadas

**Archivo nuevo**: `Assets/_Projet/Scripts/Core/Editor/CastCustomerEligibilityEditModeTests.cs`
**Categoría**: `QA_ELENCO_CLIENTES` (ejecutable en Unity Test Runner > EditMode).

| Prueba | Regla que cubre |
| :--- | :--- |
| `ProtagonistAndHelper_AreExcluded_AndRotationReturnsPreviousHelper` | 1, 2 y 3 (exclusión determinista con 3 Friends). |
| `ActiveFriend_IsNeverDuplicated_WhileOthersAreAvailable` | 6 (sin duplicados; `null` si no quedan libres). |
| `NoEligibleFriend_DoesNotCreateGenericCustomer` | 5 (con mesa y restaurante abierto, sin Friend no se instancia nada). |
| `RestoreWaitingDiners_SkipsIneligibleFriendAppearance` | 5 y 7 (una entrada guardada de un Friend no elegible no se restaura). |
| `CustomerSetup_AlwaysUsesNormalOutfit_NeverChef` | 4 (aunque el arquetipo apunte a un sprite de chef). |
| `MonkeyAndMerchants_NeverEnterRestaurantCast` | 7 (mono/comerciante fuera del elenco; WorkerSO sin contrato rechazado). |
| `CustomerIdentity_MatchesLegacyAssetNameAndCanonicalId` | 6 (alias por nombre de asset, ID con espacios). |
| `HelperRotation_WorkerManagerKeepsCastConsistent` | 2, 3 y 7 (relevo real en `WorkerManager`; un solo NPC y retorno al pool). |
| `PartyAdmission_RequiresEnoughUniqueFriends` | 6 (no se admite un grupo de 3 con solo 2 Friends únicos). |

Las pruebas usan un `MockSaveManager` con `override` (R19), capturan/restauran singletons estáticos y no escriben la partida real.

---

## 5. Pendientes y notas

- **No se ejecutó Unity** (indicación expresa): las pruebas quedan listas para que Claude/CI las corra. El `.meta` del archivo nuevo lo generará Unity al importar.
- **Escena/prefab**: no se tocó `02_Restaurant.unity` ni arte. El dummy `Worker_Tomas` sigue preservado e inactivo.
- **`CustomerSO.characterSprite`**: campo heredado de apariencia genérica. No se elimina para no romper assets serializados; hoy solo se usa si no hay Friend (`CustomerController.Setup` con `friendAppearance == null`), ruta sin llamadores de producción.
- **`HelperIntroDialogUI`**: se leyó como referencia de las reglas, pero no está en el alcance editable de esta tarea.
- **Restricciones respetadas**: sin git destructivo, sin borrar archivos, sin paquetes, sin cambios de `SaveData`, precios o tiempos.

---

## 6. Archivos tocados

- `Assets/_Projet/Scripts/Managers/CustomerManager.cs` (C1 y C2)
- `Assets/_Projet/Scripts/Core/Editor/CastCustomerEligibilityEditModeTests.cs` (nuevo)
- `Reports/L4_12/AGY/QA_ELENCO_CLIENTES.md` (este informe)
