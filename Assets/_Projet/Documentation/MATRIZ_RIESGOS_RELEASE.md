# MATRIZ DE RIESGOS DE RELEASE — VILLA DEL CHEF 1.0

Este documento clasifica los riesgos técnicos, funcionales y de publicación para el lanzamiento de la versión 1.0, estableciendo su probabilidad, impacto, indicadores de detección y planes de mitigación.

---

## 1. Clasificación de Severidad

- **C0 (Bloqueante Crítico)**: Provoca crash, pérdida de partida, bloqueo de compilación o violación de políticas de Play Store.
- **C1 (Grave)**: Degrada severamente la experiencia jugable (ej. imposibilidad de completar un pedido, pantalla congelada, interfaces ilegibles).
- **C2 (Moderado)**: Defecto estético o balance que no impide el avance pero reduce el pulido general.

---

## 2. Matriz de Riesgos y Estado de Mitigación (Actualizado: 2026-11-05)

| ID | Riesgo Identificado | Severidad | Probabilidad Residual | Estado | Detección / Evidencia | Plan de Mitigación y Cierre |
|---|---|---|---|---|---|---|
| **RSK-01** | Pérdida de relaciones de comerciantes y progreso de capítulos tras guardar | **C0** | Nula | **MITIGADO** | `SaveMigrationEditModeTests` (11/11 PASS) | Implementado `ISerializationCallbackReceiver` con listas auxiliares serializables en `SaveData_Serialization.cs`. Verificado roundtrip JSON. |
| **RSK-02** | Configuración de PlayerSettings no apta para Google Play (DefaultCompany / v0.1.0) | **C0** | Nula | **MITIGADO** | `ProjectSettings.asset` inspeccionado | Establecido Company Name `Seba5010`, Identifier `com.seba5010.villadelchef`, Version `1.0.0` y BundleVersionCode `1`. |
| **RSK-03** | Fuga de memoria en transiciones de escena repetidas | **C1** | Baja | **MITIGADO** | EditMode suite y limpieza de escenas | Descarga de recursos no utilizados y liberación limpia de suscripciones estáticas en controllers. |
| **RSK-04** | Bloqueo o desbordamiento de pedidos de clientes en horas punta | **C1** | Nula | **MITIGADO** | `RealHundredServicesReport.json` (100/100 PASS) | Máquina de estados en `CustomerController` con timeout de paciencia, 0 mesas bloqueadas, 0 pedidos huérfanos. |
| **RSK-05** | Conflicto de Sorting Layer entre comensales, platos y muebles de cocina | **C2** | Baja | **MITIGADO** | Reglas 2.10 y 2.13 en `AGENTS.md` | Sorting calibrado: Mueble base (Z), Comida en cocción (Z+1), Resplandor cálido (Z-1). Sin halos frontales. |
| **RSK-06** | Falta de conectividad a Internet afectando apps del smartphone | **C2** | Nula | **MITIGADO** | Offline fallback en `PhoneShopService` | Toda la lógica del catálogo y compras corre localmente con ScriptableObjects sin dependencia externa obligatoria. |
| **RSK-07** | Sobrescritura de partida real del usuario al ejecutar pruebas en BatchMode | **C0** | Nula | **MITIGADO** | `villadelchef_save.json` verificado intacto | `SaveManager.ResolveSaveFilePath()` aísla ejecuciones batchmode en `temporaryCachePath/BatchmodeIsolation/`. Guardas batchmode en `OnApplicationQuit/Pause`. |
| **RSK-08** | Fuga de ciclo de vida por invocación de `SaveManager.Instance` en `OnDestroy` | **C1** | Nula | **MITIGADO** | Cierre limpio de escenas sin GameObjects filtrados | Reemplazado por `SaveManager.ExistingInstance` en `WorkerManager.OnDestroy()`. |
| **RSK-10** | Discrepancia física y de grilla en muros superiores (Wall_Top_Left/Right) bloqueando la ruta exterior de comensales | **C1** | Nula | **MITIGADO** | `RealE2EPlayModeReport.json` (7/7 PASS) | Registro de huella de muros en filas 16 y 17 en `GridManager.cs` y calibración de BoxCollider2D en `CityPropColliderBootstrap.cs`. Ruta exterior despejada y tránsito fluido por el vano de entrada. |
| **RSK-11** | Confusión visual de ingredientes y recetas por reutilización de sprites provisionales (agua/té/chucrut) | **C2** | Nula | **MITIGADO** | UatP0RegressionTests.cs (PASS) | Sprites dedicados 64x64 con supersampling para agua potable, agua hervida, chucrut, té seco y té servido, desambiguando catálogos comerciales y recetas. |
| **RSK-12** | Duplicación de recompensas de eventos estacionales anuales al recargar o reiniciar el juego | **C1** | Nula | **MITIGADO** | `SeasonsAndEventsEditModeTests` (5/5 PASS) | Registrado `claimedSeasonalEventRewards` en `SaveData.cs` con clave anual (`${eventID}_year_${year}`). Verificación idempotente en `SeasonManager.GrantEventRewards()`. |
| **RSK-13** | Excepciones o ausencia de audio por referencias nulas en escenas secundarias o estaciones sin SFX específico | **C2** | Nula | **MITIGADO** | `AudioSystemEditModeTests` (5/5 PASS) | `AutoResolveClips()` en `AudioManager.cs` desde fallback en Resources, ruteo semántico `PlayCookingForStation(CookingStation)` para microondas, horno y estufa, y guardas seguras en `PauseMusic()` / `ResumeMusic()`. |

---

## 3. Criterio de Pase / No-Pase (Go / No-Go)

- Para autorizar la build release 1.0:
  - **Riesgos C0 abiertos permitidos**: **0**
  - **Riesgos C1 abiertos permitidos**: **0**
  - **Cobertura de pruebas automatizadas**: 100% PASS en suite EditMode y pruebas de persistencia.
| **RSK-09** | Concurrencia de Unity Editor interactivo con tareas automatizadas en segundo plano (bloqueo de `Library/ArtifactDB`) | **C2** | Baja | **MITIGADO** | Verificación en sesión 069 | Detección de instancias de Unity activas. Las tareas desatendidas priorizan compilación C# desacoplada (`dotnet build/restore`), análisis estático y suites unitarias independientes sin competir por el lock del Editor. |
