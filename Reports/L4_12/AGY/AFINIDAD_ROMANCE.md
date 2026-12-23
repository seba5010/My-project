# AFINIDAD_ROMANCE — Revisión de `CharacterAffinityService.cs` y verificación de miembros externos

- **Agente**: lead (root agent)
- **Fecha**: 2026-12-17
- **Archivo revisado**: `Assets/_Projet/Scripts/Save/CharacterAffinityService.cs` (477 líneas)
- **Estado**: `ENTREGADA_PARA_REVISION` — sin cambios de código requeridos
- **Unity / compilación / suite EditMode**: `NOT_RUN` (regla del brief: no ejecutar Unity; verificación estática mediante `grep` y lectura de fuentes).

## 1. Alcance de la revisión

Revisar `CharacterAffinityService.cs` contra los tipos que consume (`CustomerController`, `CharacterSO`, `CustomerSO`, `Table`, `HUDController`, `SaveData`, `SaveManager`, `GameEvents`, `V8IdentityResolver`, `MusicTasteTipPolicy`, `CustomerPartyController`, `DishInstance`, `RecipeSO`), corregir miembros inexistentes, eliminar las protecciones `#if VDC_AFINIDAD_WIP` / `#endif` y dejar constancia de la verificación.

## 2. `#if VDC_AFINIDAD_WIP` / `#endif`

`grep` de `VDC_AFINIDAD_WIP` en `CharacterAffinityService.cs`: **sin coincidencias**. Las protecciones del director ya no están presentes en el archivo (primera línea es `using System;` y la última es el cierre de namespace, sin `#endif`). No hubo nada que eliminar.

## 3. Miembros usados vs. declarados (todos CONFIRMADOS)

| Miembro usado en el servicio | Línea del servicio | Declaración verificada | Estado |
|---|---|---|---|
| `V8IdentityResolver.NormalizeId(string)` | 102, 103 | `Narrative/V8/V8RuntimeSupport.cs:45` — `public static string NormalizeId(string id)`, namespace `VillaDelChef.Narrative.V8` (cs:11). `using` en cs:5 ✓ | CONFIRMADO |
| `MusicTasteTipPolicy.ResolveGenres(CharacterSO, CustomerSO)` | 431 | `Economy/MusicTasteTipPolicy.cs:64` — `public static string[] ResolveGenres(CharacterSO, CustomerSO)`. `using VillaDelChef.Economy` en cs:8 ✓ | CONFIRMADO |
| `Table.currentParty` (`CustomerPartyController`) | 394, 401, 436 | `Restaurant/Table.cs:741` — `public CustomerPartyController currentParty;` | CONFIRMADO |
| `Table.GetDishForCustomer(CustomerController)` | 395 | `Restaurant/Table.cs:1434` — `public DishInstance GetDishForCustomer(CustomerController customer)` | CONFIRMADO |
| `CustomerPartyController.members` (`List<CustomerController>`) | 394 | `Customers/CustomerPartyController.cs:40` — `public List<CustomerController> members;` | CONFIRMADO |
| `CustomerPartyController.isSeated` | 398 | `Customers/CustomerPartyController.cs:47` — `public bool isSeated = false;` | CONFIRMADO |
| `DishInstance.recipe` (`RecipeSO`) | 440 | `Cooking/DishInstance.cs:12` — `public RecipeSO recipe { get; set; }` | CONFIRMADO |
| `HUDController.Instance` | 474 | `UI/HUDController.cs:10` — `public static HUDController Instance { get; private set; }` | CONFIRMADO |
| `HUDController.ShowNotification(string, float)` | 474 | `UI/HUDController.cs:361` — `public void ShowNotification(string message, float duration = 4.5f)` | CONFIRMADO |
| `SaveManager.Instance` / `ExistingInstance` | 70, 83 | `Save/SaveManager.cs:29`, cs:20 | CONFIRMADO |
| `SaveManager.OnSaveGame` / `OnLoadGame` (`Action<SaveData>`) | 73, 74, 86, 87 | `Save/SaveManager.cs:61` (ambos eventos) | CONFIRMADO |
| `GameEvents.OnDishDelivered` (`Action<object,object>`) | 77 | `Core/GameEvents.cs:87` | CONFIRMADO |
| `GameEvents.OnCustomerServed` (`Action<object,bool>`) | 78 | `Core/GameEvents.cs:117` | CONFIRMADO |
| `SaveData.characterAffinityScores` (`Dictionary<string,int>`) | 170, 182 | `SaveData.cs:562` (miembro parcial `SaveData_CharacterAffinity.cs`) con null-check en cs:562 | CONFIRMADO |
| `CharacterSO.characterID` / `displayName` | 439, 471, 472 | `ScriptableObjects/CharacterSO.cs:59`, cs:61 | CONFIRMADO |
| `CustomerController.characterAppearance` (`CharacterSO`) | 439, 471 | `Customers/CustomerController.cs:91` | CONFIRMADO |
| `CustomerController.customerData` (`CustomerSO`) | 439 | `Customers/CustomerController.cs:35` | CONFIRMADO |
| `CustomerController.assignedTable` (`Table`) | 393 | `Customers/CustomerController.cs:39` | CONFIRMADO |
| `CustomerController.personalDish` (`DishInstance`) | 395, 440 | `Customers/CustomerController.cs:43` | CONFIRMADO |
| `CustomerController.partyController` (`CustomerPartyController`) | 393 | `Customers/CustomerController.cs:99` | CONFIRMADO |
| `CustomerController.ShowInWorldSpeech(string, float)` | 456 | `Customers/CustomerController.cs:165` — `public void ShowInWorldSpeech(string text, float duration = 2.2f)` | CONFIRMADO |
| `CustomerSO.archetype` | 431 | `ScriptableObjects/CustomerSO.cs:26` — `public CustomerArchetype archetype` | CONFIRMADO |
| `CustomerSO.preferredFoods` (`List<RecipeSO>`) | 439–442 | `ScriptableObjects/CustomerSO.cs:37` — `public List<RecipeSO> preferredFoods` | CONFIRMADO |
| `RecipeSO.recipeID` | 440 | `ScriptableObjects/RecipeSO.cs:44` — `public string recipeID` | CONFIRMADO |

## 4. Estructura interna del servicio (líneas 1–95, leídas íntegramente)

- Namespace `VillaDelChef.Save`; `using` de `VillaDelChef.Core`, `Narrative.V8`, `Customers`, `Cooking`, `Economy`, `ScriptableObjects`, `Restaurant`, `UI` — todos resuelven contra los namespaces declarados en cada destino.
- `public class CharacterAffinityService : MonoBehaviour` con `Instance` (singleton), `Stage` enum (`Rivales`, `Conocidos`, `Amigos`, `MejoresAmigos`, `Enamorados`, `Pareja`), `MinScore = -100`, `MaxScore = 100`, `_scores` (`Dictionary<string,int>`), `StageThresholds` / `StageOrder`, `_hydrated`.
- `Awake()`: patrón singleton con `DontDestroyOnLoad`, suscripción null-guardada a `SaveManager.Instance.OnLoadGame`/`OnSaveGame` y a `GameEvents.OnDishDelivered`/`OnCustomerServed`.
- `OnDestroy()`: desuscripción usando `SaveManager.ExistingInstance`, limpieza de eventos de `GameEvents`, reset de `Instance` si corresponde. Coherente con el patrón de los demás servicios del juego.

## 5. Miembros inexistentes

**Ninguno.** Cada miembro referenciado por `CharacterAffinityService.cs` existe en el tipo declarado. No se aplicó corrección de código ni se añadió función alguna (alcance corto, sin nuevas funciones). El servicio ya usa `currentParty?.members` en lugar del inexistente `GetCustomersAtTable()` y `characterAppearance.characterID`/`displayName` en lugar de un `characterID` directamente en `CustomerController`.

## 6. Conclusión

`CharacterAffinityService.cs` compila estáticamente respecto de todos sus miembros externos (verificación por `grep` sobre fuentes, sin ejecutar Unity). Protecciones `#if VDC_AFINIDAD_WIP`/`#endif` ya ausentes. No hay cambios de código pendientes en este archivo.
