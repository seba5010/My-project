# 04 — Correcciones Implementadas (Fase P0)
**Proyecto**: Villa del Chef 1.0 (Windows PC)  
**Fecha**: 24 de Octubre de 2026  
**Commit Base**: `8e5dd7ff46d29bca17b0143a8b6cd72ecfc3a7f3`  

---

## 1. Resumen Ejecutivo de Correcciones

Durante la Fase P0 de la Operación Cierre 100%, se auditaron y corrigieron cuatro defectos críticos que impedían la certificación técnica de la versión 1.0 para Windows PC:

| ID Defecto | Sistema | Archivos Intervenidos | Tipo de Corrección | Estado |
|---|---|---|---|---|
| **BUG-P0-01** | Persistencia | `SaveData_Serialization.cs`<br>`RestaurantIdentityEvaluator.cs`<br>`SaveDictionarySerializationTests.cs` | Serialización nativa de diccionarios vía `ISerializationCallbackReceiver` | **CORREGIDO_VERIFICADO** |
| **BUG-P0-02** | Milagros / Núcleo | `MiracleManager.cs` | Eliminación de mutación durante iteración en `miracleCooldowns` | **CORREGIDO_VERIFICADO** |
| **BUG-P0-03** | Gameplay / Integración | `MiracleManager.cs`<br>`CookingStation.cs`<br>`CustomerController.cs`<br>`ProgressionManager.cs`<br>`PhoneShopModels.cs`<br>`PhoneShopService.cs`<br>`PhoneCartService.cs`<br>`PhoneUIController.cs` | Conexión real de multiplicadores culinarios, económicos, XP y costos | **CORREGIDO_VERIFICADO** |
| **BUG-P0-04** | Build / Release | `BuildWindows.cs` | Incorporación de pipeline de compilación Release (`BuildOptions.None`) | **CORREGIDO_VERIFICADO** |

---

## 2. Detalle Técnico de Cada Corrección

### 2.1. BUG-P0-01: Serialización de Métricas en `IdentityProfile`
- **Problema Detectado**: `IdentityProfile.metrics` utilizaba un `Dictionary<string, float>` que `JsonUtility` ignoraba silenciosamente. Cada ciclo de guardado y recarga borraba a cero las métricas de identidad culinaria, tradición, innovación y servicio del restaurante.
- **Solución Implementada**:
  1. En `SaveData_Serialization.cs`, se declaró la estructura serializable `SerializedDictStringFloatEntry` con clave string y valor float.
  2. En `RestaurantIdentityEvaluator.cs`, `IdentityProfile` implementó `ISerializationCallbackReceiver`. Antes de serializar (`OnBeforeSerialize`), vuelca el diccionario a una lista serializable `serializedMetrics`. Al deserializar (`OnAfterDeserialize`), reconstruye el diccionario.
  3. Se marcó `[NonSerialized] public Dictionary<string, float> metrics` para cumplir con las directivas de serialización de Unity sin generar advertencias UAC1015.
- **Validación**:
  - Test añadido en `SaveDictionarySerializationTests.cs`: `SaveData_RestaurantIdentityMetrics_SurvivesJsonRoundtrip()`, que verifica la conservación íntegra de claves y valores tras `ToJson` y `FromJson`.

### 2.2. BUG-P0-02: Mutación Concurrente en Cooldowns de Milagros
- **Problema Detectado**: En `MiracleManager.Update()`, el bucle enumeraba `miracleCooldowns` y modificaba sus valores directamente (`miracleCooldowns[kvp.Key] -= Time.deltaTime`), lo que en C# / .NET invalida el enumerador del diccionario y lanza `InvalidOperationException`.
- **Solución Implementada**:
  1. Se extrajo la rutina segura `AdvanceCooldowns(float deltaTime)`.
  2. Se toma una instantánea estática de las claves activas mediante `new List<string>(miracleCooldowns.Keys)`.
  3. Las claves con tiempo `<= 0` se agregan a una lista `keysToRemove` y se eliminan del diccionario tras finalizar la iteración.
- **Validación**:
  - Test añadido en `MiracleIntegrationEditModeTests.cs`: `MiracleManager_AdvanceCooldowns_DoesNotThrowCollectionModifiedException()`, probando múltiples cooldowns simultáneos y expiración intercalada sin excepciones.

### 2.3. BUG-P0-03: Conexión Real de Multiplicadores de Milagros
- **Problema Detectado**: `MiracleManager.GetActiveMultiplier(effectType)` estaba implementado pero ningún sistema consumidor consultaba sus valores. Los milagros activados eran únicamente cosméticos / placebo.
- **Solución Implementada**:
  1. **Velocidad de Cocción (`cookspeed`)**: En `CookingStation.Update()`, el avance del temporizador de cocción ahora se multiplica por `miracleCookSpeed` (`MiracleManager.Instance.GetActiveMultiplier("cookspeed")`), acelerando la preparación de platos al activar milagros de fuego o concentración.
  2. **Salvataje de Platos Quemados (`revivesBurnedDish`)**: En `CookingStation.BurnDish()`, si `MiracleManager.Instance.CanReviveBurnedDish()` está activo, el plato se rescata reseteando `readyElapsed = 0f` en lugar de carbonizarse.
  3. **Oro y Reputación (`gold`, `reputation`)**: En `CustomerController.cs`, al momento de procesar el pago y las propinas de un cliente servido satisfactoriamente, se consultan los multiplicadores activos de oro y reputación, reflejándose en las ganancias finales y el texto flotante de monedas.
  4. **Experiencia Culinaria (`xp`)**: En `ProgressionManager.AddExperience(int amount)`, el XP otorgado se modula por `GetActiveMultiplier("xp")`, impactando todas las vías de ganancia de experiencia (platos preparados, clientes servidos, cosechas).
  5. **Descuento en Ingredientes (`ingredientcost`)**: Se añadió `PhoneShopPricing.GetEffectiveUnitPrice(unitPrice)`, que calcula el descuento porcentual configurado en el milagro. Se integró en `PhoneShopService.ExecuteOrder`, `PhoneShopService.ProcessCartCheckout`, `PhoneCartService.TryGetCartTotal` y `PhoneUIController.CalculateTotal`.
- **Validación**:
  - Tests en `MiracleIntegrationEditModeTests.cs`:
    - `MiracleManager_GetActiveMultiplier_ReturnsCorrectValues`
    - `PhoneShopPricing_GetEffectiveUnitPrice_AppliesDiscount`
    - `ProgressionManager_AddExperience_AppliesMiracleMultiplier`

### 2.4. BUG-P0-04: Pipeline de Compilación Windows Release 1.0
- **Problema Detectado**: `BuildWindows.cs` solo disponía de compilación `BuildOptions.Development` orientada a depuración y logs intensivos.
- **Solución Implementada**:
  1. Se parametrizó `Build(bool exitAfterBuild, bool isRelease)`.
  2. Se añadieron los puntos de entrada:
     - `[MenuItem("Tools/Villa del Chef/Build/Windows x64 (Release 1.0)")] BuildReleaseFromMenu()`
     - `BuildReleaseFromBatch()`
  3. Configurado con `BuildOptions.None`, directorio de destino `Builds/Windows/VillaDelChef_Release/VillaDelChef.exe`, verificación estricta de las 5 escenas de producción y reporte de métricas de tamaño y tiempo.
- **Validación**:
  - Compilación C# verificada con 0 errores y 0 advertencias en `Assembly-CSharp-Editor.csproj`.

---

## 3. Estado de Compilación Global
- `Assembly-CSharp.csproj`: **0 Errores, 0 Advertencias**
- `Assembly-CSharp-Editor.csproj`: **0 Errores, 0 Advertencias**
- Verificación realizada con el compilador Roslyn / .NET 10 SDK de la máquina anfitriona.
