# VDC-QA-AMBIENT-001 — Resultados de Tests Ambientales (Belial/Friends)

**Fecha:** 2026-10-20  
**Entorno:** Unity 6000.6.2f1, BatchMode, EditMode  
**Log completo:** `Logs\QA_UAT_20261020\AmbientTests.log`  
**XML Results:** `Logs\QA_UAT_20261020\AmbientTests.xml`

---

## Resumen Ejecutivo

| Métrica | Valor |
|---------|-------|
| **Total tests** | 59 (suite completa en `AmbientCharacterSystemTest.cs`) |
| **Pasados** | 58 |
| **Fallidos** | 1 |
| **Resultado global** | **FALLÓ** (1 fallo bloqueante) |

> La suite se ejecuta como test NUnit `VDC_QA_AMBIENT_001_FullSuite` en `AmbientCharacterSystemEditModeTests.cs`.

---

## Detalle de Tests (58 PASADOS, 1 FALLADO)

### ✅ Tests Pasados (Categorías Principales)

| # | Test | Qué Valida |
|---|------|------------|
| 1 | CharacterSOs disponibles | 36 Friends cargados desde `Resources/Characters` |
| 2 | Vestuario casual (rnormal) | Todos tienen preview `rnormal` válido |
| 3 | No duplicados en spawn | IDs únicos en actores activos |
| 4 | Límite de pool respetado | Máx. 6 actores concurrentes |
| 5 | Aislamiento de SaveData | Sistema ambiental no contamina persistencia |
| 6 | Normalización canónica 4x16 | Orden Y descendente, X ascendente (c0=top-left, c63=bottom-right) |
| 7 | Mapeo estados 4x16 | IdleDown(0-3), WalkDown(4-7), IdleUp(8-11), WalkUp(12-15), IdleLeft(16-19), WalkLeft(20-23), IdleRight(24-27), WalkRight(28-31), Think(48-51), Celebrate(60-63) |
| 8 | Animación frame-a-frame | Avance 28→29→30→31→28 a 8 FPS con bucle |
| 9 | Retención direccional | WalkLeft→IdleLeft, WalkRight→IdleRight, WalkUp→IdleUp, WalkDown→IdleDown |
| 10 | Microacción Think | Frames 48-51 a 5 FPS, retorno limpio a Idle |
| 11 | Microacción Celebrate | Frames 60-63 a 8 FPS one-shot + callback |
| 12 | Limpieza pooling | `DeactivateAndReset` limpia todo estado |
| 13 | No Preview Fallback | Personajes sin 64 frames excluidos (Juan, test_incomplete) |
| 14 | Actor usa frames canónicos | `normalMovementSprites[0]` no preview estático |
| 15 | Bounding Box estable | `sizeDelta` fijo (125×151 px), pivot (0.5, 0) |
| 16 | Escala y profundidad | Near=125px, Far=85px, Clamped [75..140] px |
| 17 | Dimensiones normalizadas | 29 spritesheets con 4 columnas válidas |
| 18 | Sub-sprites en meta | Cada hoja define set completo de sub-sprites |
| 19 | Geometría idéntica | Celdas con dimensiones exactamente iguales |
| 20 | Pivot Bottom Center | Todos anclan en (0.5, 0) |
| 21 | Orden canónico preservado | c0 top-left, c63 bottom-right |
| 22 | Arte fuente intacto | 24 PNGs originales en `Art/Characters/Friends/` sin modificar |
| 23 | **FALLÓ** — Ver detalle abajo |
| 24 | Perfiles CharacterSO | 18 Friends elegibles tienen `extractionProfile` |
| 25 | frameRects / contentBounds | Perfiles con rects y bounds válidos |
| 26 | Canvas uniforme por personaje | 64 frames con canvas idéntico |
| 27 | ActorRoot estable en frames | `anchoredPosition` constante 0→63 |
| 28 | VisualRoot vs ActorRoot | Offset visual no altera posición lógica |
| 29 | referenceBodyPixelHeight | Escala anatómica preservada en runtime |
| 30 | Feet baseline | `baselineY` consistente en perfiles |
| 31 | Exclusión Juan | Personajes ambiguos fuera de pool ambiental |
| 32 | Overrides manuales | Set/TryGet/Remove operativos |
| 33 | ActionWhitelist WalkIdleOnly | Solo Idle/Walk permitidos |
| 34 | 1000 decisiones Main Menu | Celebrate=0, Think=0 |
| 35 | 1000 decisiones gameplay | Cook=0, Pickup=0, CarryServe=0 |
| 36 | WalkRight → frames 28-31 | Resolver semántico correcto |
| 37 | IdleRight → frames 24-27 | Resolver semántico correcto |
| 38 | Retención WalkUp→IdleUp | Orientación retenida al detenerse |
| 39 | Continuidad Walk | `Play(WalkRight)` preserva fase |
| 40 | Continuidad Idle | `Play(IdleRight)` preserva ciclo |
| 41 | Pool Reset profundo | Limpia acción, orientación, timers |
| 42 | State machine movimiento | Walking, Waiting, Exiting |
| 43 | Safety assert | Acción prohibida → Idle defensivo |
| 44 | Playback semántico | `PlayAction` sincroniza CurrentSprite + UI.Image |
| 45 | Acciones puntuales | Pickup/Celebrate one-shot, callback 1× |
| 46 | Secuencias custom | Sin fallbacks canónicos, isValid/out-of-range controlados |
| 47 | Regresiones Andrés/Alex | Locomociones reales, aislamiento vestuarios Chef |
| 48 | Transit vs Stop waypoints | `shouldPause` correcto |
| 49 | Locomoción custom real | Alex y Andrés animan Walk/Idle en 4 dirs |
| 50 | Ciclos no estáticos | 18 Friends con 4 frames válidos no idénticos |
| 51 | Contrato 64 frames | `HasCanonicalMovementSprites` estricto |
| 52 | Políticas loop/one-shot | Idle/Walk/Cook/Think loop; Pickup/Carry/Celebrate one-shot |
| 53 | Evasión obstáculos | Rutas respetan Fuente y Kioscos (0 colisiones) |
| 54 | Perspectiva monotónica | Escala decrece suave -450→-120 Y |
| 55 | ActorRoot vs VisualRoot | Posición y pivot inmunes a cambios visuales |
| 56 | Identidad direccional | CarryServe Left≠Right, Think direccional, sin fallback Down |
| 57 | Tránsito & Parada | Giro conserva fase, Stop→Idle orientado |
| 58 | Aforo por ruta | `maxConcurrentActors` limita spawns |
| 59 | Idempotencia real | Regeneración produce snapshots idénticos; aislamiento Chef |

---

## ❌ Fallo Detallado: Test 23/23 (y 23/32)

**Mensaje:**
```
[FALLÓ 23/23] Assets/_Projet/Resources/Characters\nico.asset referencia 'Assets/_Projet/Art/Characters/Friends/nico/movimientos_rnormal.png' fuera de Generated/CharacterSprites.
[FALLÓ 23/32] Validación de referencias normalizadas en CharacterSO falló.
```

**Causa Raíz:**
El `CharacterSO` de **nico** (`Assets/_Projet/Resources/Characters/nico.asset`) tiene su array `normalMovementSprites` poblado con sprites provenientes del PNG fuente original (`Art/Characters/Friends/nico/movimientos_rnormal.png`) en lugar de los sprites normalizados generados en `Generated/CharacterSprites/nico/movimientos_rnormal_normalized.png`.

**Por qué ocurre:**
- El pipeline de normalización (Fase 7.UI.C.1B) genera hojas `_normalized.png` y actualiza los metadatos, pero el `nico.asset` no fue refrescado para apuntar a los nuevos sprites.
- Otros 17 Characters sí referencian correctamente `Generated/CharacterSprites/...`.

**Impacto:**
- nico usaría sprites sin normalizar (posible geometría inconsistente, pivot incorrecto, frames desordenados).
- El test de "Conteo Canónico y Derivado" (Test 18) pasó porque la hoja normalizada existe, pero el SO no la usa.

**Solución Requerida:**
1. Abrir `nico.asset` en el Inspector.
2. Re-asignar `normalMovementSprites` desde `Generated/CharacterSprites/nico/movimientos_rnormal_normalized.png` (sub-sprites).
3. O ejecutar `CharacterPipelineEditor.BuildOutfitAnimator("nico", "Normal", ...)` para regenerar y vincular automáticamente.
4. Verificar con `AssetDatabase.GetAssetPath(sprite).StartsWith("Assets/_Projet/Generated/CharacterSprites/")`.

---

## Estado de Belial / Friends (Player.log "frames insuficientes o no elegible")

El log muestra advertencias repetidas para 12 Friends:
```
[AmbientCharacterSpawner] 'amelia' omitido del Main Menu: frames insuficientes o no elegible.
[AmbientCharacterSpawner] 'bruno' omitido del Main Menu: frames insuficientes o no elegible.
[AmbientCharacterSpawner] 'carlos' omitido del Main Menu: frames insuficientes o no elegible.
... (elena, lucas, marina, sofia, tomas, tori)
```

**Análisis:**
- Estos 12 personajes **no tienen 64 frames canónicos** en su `normalMovementSprites` (probablemente usan layouts custom o sheets incompletos).
- El sistema los **excluye correctamente** del pool de ambientación (Main Menu) — comportamiento por diseño (Test 13 pasado).
- **No es un error**: el test valida que sean excluidos y lo están.
- **Belial** no aparece en la lista; si existe como CharacterSO, verificar su `IsAmbientEligible` y `HasCanonicalMovementSprites`.

**Recomendación:**
- Documentar qué Friends son "canónicos 64 frames" vs "custom layout" en `CharacterSO` (`usesCustomLayout`, `customActionSequences`).
- Los 12 excluidos siguen disponibles como **Clientes** en gameplay (usan sus layouts custom), solo no aparecen en Main Menu ambiental.

---

## Conclusión y Próximos Pasos

1. **Fix crítico:** Actualizar `nico.asset` para referenciar sprites normalizados en `Generated/CharacterSprites/nico/`.
2. **Re-ejecutar test** tras fix → debería dar 59/59 PASADOS.
3. **No hacer commit/push** hasta confirmar fix (según instrucciones).
4. Los 12 Friends con "frames insuficientes" están **correctamente excluidos** del Main Menu; no requieren acción salvo que se quiera añadirles soporte ambiental completo (generar 64 frames canónicos).

---

**Archivo de evidencia:** `Assets/_Projet/Documentation/QA/UAT/20261020/Evidencia/AmbientTests_Resultado.md`