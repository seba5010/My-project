# FIX_R34_MILAGROS · Invocación segura de eventos de milagro

**Fecha:** 2026-12-23
**Tarea:** aplicar el informe `Reports/L4_12/AGY/AUDIT_R34_INVOKE.md` a los 3 casos de riesgo ALTO de `MiracleManager`.
**Regla:** R34 (AGENTS.md) — recorrer `GetInvocationList()`, saltar targets `UnityEngine.Object` destruidos y aislar cada delegado en `try-catch`.
**Alcance:** cambio mínimo de código; no se ejecutó Unity (lo corre el usuario después).

---

## 1. Cambios aplicados

Archivo modificado: `Assets/_Projet/Scripts/Managers/MiracleManager.cs` (único archivo de juego tocado).

En los 3 sitios de riesgo ALTO se sustituyó la invocación directa por el helper existente `GameEvents.SafeInvokeAction` (declarado `internal` en `Assets/_Projet/Scripts/Core/GameEvents.cs:38`, mismo ensamblado de ejecución, ya importado con `using VillaDelChef.Core;`):

| Línea | Antes | Después |
|---|---|---|
| 115 (`Update`, cierre de restaurante) | `OnMiracleDeactivated?.Invoke(ended);` | `GameEvents.SafeInvokeAction(OnMiracleDeactivated, ended, nameof(OnMiracleDeactivated));` |
| 232 (`TryActivateMiracle`) | `OnMiracleActivated?.Invoke(miracle);` | `GameEvents.SafeInvokeAction(OnMiracleActivated, miracle, nameof(OnMiracleActivated));` |
| 251 (`DeactivateCurrentMiracle`) | `OnMiracleDeactivated?.Invoke(ended);` | `GameEvents.SafeInvokeAction(OnMiracleDeactivated, ended, nameof(OnMiracleDeactivated));` |

`GameEvents.SafeInvoke` (`GameEvents.cs:9-30`) ya implementa exactamente el patrón R34: copia la lista de invocación, omite `d.Target is UnityEngine.Object unityObj && unityObj == null` y captura excepciones por delegado con `Debug.LogWarning`. No se modificó `GameEvents.cs` ni la lógica de milagros (estados, tiempos, multiplicadores, persistencia).

## 2. Revisión de desuscripción en suscriptores

- `Assets/_Projet/Scripts/Characters/CharacterMiracleAura.cs`: se suscribe en `OnEnable` (:84-87) y se da de baja en `OnDisable` (:92-98) de los 4 eventos. **Correcto, sin cambios.**
- `Assets/_Projet/Scripts/UI/MiracleHUDButton.cs`: se suscribe en `OnEnable` (:72-75) y se da de baja en `OnDisable` (:79-85) de los 4 eventos. **Correcto, sin cambios.**

Nota: Unity siempre invoca `OnDisable` antes de `OnDestroy`, por lo que no hace falta un `OnDestroy` adicional en estos componentes. La protección R34 cubre además el caso de un suscriptor que no alcance a desuscribirse (destrucción/pool).

## 3. Prueba EditMode agregada

Archivo nuevo: `Assets/_Projet/Scripts/Core/Editor/MiracleR34EditModeTests.cs` (categoría `VDC_L3_MIRACLES`).

- `ActivatedAndDeactivated_SkipDestroyedSubscriber_AndReachTheRest`:
  - Suscribe un `MonoBehaviour` sonda a `OnMiracleActivated` y `OnMiracleDeactivated`, lo destruye con `DestroyImmediate` (sin desuscribirse) y agrega contadores válidos detrás en la lista.
  - Activa el milagro (`TryActivateMiracle`) y lo termina (`ForceEndActiveForTesting`).
  - Verifica que la sonda destruida recibe 0 llamadas (su handler accede a `gameObject`, lo que lanzaría `MissingReferenceException` si se invocara) y que los contadores válidos reciben exactamente 1 llamada en cada evento, sin excepción.

## 4. Fuera de alcance (sin tocar)

- Los otros 3 sitios de `MiracleManager` de riesgo BAJO (`OnMiraclePointsChanged` :316 y :372, `OnMiracleUnlocked` :342, `OnMiracleEquipped` :440, `OnMiracleUnequipped` :450) siguen con `?.Invoke`; el informe recomienda migrarlos en otra tarea.
- `NightVariantController`, `WindowLightController`, `StallVisualStateController`, archivos de recetario o maestría: intactos.
- No se tocó `SaveData.cs`, fórmulas de precios/tiempos, arte ni escenas.

## 5. Verificación pendiente

- [ ] Ejecutar las suites EditMode en Unity (`MiracleR34EditModeTests`, `MiracleCycleEditModeTests`, `MiracleIntegrationEditModeTests`, `MiracleActorsEditModeTests`) y confirmar 0 fallos.
- [ ] Revisión visual/autorización antes de cualquier commit (regla del repositorio).

## 6. Pendientes de archivos

Ninguno: el helper necesario ya existía en `GameEvents` y el resto de archivos referidos en la tarea no requirió cambios.
