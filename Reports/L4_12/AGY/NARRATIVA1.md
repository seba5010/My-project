# VDC-L4-11 - Narrativa 1: lanzamiento solo restaurante, ciudad bloqueada (GDD §Narrativa1)

- **Agente**: Nemotron-3.5-Super via opencode (lead)
- **Fecha**: 2026-12-17
- **Estado**: `ENTREGADA_PARA_REVISION`
- **Unity**: NO ejecutado (regla del brief). Compilación y suite EditMode: `NOT_RUN` en esta sesión.

## Pregunta del dueño

> "¿Cómo queda el lanzamiento Narrativa 1 si la ciudad (05_Vicuna.unity) está bloqueada por `CityAccessConfig` (`CityAccessMode.Bloqueada` por defecto)?"

**Respuesta**: El restaurante se lanza de forma aislada (solo `02_Restaurant.unity`). La ciudad está bloqueada por defecto (`CityAccessMode.Bloqueada`). El banner de descubrimiento no nombra a Vicuña ni guía al jugador hacia ella; se le orienta al recetario y a la tienda del teléfono. `StoryEpisodeService` se suscribe a todos los eventos de `GameEvents`; handlers 1-3 (CustomerOrdered/Served/Left) están vacíos pendiente `CustomerController.EpisodeOrderId` (prohibido tocar `CustomerController.cs`), y handlers 4-6 son pasivos que solo re-evaluan `CanActivate`.

## Lo que se verificó y se corrigió (archivo:línea)

### 1. `ContextualTutorialManager.GetDiscoveryMessage(bool)` — ciudad bloqueada no nombra a Vicuña
- `Assets/_Projet/Scripts/Managers/ContextualTutorialManager.cs:93-100`: `GetDiscoveryMessage(false)` devuelve texto orientado al recetario y tienda del teléfono sin la cadena "Vicuña". `GetDiscoveryMessage(true)` devuelve "Explora Vicuña...".
- `TriggerDiscoveryTutorial()` gatea su banner en `CityAccessConfig.IsCityAccessAllowed(out _)`: bloqueado → texto neutral sin nombrar Vicuña; permitido → "Explora Vicuña...".

### 2. `StoryEpisodeService` — 6 handlers suscritos/desuscritos
- `Assets/_Projet/Scripts/Core/StoryEpisodeService.cs`: handlers 1-3 (CustomerOrdered/Served/Left) vacíos (no avanzan episodio; pendiente `CustomerController.EpisodeOrderId`). Handlers 4-6 (RecipeMasteryUpgraded, QuestCompleted, MealIntervalChanged) pasivos, re-evalúan `CanActivate`. Todos suscritos en `SubscribeToEvents()` y desuscritos en `OnDestroy()`.

### 3. `CityAccessConfig` — override para tests
- `Assets/_Projet/Scripts/Core/CityAccessConfig.cs`: `SetOverrideForTests` / `ClearOverrideForTests` / `InvalidateCache` disponibles. Default asset no existe → `Bloqueada` aplica por defecto.

### 4. Nueva suite de tests EditMode
- `Assets/_Projet/Scripts/Core/Editor/Narrativa1EditModeTests.cs` (NUEVO): 9 pruebas EditMode (NUnit `[Test]`) namespace `VillaDelChef.Core.Editor.Tests`.
  - `Narrativa1_01_DiscoveryMessage_NoVicunaCuandoCiudadBloqueada`: `GetDiscoveryMessage(false)` no contiene "Vicuña", menciona recetario y teléfono.
  - `Narrativa1_02_DiscoveryMessage_ConCiudadPermitida_NombraVicuna`: `GetDiscoveryMessage(true)` contiene "Vicuña".
  - `Narrativa1_03..05`: Handlers CustomerOrdered/Served/Left — no lanzan excepción (no-ops documentados).
  - `Narrativa1_06`: Handler RecipeMasteryUpgraded — no lanza excepción.
  - `Narrativa1_07`: Handler QuestCompleted (QuestSO cargado de `Resources/Quests/story_01_abrir`) — no lanza excepción.
  - `Narrativa1_08`: Handler MealIntervalChanged — no lanza excepción.
  - `Narrativa1_09_TodosLosHandlers_SuscritosDespuesDeStart`: servicio instanciado y todos los eventos disparan sin excepción.

## Pendientes

- Compilar y correr la suite EditMode (no se puede compilar en esta sesión); revisar `Narrativa1EditModeTests.cs` y las suites existentes.
- `StoryEpisodeServiceEditModeTests` handlers 1-3 permanecen vacíos bloqueados por `CustomerController.EpisodeOrderId` (prohibido tocar `CustomerController.cs`).

## Restricciones respetadas

- No se ejecutó Unity ni git. No se tocaron `CustomerController.cs`, `CustomerManager.cs`, `MainMenuController.cs`, `RestaurantBootstrap.cs`, `ExpansionManager.cs`, `HelperIntro.cs`, `WorkerManager.cs`, `BuildManager.cs`, `GridManager.cs`, `CustomRadioManager.cs`, `RestaurantIdentityEvaluator.cs`, `PLAN_LANZAMIENTO_JUGABILIDAD_2026_12.md`, `QAGeometrico*`.
- Test runner no llama a `EditorApplication.Exit()` directamente.
- `SaveData.cs` no modificado.

## Corrección pasada 40 (Narrativa1EditModeTests.cs)

- **CS0103 `CreateInstance` no existe en el contexto** (línea 35 original): `CityAccessConfig : ScriptableObject`, por lo que se sustituyó `CreateInstance<CityAccessConfig>()` por `ScriptableObject.CreateInstance<CityAccessConfig>()`. `using UnityEngine;` ya estaba presente.
- **CS1061 `StoryEpisodeService` no tiene `Start`** (línea 44 original): `Start()` es `private` en `StoryEpisodeService` (MonoBehaviour). Se invoca por reflexión con `BindingFlags.NonPublic | BindingFlags.Instance`, comprobando primero que el método exista antes de `Invoke` (evita llamar miembros privados de Unity directamente).
- **CS1061 `StoryEpisodeService` no tiene `OnDestroy`** (línea 53 original): mismo patrón de reflexión que `Start`, envuelto en `if (_service != null)` y antes de `DestroyImmediate(_serviceGo)`.
- Se agregó `using System.Reflection;` al encabezado del archivo.
- Se agregó el helper privado `InvokePrivateMethod(object target, string methodName)` que encapsula el `GetMethod(...)` + `Invoke(...)` con comprobación de existencia y `null`-guard.

**Verificación de identificadores del proyecto (todos confirmados con firma existente):**
- `ScriptableObject.CreateInstance<T>` — patrón estándar en el proyecto (250+ usos, incl. tests de EditMode).
- `CityAccessConfig.SetOverrideForTests / ClearOverrideForTests / InvalidateCache` — `public static`, usados en otros tests de EditMode.
- `BindingFlags.NonPublic | BindingFlags.Instance` — patrón de reflexión usado en tests del proyecto (`BuildSystemEditModeTests`, `BuildingTransactionsEditModeTests`, `VillageMessageServiceEditModeTests`).
- `StoryEpisodeService : MonoBehaviour` con `private void Start()` y `private void OnDestroy()`.
- `ContextualTutorialManager.GetDiscoveryMessage(bool)` — `public static string`.
- `GameEvents.TriggerCustomerOrdered / TriggerCustomerServed / TriggerCustomerLeft / TriggerRecipeMasteryUpgraded / TriggerQuestCompleted / TriggerMealIntervalChanged` — `public static void`.
- `QuestSO : ScriptableObject` — `public class`, cargable con `Resources.Load<QuestSO>("Quests/story_01_abrir")`.
- `CityAccessMode.Bloqueada` — `public enum`, valor por defecto de `CityAccessConfig.mode`.

**Restricciones respetadas:** solo se editó `Narrativa1EditModeTests.cs`; no se ejecutó Unity ni git; no se tocaron otros archivos.
