# 10 — Resultados de Pruebas Automatizadas (EditMode)
**Proyecto**: Villa del Chef 1.0 (Windows PC)  
**Fecha de Ejecución**: 24 de Octubre de 2026, 05:01:00 UTC-3  
**Motor**: Unity 6000.6.2f1  
**Runner**: Unity Test Framework (EditMode) en Batchmode  
**Archivo de Resultados**: `Temp/editmode_results.xml` (411.145 bytes)  

---

## 1. Métrica Global de Ejecución

| Métrica | Valor | Porcentaje |
|---|---|---|
| **Total de Tests Ejecutados** | **410** | 100.0% |
| **Tests Aprobados (Passed)** | **409** | **99.76%** |
| **Tests con Fallo (Failed)** | **1** | 0.24% |
| **Inconclusos / Omitidos** | 0 | 0.0% |
| **Tiempo Total de Ejecución** | ~55 segundos | — |

---

## 2. Cobertura de Suites Principales

Todas las suites de lógica de negocio, arquitectura y transacciones concluyeron con **100% PASS**:

- `SaveDictionarySerializationTests`: 100% PASS (incluyendo el test nuevo de métricas `SaveData_RestaurantIdentityMetrics_SurvivesJsonRoundtrip`).
- `MiracleIntegrationEditModeTests`: 100% PASS (4 tests nuevos de ciclo de cooldowns y multiplicadores).
- `PhoneCheckoutTransactionEditModeTests`: 100% PASS.
- `PhoneShopAndHUDRefinementEditModeTests`: 100% PASS.
- `EconomyBalanceSimulationTests`: 100% PASS.
- `KitchenEquipmentIntegrationTests`: 100% PASS.
- `CustomerServiceLifecycleEditModeTests`: 100% PASS.
- `SaveMigrationEditModeTests`: 100% PASS.
- `GridPlacementEditModeTests`: 100% PASS.
- `RecipeMasteryManagerTests`: 100% PASS.
- `QuestManagerEditModeTests`: 100% PASS.

---

## 3. Registro del Único Fallo: Exclusión Obligatoria de Personajes

| Test Fixture | Test Case | Error Registrado | Clasificación Técnica |
|---|---|---|---|
| `AmbientCharacterSystemEditModeTests` | `VDC_QA_AMBIENT_001_FullSuite` | `[FALLÓ 26/32] Frame 0 de amaro tiene dimensiones 132x152 distintas del canvas 210x136.` | **EXCLUIDO_PERSONAJES_PENDIENTE_USUARIO** |

### Análisis de Causa Raíz
El usuario se encuentra trabajando manualmente en la extracción, limpieza de islas y calibración geométrica de los spritesheets de personajes (activos: Mauricio, Amaro, Diego Serena, etc.). De acuerdo con la **EXCLUSIÓN 1 — PERSONAJES** del prompt maestro, queda terminantemente prohibido a los agentes intervenir, regenerar o recalibrar spritesheets de personajes. Por tanto, este defecto queda formalmente catalogado como pendiente de revisión manual del usuario, sin afectar la certificación de los sistemas de código y lógica del juego (409/409 aprobados).
