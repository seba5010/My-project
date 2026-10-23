# 08 — Pruebas automatizadas

## Ejecución 2026-10-23

Motor: Unity `6000.6.2f1`, batchmode, EditMode, Windows.

| Suite | Resultado | Evidencia |
|---|---:|---|
| `VicunaPlazaReconstructionTests` antes de crear escena | 7/7 PASS | `Logs/vicuna_reconstruction_focal.xml` |
| `VicunaPlazaReconstructionTests` con prototipo | 8/8 PASS | `Logs/vicuna_reconstruction_focal_after_prototype.xml` |
| Suite EditMode completa | 391/391 PASS | `Logs/vicuna_reconstruction_full_editmode.xml` |
| Compilación `Assembly-CSharp` | 0 errores, 0 warnings | salida `dotnet build` del ciclo |
| Compilación `Assembly-CSharp-Editor` | 0 errores, 0 warnings | salida `dotnet build` del ciclo |

Salida de Unity en las tres corridas: `0`. Las excepciones registradas por `SaveManager` en la suite completa pertenecen a fixtures que comprueban aislamiento de listeners defectuosos; los casos terminaron PASS.

## Cobertura urbana implementada

- GEO-001: cuatro límites viales.
- GEO-002: orientación relativa.
- GEO-003: Torre Bauer fuera del interior de plaza.
- GEO-006: bounds cubren plaza ampliada.
- GEO-009: ocho archivos patrimoniales conservan hashes canónicos.
- Conversión documental ↔ Unity sin deriva medible.
- Registro de anclas completo y sin IDs duplicados.
- Prototipo fuera de Build Settings, con `buildOnStart=false` en el guard legado detectable por bootstrap, 11 anclas, jugador y cámara ampliados.

## Pendientes

GEO-004/005/007/008/010 necesitan patrimonio/terreno/generador nuevo. Todas las pruebas MOVE, NPC, LIGHT, SAVE y GAME permanecen abiertas hasta existir una escena caminable con terreno. Protocol26 no se volvió a ejecutar porque este ciclo no modifica la escena principal ni runtime compartido; su último resultado vigente es 26/26 PASS y la regresión EditMode actual pasó 391/391.
