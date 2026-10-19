# VDC-INT-QA-001 — Resultado Unity Test Runner (EditMode completo)

**Fecha de corrida:** 19/10/2026 05:19:07Z–05:19:08Z (02:19 hora local).  
**Unity:** `6000.6.2f1` (770e33f6875c) — `C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe`.  
**Modo:** `-batchmode -nographics`, sin filtros (suite EditMode completa), sobre **este mismo worktree**.  
**Exit code:** **0** — línea del log: `Test run completed. Exiting with code 0 (Ok). Run completed.` (L2120).

## Comando exacto

```powershell
$unity = 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe'
Start-Process -FilePath $unity -ArgumentList @(
  '-batchmode','-nographics',
  '-projectPath','"D:\escritorio\My project"',
  '-runTests','-testPlatform','EditMode',
  '-testResults','"...\QA\Integracion\Agente1\20261019\editmode_full.xml"',
  '-logFile','"C:\Users\seba5\AppData\Local\Temp\opencode\unity_editmode_intqa001.log"'
) -Wait -PassThru -NoNewWindow
```

## Resumen (`editmode_full.xml`)

| Métrica | Valor |
|---|---|
| result | **Passed** |
| total | 20 |
| passed | **20** |
| failed | **0** |
| skipped | **0** |
| inconclusive | 0 |
| duration | 1,53 s |

## Detalle por fixture

| Fixture | total | passed | failed | skipped |
|---|---|---|---|---|
| `MerchantNarrativeEditModeTests` (**lote narrativo auditado**) | 10 | 10 | 0 | 0 |
| `PhoneShopTests` (teléfono; preexistente) | 8 | 8 | 0 | 0 |
| `PhoneMusicTests` (teléfono; preexistente) | 2 | 2 | 0 | 0 |

## Los 10 tests del lote narrativo (todos PASS)

| # | Test | Resultado |
|---|---|---|
| 1 | `AcceptArcQuest_EnforcesOrderAndAttitude` | Passed |
| 2 | `AddMerchantRelationship_ClampsBetween0And10` | Passed |
| 3 | `GetAttitudeDisplayName_ReturnsSpanishLabels` | Passed |
| 4 | `GetAttitudeLine_MapsEachAttitude` | Passed |
| 5 | `LoadQuests_ArcQuestsStartLocked_LateralQuestsStayActive` | Passed |
| 6 | `MerchantArcQuests_AreCanonical_WithAttitudeGateOnFinalChapter` | Passed |
| 7 | `MerchantCharacters_HaveIdentityAndAttitudeLines` | Passed |
| 8 | `QuestProgress_AdvancesRelationshipAndChapter_WithArcCompletionBonus` | Passed |
| 9 | `QuestSaveData_RoundTripsIsAccepted_ThroughJson` | Passed |
| 10 | `QuestSO_RequiresAttitudeDefaultsToFalse` | Passed |

> Nota: `QuestSaveData_RoundTripsIsAccepted_ThroughJson` cubre directamente el roundtrip JSON de `isAccepted` (persistencia del gating) — el punto más sensible del lote.

## Verificación del log de Unity (`unity_editmode_full.log`)

- `error CS` = **0**; `Exception:` = **0**; `NullReference` = **0**.
- Las trazas de pila visibles corresponden a `Debug.Log` informativos del propio flujo de test (p. ej. `[QuestManager] … Misión completada`), no a errores.
- Las únicas 4 coincidencias de la palabra «Failed» son mensajes de cierre de mono: `abort_threads: Failed aborting id …` (benignos, inofensivos).
- La compilación nativa de scripts se ejecutó dentro de la misma corrida (recarga de dominio sin errores): refuerza el resultado de `dotnet build`.

## Límites (NOT_RUN)

- **Play Mode / gameplay interactivo:** NOT_RUN — fuera del alcance de esta tarjeta; queda cubierto por las guías QA Play Mode (`GUIA_QA_NARRATIVA_FASES345_20261019.md`, `GUIA_QA_AYUDANTE_COCINA_AUTONOMA_20261019.md`).
- **Suite ambiental (59 pruebas, `AmbientCharacterSystemTest`):** NOT_RUN como NUnit en esta corrida (se ejecuta por harness propio); pertenece a `VDC-QA-AMBIENT-001`.
- **Android / dispositivo:** NOT_RUN.
- **Migración de save real:** NOT_RUN (el roundtrip JSON sí quedó cubierto por test NUnit).
