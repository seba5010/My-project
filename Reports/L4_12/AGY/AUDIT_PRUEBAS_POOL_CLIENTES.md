# AUDIT_PRUEBAS_POOL_CLIENTES

**Repositorio:** `D:\escritorio\juego creado\My project`
**Tarea:** Auditoría de solo lectura del pool de clientes (`CustomerManager`, `SaveData`, `CharacterSO`, `CustomerSO`).
**Ruta del reporte:** `Reports/L4_12/AGY/AUDIT_PRUEBAS_POOL_CLIENTES.md`
**Idioma:** español
**Restricciones:** solo lectura en producción, escenas, arte, `QuestSO`, `SaveData` y fórmulas de precio/tiempo; **no crear archivos de código** (solo redactar pruebas propuestas en este reporte); git prohibido; no borrar archivos.

---

## 1. Alcance y objeto de auditoría

El pool de clientes se construye a partir del elenco de "Friends" de `Resources/Characters/`. Por partida:
- 1 Friend = Protagonista (Player)
- 1 Friend = Ayudante (Helper/Worker)
- El resto = pool de clientes (`rnormal` + `movimientos_rnormal`)

El Player y el Helper activo quedan excluidos del pool de clientes. Si cambia el helper, el anterior vuelve al pool como cliente elegible y el nuevo queda excluido.

Clases y miembros auditados (archivo:línea):

| Miembro | Archivo:Línea | Visibilidad | Rol |
|---|---|---|---|
| `CustomerManager.availableFriends` | CustomerManager.cs:22 | `public List<CharacterSO>` | Lista manual de Friends disponibles |
| `CustomerManager.SelectEligibleFriendAppearance()` | CustomerManager.cs:552-574 | public | Elige un cliente del pool |
| `CustomerManager.GetEligibleFriends()` | CustomerManager.cs:628-656 | private | Filtra `availableFriends` por elegibilidad |
| `CustomerManager.GetEligibleFriendIds()` | CustomerManager.cs:608-626 | private | IDs de catálogo elegibles (fallback) |
| `CustomerManager.GetExcludedDinerIdentities(SaveData)` | CustomerManager.cs:577-581+ | private static | Identidades excluidas (player + helper) |
| `CustomerManager.IsEligibleCustomerAppearance(CharacterSO)` | CustomerManager.cs:599-606 | internal static | Requisitos de apariencia de comensal |
| `CustomerManager.IsFriendCurrentlyCustomer(string)` | CustomerManager.cs:449-465 | public | ¿Un Friend ya está comiendo como cliente? |
| `SaveData.ResolveHelper()` | SaveData_Chapters.cs:73-84 | public | Resuelve el helper activo (o null) |
| `SaveData.helperContracted` | SaveData_Chapters.cs:71 | public bool | Derivada de `ResolveHelper()` |
| `CharacterSO.HasValidWalkAndIdle()` | CharacterSO.cs:226-278 | public | Valida frames de caminar/reposar |
| `CharacterSO.HasCompleteOutfit(CharacterOutfit)` | CharacterSO.cs:715-716 | public | Animator + preview de un atuendo |
| `HelperIntroDialogUI.GetEligibleHelperFriends()` | HelperIntroDialogUI.cs:267-305 | public static | Friends elegibles como ayudante |

---

## 2. Mapa de cobertura existente vs. requerido

### 2.1 Pruebas ya existentes (cobertura cumplida)

Leído completo: `CastCustomerEligibilityEditModeTests.cs` (1-506) y `FirstHelperEditModeTests.cs` (~180-239, 668 total).

| # | Caso cubierto | Archivo:Línea | Cobertura |
|---|---|---|---|
| E1 | Protagonista y helper excluidos; rotación devuelve helper previo al pool | CastCustomerEligibilityEditModeTests.cs:142 | Player/helper excluidos, rotación de helper |
| E2 | Friend activo nunca duplica mientras haya otros disponibles; vuelve al pool al retirarse | CastCustomerEligibilityEditModeTests.cs:170 | No duplicación, retorno al pool |
| E3 | Sin elegibles no se crea cliente genérico | CastCustomerEligibilityEditModeTests.cs:196 | Null sin elegibles, sin dummy |
| E4 | Friend con apariencia no elegible no se restaura como comensal | CastCustomerEligibilityEditModeTests.cs:224 | Filtro de apariencia en restauración |
| E5 | Comensal siempre usa atuendo Normal, nunca Chef | CastCustomerEligibilityEditModeTests.cs:271 | Outfit Normal para clientes |
| E6 | Mono/Mercaderes nunca entran al elenco del restaurante | CastCustomerEligibilityEditModeTests.cs:306 | `canAppearAsCustomer=false` / `selectableAsHelper=false` |
| E7 | Identidad coincide con nombre legacy y ID canónico; case-insensitive y trim | CastCustomerEligibilityEditModeTests.cs:335 | `IsFriendCurrentlyCustomer` legacy |
| E8 | Helper rotado: anterior vuelve al pool, nuevo excluido | CastCustomerEligibilityEditModeTests.cs:352 | Consistencia de WorkerManager |
| E9 | Grupo sin Friends únicos suficientes no duplica identidades | CastCustomerEligibilityEditModeTests.cs:385 | Admisión de grupo, sin duplicidad |
| E10 | Helper inválido (Zack) permanece elegible para nuevas y restauradas órdenes | FirstHelperEditModeTests.cs:~202 | `ResolveHelper()` null → no exclusión |
| E11 | `GetExcludedDinerIdentities` excluye player y helper seleccionado | FirstHelperEditModeTests.cs:~204-213 | Identidades excluidas con save válido |
| E12 | `helperContracted` no se sobrescribe por flags legacy | FirstHelperEditModeTests.cs:163-181 | Derivada de selección de elenco |

### 2.2 Casos FALTANTEs de cobertura (requeridos para esta auditoría)

Estos 8 casos no tienen prueba existente y se proponen en la sección 3:

| # | Caso faltante | Miembro bajo prueba | Referencia |
|---|---|---|---|
| F1 | Personaje sin `HasValidWalkAndIdle()` (frames incompletos/nulos) → `IsEligibleCustomerAppearance` false | `CustomerManager.IsEligibleCustomerAppearance` | CustomerManager.cs:599-606 |
| F2 | Personaje sin `GetAnimator(CharacterOutfit.Normal, false)` → no elegible como comensal | `CustomerManager.IsEligibleCustomerAppearance` | CustomerManager.cs:599-606 |
| F3 | Helper sin outfit de chef completo → `ResolveHelper()` null, NO se excluye del pool | `SaveData.ResolveHelper()` | SaveData_Chapters.cs:73-84 |
| F4 | `GetExcludedDinerIdentities` con `save == null` → `HashSet` vacío, sin excepción | `CustomerManager.GetExcludedDinerIdentities` | CustomerManager.cs:577-581 |
| F5 | `IsFriendCurrentlyCustomer` con `activeCustomers` vacío/null → false, sin NRE | `CustomerManager.IsFriendCurrentlyCustomer` | CustomerManager.cs:449-465 |
| F6 | Personaje con `characterID` vacío → `IsEligibleCustomerAppearance` false | `CustomerManager.IsEligibleCustomerAppearance` | CustomerManager.cs:599-606 |
| F7 | `availableFriends` con mezcla de elegibles y no-elegibles → `GetEligibleFriends` filtra solo elegibles | `CustomerManager.GetEligibleFriends` | CustomerManager.cs:628-656 |
| F8 | `availableFriends` con duplicados por `characterID` → deduplicación en `GetEligibleFriends` | `CustomerManager.GetEligibleFriends` | CustomerManager.cs:628-656 |

---

## 3. Pruebas propuestas (texto C# sin archivo .cs)

A continuación se redacta el código C# NUnit propuesto para cada caso faltante. **Solo se redactorá aquí; no se creará ningún archivo `.cs`.** Las pruebas siguen las convenciones de `CastCustomerEligibilityEditModeTests.cs` y `FirstHelperEditModeTests.cs`: mock polimórfico de `SaveManager`, helpers de reflexión (`CaptureField`, `SetStaticField`, `SetPrivateField`, `InvokePrivate`, `Track<T>()`), `StaticFlags` / `InstanceFlags`, `LoadCast()`, `CreateTableWithChairs(int)`, y captura/restauración de campos estáticos en `SetUp`/`TearDown`.

### 3.1 Caso F1 — `HasValidWalkAndIdle()` incompleto → no elegible

```csharp
[Test]
public void Personaje_SinWalkAndIdleValido_NoEsElegibleComoComensal()
{
    // Arrange: personaje con normalMovementSprites vacío o con frames nulos.
    var personaje = ScriptableObject.CreateInstance<CharacterSO>();
    personaje.characterID = "sin_movimiento";
    personaje.canAppearAsCustomer = true;
    personaje.normalMovementSprites = new Sprite[0]; // <- 0 frames, falla HasValidWalkAndIdle

    var manager = Track(new GameObject("F1_Manager")).AddComponent<CustomerManager>();
    SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);
    mockSaveManager.CurrentSave = new SaveData { selectedPlayerCharacterID = "alex", selectedHelperCharacterID = "" };

    // Act
    bool elegible = CustomerManager.IsEligibleCustomerAppearance(personaje);

    // Assert
    Assert.IsFalse(elegible, "Sin frames de caminar/reposar válidos no debe ser elegible como comensal.");
}
```

### 3.2 Caso F2 — Sin `GetAnimator(CharacterOutfit.Normal, false)` → no elegible

```csharp
[Test]
public void Personaje_SinAnimatorNormal_NoEsElegibleComoComensal()
{
    // Arrange: personaje con frames válidos pero sin animator de outfit Normal.
    var personaje = ScriptableObject.CreateInstance<CharacterSO>();
    personaje.characterID = "sin_animator";
    personaje.canAppearAsCustomer = true;
    personaje.normalMovementSprites = new Sprite[32];
    for (int i = 0; i < 32; i++) personaje.normalMovementSprites[i] = Track(new Sprite()); // no nulos
    // AnimatorFor(Normal) == null por defecto en SO creado en runtime.

    var manager = Track(new GameObject("F2_Manager")).AddComponent<CustomerManager>();
    SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);
    mockSaveManager.CurrentSave = new SaveData { selectedPlayerCharacterID = "alex", selectedHelperCharacterID = "" };

    // Act
    bool elegible = CustomerManager.IsEligibleCustomerAppearance(personaje);

    // Assert
    Assert.IsFalse(elegible, "Falta GetAnimator(Normal, false) => no elegible como comensal.");
}
```

### 3.3 Caso F3 — Helper sin outfit de chef completo → `ResolveHelper()` null, sigue en pool

```csharp
[Test]
public void Helper_SinOutfitChefCompleto_ResolveHelperDevuelveNull_Y_NoSeExcluyeDelPool()
{
    // Arrange: helper marcado como selectableAsHelper pero sin outfit de chef completo.
    var helper = ScriptableObject.CreateInstance<CharacterSO>();
    helper.characterID = "ayudante_sin_chef";
    helper.selectableAsHelper = true;
    // No se asigna AnimatorFor(ChefWhite) ni PreviewFor(ChefWhite) => HasCompleteOutfit false.

    var data = mockSaveManager.CurrentSave;
    data.selectedHelperCharacterID = helper.characterID;
    data.selectedPlayerCharacterID = "alex";

    // Act: ResolveHelper debe devolver null (no es helper válido).
    var resuelto = data.ResolveHelper();
    Assert.IsNull(resuelto, "Sin outfit de chef completo, ResolveHelper() debe devolver null.");

    // Act: GetExcludedDinerIdentities NO debe contener al helper (sigue elegible como comensal).
    var filter = typeof(CustomerManager).GetMethod("GetExcludedDinerIdentities",
        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
    var excluded = (HashSet<string>)filter.Invoke(null, new object[] { data });
    Assert.IsFalse(excluded.Contains(helper.characterID),
        "Helper sin outfit de chef no debe excluirse del pool de comensales.");
    Assert.IsTrue(excluded.Contains("alex"), "El jugador sí debe excluirse.");
}
```

### 3.4 Caso F4 — `GetExcludedDinerIdentities` con `save == null`

```csharp
[Test]
public void GetExcludedDinerIdentities_SaveNulo_DevuelveHashSetVacio_SinExcepcion()
{
    // Arrange
    var filter = typeof(CustomerManager).GetMethod("GetExcludedDinerIdentities",
        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
    Assert.IsNotNull(filter);

    // Act
    HashSet<string> resultado = null;
    Assert.DoesNotThrow(() => resultado = (HashSet<string>)filter.Invoke(null, new object[] { null }));

    // Assert
    Assert.IsNotNull(resultado);
    Assert.IsEmpty(resultado, "Con save == null el conjunto de excluidos debe estar vacío.");
}
```

### 3.5 Caso F5 — `IsFriendCurrentlyCustomer` con `activeCustomers` vacío/null

```csharp
[Test]
public void IsFriendCurrentlyCustomer_ActiveCustomersVacio_Nulo_DevuelveFalse_SinNRE()
{
    // Arrange
    var manager = Track(new GameObject("F5_Manager")).AddComponent<CustomerManager>();
    // activeCustomers no inicializado / vacío por defecto.

    // Act & Assert
    Assert.IsFalse(manager.IsFriendCurrentlyCustomer("alex"),
        "Lista vacía => false, sin excepción.");
    Assert.IsFalse(manager.IsFriendCurrentlyCustomer(null), "charID null => false.");
    Assert.IsFalse(manager.IsFriendCurrentlyCustomer(""), "charID vacío => false.");
    Assert.IsFalse(manager.IsFriendCurrentlyCustomer("   "), "charID solo espacios => false.");
}
```

### 3.6 Caso F6 — `characterID` vacío → `IsEligibleCustomerAppearance` false

```csharp
[Test]
public void Personaje_ConCharacterIDVacio_NoEsElegibleComoComensal()
{
    // Arrange: personaje con characterID vacío pero apariencia válida por otros medios.
    var personaje = ScriptableObject.CreateInstance<CharacterSO>();
    personaje.characterID = ""; // <- vacío
    personaje.canAppearAsCustomer = true;
    personaje.normalMovementSprites = new Sprite[32];
    for (int i = 0; i < 32; i++) personaje.normalMovementSprites[i] = Track(new Sprite());

    // Act
    bool elegible = CustomerManager.IsEligibleCustomerAppearance(personaje);

    // Assert
    Assert.IsFalse(elegible, "characterID vacío => IsEligibleCustomerAppearance debe devolver false.");
}
```

### 3.7 Caso F7 — `availableFriends` mezcla de elegibles y no-elegibles

```csharp
[Test]
public void AvailableFriends_MezclaElegiblesYNoElegibles_FiltraSoloElegibles()
{
    // Arrange
    var elegible = ScriptableObject.CreateInstance<CharacterSO>();
    elegible.characterID = "elegible_01";
    elegible.canAppearAsCustomer = true;
    elegible.normalMovementSprites = new Sprite[32];
    for (int i = 0; i < 32; i++) elegible.normalMovementSprites[i] = Track(new Sprite());

    var noElegible = ScriptableObject.CreateInstance<CharacterSO>();
    noElegible.characterID = "no_elegible_02";
    noElegible.canAppearAsCustomer = false; // <- excluido por flag

    var manager = Track(new GameObject("F7_Manager")).AddComponent<CustomerManager>();
    manager.availableFriends = new List<CharacterSO> { elegible, noElegible };
    SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);
    mockSaveManager.CurrentSave = new SaveData { selectedPlayerCharacterID = "otro", selectedHelperCharacterID = "" };

    // Act
    var resultado = CaptureField<List<CharacterSO>>(manager, "GetEligibleFriends");

    // Assert
    Assert.AreEqual(1, resultado.Count, "Debe filtrar solo al elegible.");
    Assert.AreSame(elegible, resultado[0]);
    Assert.IsFalse(resultado.Contains(noElegible));
}
```

### 3.8 Caso F8 — `availableFriends` con duplicados por `characterID`

```csharp
[Test]
public void AvailableFriends_DuplicadosPorCharacterID_SeDeduplican()
{
    // Arrange: dos instancias con el mismo characterID.
    var copiaA = ScriptableObject.CreateInstance<CharacterSO>();
    copiaA.characterID = "duplicado_x";
    copiaA.canAppearAsCustomer = true;
    copiaA.normalMovementSprites = new Sprite[32];
    for (int i = 0; i < 32; i++) copiaA.normalMovementSprites[i] = Track(new Sprite());

    var copiaB = ScriptableObject.CreateInstance<CharacterSO>();
    copiaB.characterID = "duplicado_x"; // mismo ID que copiaA
    copiaB.canAppearAsCustomer = true;
    copiaB.normalMovementSprites = new Sprite[32];
    for (int i = 0; i < 32; i++) copiaB.normalMovementSprites[i] = Track(new Sprite());

    var manager = Track(new GameObject("F8_Manager")).AddComponent<CustomerManager>();
    manager.availableFriends = new List<CharacterSO> { copiaA, copiaB };
    SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);
    mockSaveManager.CurrentSave = new SaveData { selectedPlayerCharacterID = "otro", selectedHelperCharacterID = "" };

    // Act
    var resultado = CaptureField<List<CharacterSO>>(manager, "GetEligibleFriends");

    // Assert
    Assert.AreEqual(1, resultado.Count, "Duplicados por characterID deben deduplicarse.");
    Assert.AreSame(copiaA, resultado[0]);
}
```

> **Nota sobre helpers usados:** `CaptureField<T>(target, methodName)` invoca un método privado/estático y devuelve su resultado; `SetStaticField(type, fieldName, value)` y `SetPrivateField(target, fieldName, value)` son los helpers de reflexión ya establecidos en las suites de prueba existentes (`StaticFlags = BindingFlags.Static | Public | NonPublic`; `InstanceFlags = BindingFlags.Instance | Public | NonPublic`). `Track<T>()` registra objetos para limpieza en `TearDown`.

---

## 4. Conclusión de la auditoría

El pool de clientes está bien protegido contra duplicidad y contra la inclusión del Player/Helper activo (cobertura E1-E11). El uso de `GetExcludedDinerIdentities` tanto en `GetEligibleFriends()` como en `GetEligibleFriendIds()`, y la deduplicación por `characterID` con `HashSet(StringComparer.OrdinalIgnoreCase)`, garantizan que un Friend no aparezca dos veces como comensal ni quede huérfano en el pool tras un cambio de helper.

Sin embargo, faltan pruebas para los escenarios de borde listados en la sección 2.2 (F1-F8). En particular:

- **F1 y F2** validan que `IsEligibleCustomerAppearance` es una puerta rigurosa: un personaje sin animación de caminar/reposar o sin controlador de outfit Normal no puede ser comensal, evitando clientes "mudos" o sin movimiento.
- **F3** refuerza la regla de oro de que el helper debe tener outfit de chef completo; si no, `ResolveHelper()` devuelve null y el personaje **no** se excluye del pool de comensales (sigue elegible).
- **F4 y F5** cubren robustez ante `save == null` y colecciones vacías/null, preveniendo NRE en arranques en escena aislada o saves corruptos.
- **F6** cierra el requisito de `characterID` no vacío como condición mínima de identidad.
- **F7 y F8** validan el filtrado y deduplicación de `GetEligibleFriends()` cuando `availableFriends` se asigna manualmente con mezclas y duplicados.

**Recomendación:** implementar las 8 pruebas propuestas en la sección 3 como métodos `[Test]` dentro de una fixture EditMode existente (por ejemplo `CastCustomerEligibilityEditModeTests.cs` o una nueva fixture `CustomerPoolEligibilityEditModeTests.cs`), reutilizando el `MockSaveManager` y los helpers de reflexión ya establecidos. Sin crear archivos de código adicionales por ahora, este reporte sirve como especificación lista para ser transcrita a C# por el equipo de QA.

**Estado del reporte:** listo para entrega. No se ha modificado producción, escenas, arte, `QuestSO`, `SaveData` ni fórmulas de precio/tiempo. No se han creado archivos `.cs`. No se ha usado git.

---
Fin del reporte `AUDIT_PRUEBAS_POOL_CLIENTES.md`.
