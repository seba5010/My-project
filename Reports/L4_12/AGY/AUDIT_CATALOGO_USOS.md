# AUDIT_CATALOGO_USOS.md

**Auditoría de usos de `CharacterCatalog` (carga perezosa) en `Assets/_Projet/`**
**Estado:** informe de solo lectura. No se modificó código fuente.
**Proyecto:** Villa del Chef — `D:\escritorio\juego creado\My project`
**Código auditado:** `Assets/_Projet/Scripts/**`
**Carpetas ignoradas:** `_Drop_Archive/`, `.gravitas/`, `Library/`, `RadioElqui_Backups/`
**Referencia de API:** `CharacterCatalog.cs` (líneas 1-313, leído completo)

---

## 1. Objetivo y alcance

Auditar los usos de `CharacterCatalog` buscando 5 patrones de riesgo y entregar este informe con `archivo:línea`, gravedad (Alta/Media/Baja) y nota de falsos positivos. La auditoría es **solo lectura**: no se edita código, no se ejecuta Unity, no se usa git.

## 2. API de `CharacterCatalog` (hechos verificados)

- `GetIds(CharacterFilter filter)` / `GetIds(Predicate)` → `List<string>` en **orden del índice JSON** (`Characters/index.json`) si existe; si falta o está corrupto, cae a `Resources.LoadAll<CharacterSO>`, cuyo orden **no está garantizado por Unity**.
- `Load(string id)` → lookup **case-insensitive** (`OrdinalIgnoreCase`) sobre caché (`Dictionary` con `StringComparer.OrdinalIgnoreCase`, claves = id normalizado, `characterID`, `name`); `Resources.Load`; fallback `LoadAll` comparando `characterID`/`name` con `OrdinalIgnoreCase`. Devuelve `CharacterSO` o `null`. **No fuerza null-check al llamante.**
- `Release(id)`, `TrimUnused(protectedIds, force)`, `ResetCacheForTests()`, `IsCached(id)`.
- Caché con claves normalizadas (`Trim()` + OrdinalIgnoreCase). `ReleaseAllExcept` y `PruneCacheExcept` comparan clave, `characterID` y `name` con `OrdinalIgnoreCase`.

## 3. Inventario de usos encontrados

Grep de `CharacterCatalog` en `Assets/_Projet/Scripts`: 106 coincidencias. Usos confirmados (archivo:línea):

| Archivo | Líneas | Uso |
|---|---|---|
| `Scripts\Characters\PlayerController.cs` | 209, 215-216, 219-220, 225 | `Load(playerCharID)`, `playerIds[0]`, `allIds[0]`, `Load(fallbackId)` |
| `Scripts\Core\RestaurantBootstrap.cs` | 793, 799, 803-804, 809 | `Load(playerCharID)`, `playerIds[0]`, `allIds[0]`, `Load(fallbackId)` |
| `Scripts\Managers\CustomerManager.cs` | 218-219, 223, 389, 392, 567, 610, 649, 852, 853, 871, 947, 950, 956, 961 | comparaciones `OrdinalIgnoreCase`, `Load`, `Release`, `TrimUnused`, `GetIds`, `CollectProtectedCharacterIds` |
| `Scripts\UI\MainMenu\AmbientCharacterSpawner.cs` | 173, 176-178 | `GetIds(All)`, `Equals(..., OrdinalIgnoreCase)`, `Load(id)`, `ch.characterID == "juan"` |
| `Scripts\UI\PhoneUIController.Apps.cs` | 291 | `Load(helperID)` |
| `Scripts\Characters\CharacterSO.cs` | 223 | `ResolveByID` delega a `CharacterCatalog.Load` (pasa-through) |
| `Scripts\Managers\WorkerManager.cs` | — | **Sin uso de `CharacterCatalog`** (usa `WorkerSO` directamente; queda fuera de esta auditoría) |

Sitios adicionales conocidos pero fuera de alcance directo de esta auditoría: `PrologueController` (listas de ids y de `CharacterSO` desalineadas — referencia de bug conocida, patrón a buscar, no replicado en los archivos auditados).

## 4. Los 5 patrones de riesgo — hallazgos

### Patrón 1 — Order-dependencia del default (`GetIds(...)[0]` cuando cae a `LoadAll`)

**Gravedad:** Media (cada sitio). No hay sobrescritura determinista del orden; si falta `Characters/index.json`, `GetIds` devuelve el orden de `Resources.LoadAll`, que Unity **no garantiza**, por lo que el personaje elegido por defecto puede cambiar entre ejecuciones, plataformas o reimportaciones.

| Hallazgo | Archivo:línea | Gravedad | Descripción |
|---|---|---|---|
| P1-A | `PlayerController.cs:215-216` | Media | `playerIds = GetIds(Player); fallbackId = playerIds[0]` → primer "jugable" por índice; orden indefinido si no hay índice JSON. Mitigación parcial: tras elegirse, se persiste en `SaveData.selectedPlayerCharacterID` (línea 228), por lo que solo afecta a la primera ejecución sin guardado previo. |
| P1-B | `PlayerController.cs:219-220` | Media | Fallback secundario `allIds[0]` (`GetIds(All)`) con el mismo problema de orden no garantizado. |
| P1-C | `RestaurantBootstrap.cs:799` | Media | Idéntico a P1-A en el bootstrap del avatar (`playerIds[0]`). |
| P1-D | `RestaurantBootstrap.cs:803-804` | Media | Idéntico a P1-B (`allIds[0]`). |

**Efecto observable:** al iniciar una partida nueva sin `selectedPlayerCharacterID`, el protagonista predeterminado no es determinista si el índice JSON de personajes no está presente.

**Recomendación (no vinculante, solo lectura):** ordenar determinísticamente los ids antes de tomar `[0]` (por ejemplo alfabético o por `displayName`), o hacer obligatorio el archivo `Characters/index.json` y no aceptar `LoadAll` como fuente de selección por defecto.

### Patrón 2 — `Load()` sin null-check previo al uso

**Gravedad:** Ningún incumplimiento encontrado. Todos los sitios de `Load()` revisados protegen el resultado antes de usarlo.

| Sitio | Archivo:línea | Protección verificada |
|---|---|---|
| `Load(playerCharID)` | `PlayerController.cs:209` | `if (characterSO == null)` en línea 213 antes de usarlo |
| `Load(fallbackId)` | `PlayerController.cs:225` | `if (!string.IsNullOrEmpty(fallbackId))` (223) y null-check en 226 |
| `Load(playerCharID)` | `RestaurantBootstrap.cs:793` | `if (charSO != null)` en línea 817 antes de `ApplyCharacter` |
| `Load(fallbackId)` | `RestaurantBootstrap.cs:809` | `if (!string.IsNullOrEmpty(fallbackId))` (807) y null-check en 817 |
| `Load(entry.characterID)` (restauración de save) | `CustomerManager.cs:223` | `IsEligibleCustomerAppearance(friend)` en 226, que null-chequea (línea 601) |
| `Load(id)` (elegir comensal único) | `CustomerManager.cs:567` | `IsEligibleCustomerAppearance(ch)` en 568 (null-check interno) |
| `Load(id)` (pool de amigos elegibles) | `CustomerManager.cs:649` | `IsEligibleCustomerAppearance(c)` en 650 |
| `Load(bestA)` / `Load(bestB)` (afinidad ≥90) | `CustomerManager.cs:852, 853` | `IsEligibleCustomerAppearance(fa) && IsEligibleCustomerAppearance(fb)` en 854, con cortocircuito antes de acceder a `.characterID` |
| `Load(id)` (relleno de grupo) | `CustomerManager.cs:871` | `IsEligibleCustomerAppearance(ch)` en 872 |
| `Load(id)` (ambientación del menú) | `AmbientCharacterSpawner.cs:177` | `if (ch == null ...)` en 178 |
| `Load(helperID)` (teléfono) | `PhoneUIController.Apps.cs:291` | `helperSO != null` comprobado en 297 y 308 antes de acceder a miembros |

**Nota:** `CharacterSO.ResolveByID` (línea 223) es un pasa-through a `Load` y también devuelve `null` si no encuentra; los llamantes son responsables del null-check.

**Falso positivo descartado:** ninguna llamada a `Load()` usa el resultado sin comprobar null.

### Patrón 3 — Comparaciones de identidad case-sensitive (`==` / `Equals` por defecto)

**Gravedad:** Baja (un solo sitio, prácticamente inofensivo).

| Hallazgo | Archivo:línea | Gravedad | Descripción |
|---|---|---|---|
| P3-A | `AmbientCharacterSpawner.cs:178` | Baja | `ch.characterID == "juan"` es una comparación **case-sensitive** tras haber excluido `"juan"` con `OrdinalIgnoreCase` en la línea 176. Inconsistencia: si un ID canónico fuera `"JUAN"` o `"Juan"`, la exclusión de la línea 178 fallaría. En la práctica los ID del catálogo son minúsculas, por lo que el efecto real es nulo hoy. |

Comparaciones verificadas **correctas** (`OrdinalIgnoreCase`): `CustomerManager.cs:218-219`, `CustomerManager.cs:579`, `CustomerManager.cs:961` (HashSets), `AmbientCharacterSpawner.cs:176`, y las claves de caché/Release/TrimUnused de `CharacterCatalog` (todas `OrdinalIgnoreCase`).

### Patrón 4 — Listas paralelas desalineadas (ids vs `CharacterSO` recorridas por índice común)

**Gravedad:** Ninguna evidencia en el alcance de esta auditoría.

No se encontró ningún sitio fuera de `PrologueController` (referencia de bug conocida, fuera de alcance directo) que recorra una lista de ids y una lista de `CharacterSO` por el mismo índice. `CustomerManager` resuelve cada id individualmente vía `Load()` (líneas 223, 567, 649, 852-853, 871), por lo que no hay desalineación por índice común.

**Falso positivo descartado:** no hay listas paralelas desalineadas en los archivos auditados.

### Patrón 5 — Uso de `CharacterSO` tras `Release()` / `TrimUnused()`

**Gravedad:** Baja (monitoreo). Protección correcta presente, pero residual.

| Sitio | Archivo:línea | Comportamiento |
|---|---|---|
| Liberación de clientes que se van | `CustomerManager.cs:389` | `CharacterCatalog.Release(id)` solo si `id` no está en `protectedIds` (línea 383, `CollectProtectedCharacterIds`, `HashSet` con `OrdinalIgnoreCase`) |
| Podado de caché tras clientes | `CustomerManager.cs:392` | `TrimUnused(protectedIds, force: false)` |
| Liberación individual de comensal | `CustomerManager.cs:947` | `Release(normalized)` con misma protección de `protectedIds` (línea 941-945) |
| Podado bajo demanda | `CustomerManager.cs:950, 956` | `TrimUnused(protectedIds, force: ...)` |

**Análisis:** `Release` solo evict del caché; **no destruye** el `CharacterSO` ni invalida referencias vivas en escena (clientes, avatar, helper). El siguiente `Load` vuelve a cargar desde `Resources`. `protectedIds` cubre clientes activos, jugador, helper guardado, apariencia del player y workers activos (`CollectProtectedCharacterIds`, líneas 959-1030 aprox.), con `OrdinalIgnoreCase`.

**Riesgo residual:** si algún código externo asume que un `CharacterSO` sigue en caché tras un `Release` y consulta `IsCached` esperando `true`, obtendría `false` y recargaría. No se encontró tal suposición en los archivos auditados.

**Falso positivo parcial:** la existencia de `Release`/`TrimUnused` no es por sí misma un hallazgo; el uso aquí está protegido por el conjunto de IDs protegidos.

## 5. Observaciones adicionales (sin gravedad asignada)

- `CustomerManager.GetEligibleFriendIds()` (línea 608) usa `GetIds(CharacterFilter.Customer)` y filtra excluidos con `OrdinalIgnoreCase`. El orden de `GetIds` determina el orden del pool de elegibles, aunque la elección final usa `Random.Range`, por lo que el orden no determina el resultado de aparición de comensales.
- `AmbientCharacterSpawner.LoadAvailableFriends()` (líneas 170-195) construye `availableFriends` en orden de `GetIds(All)`; la selección de spawn usa `Random.Range`, por lo que el orden solo afecta la composición inicial del pool, no al personaje concreto spawnado.
- `WorkerManager.cs` no usa `CharacterCatalog` (0 coincidencias en grep); gestiona `WorkerSO` directamente. Fuera de este informe.

## 6. Resumen de gravedad

| Gravedad | Cantidad | Sitios |
|---|---|---|
| Alta | 0 | — |
| Media | 4 | `PlayerController.cs:215-216`, `PlayerController.cs:219-220`, `RestaurantBootstrap.cs:799`, `RestaurantBootstrap.cs:803-804` |
| Baja | 1 | `AmbientCharacterSpawner.cs:178` |
| Ninguno / verificado OK | — | Todas las llamadas a `Load()` protegidas; comparaciones `OrdinalIgnoreCase` correctas; `Release`/`TrimUnused` con `protectedIds`; sin listas paralelas |

## 7. Conclusión

La mayor exposición de riesgo es el **Patrón 1** (selección del protagonista por defecto mediante `GetIds(...)[0]` con orden no garantizado cuando se usa el fallback `LoadAll`), presente en 4 sitios (`PlayerController.cs` y `RestaurantBootstrap.cs`). El impacto se limita a la primera ejecución sin `selectedPlayerCharacterID` previo, ya que tras la primera elección la identidad se persiste en `SaveData`.

No se encontró uso de `Load()` sin null-check, ni listas paralelas desalineadas, ni `Release`/`TrimUnused` sin protección de IDs protegidos. La única inconsistencia menor es la comparación case-sensitive en `AmbientCharacterSpawner.cs:178`.

**Restricciones respetadas:** no se modificó código fuente, no se ejecutó Unity, no se usó git, no se tocaron escenas ni `SaveData`.

---

*Informe generado por el agente `lead` (auditoría de solo lectura). Carpeta de destino: `Reports/L4_12/AGY/AUDIT_CATALOGO_USOS.md`.*
