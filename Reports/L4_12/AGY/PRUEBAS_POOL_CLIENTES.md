# PRUEBAS_POOL_CLIENTES

**Repositorio:** `D:\escritorio\juego creado\My project`
**Archivo creado:** `Assets/_Projet/Scripts/Core/Editor/PoolClientesFaltantesEditModeTests.cs`
**Fixture / Categoría NUnit:** `VillaDelChef.EditorTests.PoolClientesFaltantesEditModeTests` (`[Category("PRUEBAS_POOL_CLIENTES")]`)
**Código de producción modificado:** ninguno

---

## 1. Resumen de implementación

Se creó la suite EditMode `Assets/_Projet/Scripts/Core/Editor/PoolClientesFaltantesEditModeTests.cs` con los 8 casos faltantes (**F1–F8**) especificados en `Reports/L4_12/AGY/AUDIT_PRUEBAS_POOL_CLIENTES.md` (sección 2.2 y 3), más **3 pruebas nuevas** para el camino de carga perezosa de `CustomerManager.SelectEligibleFriendAppearance()` cuando `availableFriends` está vacío (respaldado por `CharacterCatalog`).

### 1.1 Correcciones aplicadas al código propuesto en la auditoría

Para que todas las pruebas compilen y calcen con la API real del proyecto se corrigieron los siguientes puntos del borrador de `AUDIT_PRUEBAS_POOL_CLIENTES.md`:

1. **`new Sprite()` inválido en Unity:** `Sprite` no tiene constructor público sin parámetros. Se reemplazó por `CreateDummySprite()` usando `Texture2D(2, 2)` y `Sprite.Create(...)`, registrando tanto las texturas como los sprites en `Track<T>()` para su destrucción con `DestroyImmediate` en `TearDown`.
2. **`normalAnimator` faltante en F7 y F8:** `CustomerManager.IsEligibleCustomerAppearance` exige `character.GetAnimator(CharacterOutfit.Normal, false) != null`. En el borrador, los `CharacterSO` creados en memoria para F7 y F8 no tenían `normalAnimator`, por lo que habrían sido rechazados. Se asignó `Track(new AnimatorOverrideController())` en `CreateValidCustomerCharacter(string id)` (y también en F1 y F6 para aislar exactamente la condición probada).
3. **`CaptureField` usado sobre método en F7 y F8:** `GetEligibleFriends` es un método privado de instancia, no un campo. Se reemplazó `CaptureField<List<CharacterSO>>(manager, "GetEligibleFriends")` por `InvokePrivate<List<CharacterSO>>(customers, "GetEligibleFriends")`.
4. **Resolución real de `helper` en F3:** `SaveData.ResolveHelper()` llama a `CharacterSO.ResolveByID(selectedHelperCharacterID)` -> `CharacterCatalog.Load(id)`. Un `ScriptableObject.CreateInstance<CharacterSO>()` en memoria no sería encontrado por `CharacterCatalog.Load` salvo que esté en caché. Se registró el `helper` en `CharacterCatalog._cache` mediante `RegisterCharacterInCatalogCache(helper)` para verificar de forma no vacua que, aun resolviéndose el personaje, `ResolveHelper()` devuelve `null` cuando falta el outfit de chef completo (`HasCompleteOutfit(ChefWhite)` / `ChefBlack`) y no se excluye de `GetExcludedDinerIdentities`.
5. **Tracking y limpieza de recursos:** Todos los `CharacterSO`, `GameObject`, `Texture2D`, `Sprite` y `AnimatorOverrideController` creados se rastrean con `Track<T>()` y se destruyen en `TearDown`.

---

## 2. Cobertura implementada

### 2.1 Casos F1–F8 (`AUDIT_PRUEBAS_POOL_CLIENTES.md`)

| Caso | Método de prueba | Qué verifica |
|---|---|---|
| F1 | `F1_Personaje_SinWalkAndIdleValido_NoEsElegibleComoComensal` | `normalMovementSprites` vacío -> `IsEligibleCustomerAppearance` devuelve `false`. |
| F2 | `F2_Personaje_SinAnimatorNormal_NoEsElegibleComoComensal` | 32 frames válidos sin `normalAnimator` -> `IsEligibleCustomerAppearance` devuelve `false`. |
| F3 | `F3_Helper_SinOutfitChefCompleto_ResolveHelperDevuelveNull_Y_NoSeExcluyeDelPool` | Helper registrado en catálogo sin outfit de chef completo -> `ResolveHelper()` devuelve `null` y su ID no aparece en `GetExcludedDinerIdentities` (el jugador sí aparece). |
| F4 | `F4_GetExcludedDinerIdentities_SaveNulo_DevuelveHashSetVacio_SinExcepcion` | `GetExcludedDinerIdentities(null)` devuelve `HashSet<string>` vacío sin lanzar excepción. |
| F5 | `F5_IsFriendCurrentlyCustomer_ActiveCustomersVacio_Nulo_DevuelveFalse_SinNRE` | Con `activeCustomers` vacío, `IsFriendCurrentlyCustomer` devuelve `false` para ID válido, `null`, `""` y `"   "`. |
| F6 | `F6_Personaje_ConCharacterIDVacio_NoEsElegibleComoComensal` | `characterID` vacío aunque tenga sprites y animator -> `IsEligibleCustomerAppearance` devuelve `false`. |
| F7 | `F7_AvailableFriends_MezclaElegiblesYNoElegibles_FiltraSoloElegibles` | `GetEligibleFriends()` filtra dejando únicamente los `CharacterSO` elegibles. |
| F8 | `F8_AvailableFriends_DuplicadosPorCharacterID_SeDeduplican` | `GetEligibleFriends()` deduplica entradas con el mismo `characterID` preservando la primera. |

### 2.2 Camino nuevo de carga perezosa (`availableFriends` vacío + `CharacterCatalog`)

| Prueba | Qué verifica |
|---|---|
| `CargaPerezosa_AvailableFriendsVacio_NuncaDevuelveJugadorNiAyudanteContratado` | Con `availableFriends` vacío, `SelectEligibleFriendAppearance()` consulta `CharacterCatalog`, devuelve solo comensales elegibles y nunca devuelve al protagonista ni al ayudante contratado (30 muestreos). |
| `CargaPerezosa_AvailableFriendsVacio_NoDevuelvePersonajeQueYaEstaComiendo` | Con todos los comensales elegibles del catálogo en `activeCustomers` excepto uno, `SelectEligibleFriendAppearance()` devuelve exclusivamente al único libre (10 muestreos). |
| `CargaPerezosa_AvailableFriendsVacio_DevuelveNullSiNoHayElegibles` | Cuando todos los comensales elegibles del catálogo están excluidos (jugador) o ya comiendo, `SelectEligibleFriendAppearance()` devuelve `null`. |

---

## 3. Aislamiento EditMode y restauración de estado

En `[SetUp]` y `[TearDown]`:
- Se llama a `CharacterCatalog.ResetCacheForTests()` antes y después de cada prueba.
- Se capturan y restauran todos los singletons y campos estáticos tocados (`SaveManager._instance`, `SaveManager._applicationQuitting`, `CustomerManager.Instance`, `WorkerManager.Instance`, `RecipeManager._instance`, `BuildManager.Instance`, `RestaurantOperatingManager.Instance`, `ProgressionManager.Instance`, `RuntimeLifecycle.quitting`, `WorkerController.ShowHelperBubbles`).
- Se usa `MockSaveManager` polimórfico sin disco ni llamadas a `Awake`/`Start`.

---

## 4. Verificación

Ejecución de `python Reports/Dispatch/precompila.py` (sin ejecutar Unity):

- `Assembly-CSharp`: **0 errores** (6 archivos nuevos)
- `Assembly-CSharp-Editor`: **0 errores** (101 archivos nuevos)
- `Jugador-PC`: **0 errores** (6 archivos nuevos)
- `Jugador-Android`: **0 errores** (6 archivos nuevos)

Restricciones respetadas: no se ejecutó Unity, no se usó git, no se borraron archivos, no se tocó `AudioManager`, código de producción, `SaveData`, arte, escenas ni economía.
