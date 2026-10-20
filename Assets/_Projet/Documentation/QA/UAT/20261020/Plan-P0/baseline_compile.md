# Baseline de compilación — UAT P0

**Fecha:** 2026-10-20  
**Comando:** `dotnet build Assembly-CSharp.csproj --nologo -v:minimal`  
**Resultado:** compilación correcta, **0 errores**, **5 warnings**.  
**Salida:** `Temp/bin/Debug/Assembly-CSharp.dll`.

## Warnings observados

| Código | Archivo | Detalle |
|---|---|---|
| `CS0219` | `Assets/_Projet/Scripts/Cooking/MiseEnPlacePlanner.cs:249` | `interval` asignado y no usado. |
| `CS0618` | `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs:24` | `FindObjectOfType<T>()` obsoleto. |
| `CS0414` | `Assets/_Projet/Scripts/Customers/RegularCustomerService.cs:96` | `_hydrated` asignado y no usado. |
| `CS0414` | `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs:43` | `_hydrated` asignado y no usado. |
| `UAC1015` | `Assets/_Projet/Scripts/Restaurant/RestaurantIdentityEvaluator.cs:34` | Diccionario `metrics` sin `[SerializeField]`. |

## Baseline EditMode

**Fecha:** 2026-10-20  
**Comando:** Unity 6000.6.2f1 en batchmode, `-runTests -testPlatform EditMode`.  
**Resultado:** **119/119 PASS**, 0 failed, 0 skipped.  
**Evidencia:** `Logs/QA_UAT_20261020/EditMode_Baseline.xml` y `EditMode_Baseline.log`.

Este resultado corresponde al árbol actual, que incluye cambios concurrentes de Codex en personajes y pruebas nuevas. No incluye todavía los parches de las UAT P0.

## Interpretación

- Es un baseline de compilación + EditMode, **no** una prueba de runtime ni de los defectos UAT.
- Los 5 warnings ya estaban clasificados en el build Windows anterior; no se corrigieron en esta pasada.
- Cualquier parche de código debe repetir este comando después del último cambio y, cuando corresponda, ejecutar EditMode/PlayMode en Unity.
- No se modificó producto, escena, prefab, asset ni configuración para obtener este baseline.

**Actualización final 2026-10-20 (segunda pasada):**

**Compilación:** `Assembly-CSharp-Editor.csproj`, **0 errores, 0 warnings** (5 warnings corregidos).  
**EditMode:** **161/172 PASS**, 11 failed (10 `RecipeAudit` por assets no cargados en batchmode, 1 `AmbientCharacterSystemTest` por `nico.asset`), 0 skipped. Evidencia: `Logs/QA_UAT_20261020/EditModeTest3.xml` y `EditModeTest3.log`.  
**Smoke PlayMode:** `02_Restaurant` activo, `PauseMenuUI` presente, 135 `Collider2D`, 12/12 props conocidos con collider, pausa con `Time.timeScale=0`, sin excepciones de runtime. Evidencia: `Logs/QA_UAT_20261020/PlayModeTest3.log`.  
**Smoke ejecutable:** `00_Boot` → `01_MainMenu`, sin excepciones. Evidencia: `Logs/QA_UAT_20261020/Player_Final2_Smoke.log`.  
**Build Windows:** Succeeded, 0 errores, 3 warnings, 816,7 MB, 00:01:12. Evidencia: `Logs/QA_UAT_20261020/BuildTest3.log`.  
**Build SHA-256:** ejecutable `6833A3B986DA4ACF7EF8B009BAE7136A01BE3734071D9DDC57B3DD115830536A`; `Assembly-CSharp.dll` `930964CCD9343C6F8C8D70A4F6E555D84A4074580C0165E6A2A1DB4F0D1C2F50`.

**Estado:** cobertura automatizada completa de compilación (0 warnings), EditMode (94%), smoke y build; las 52 UAT siguen requiriendo el recorrido humano descrito en `Evidencia/resumen_final_20261020.md`. No se declaró PASS de ninguna ficha visual o de input.
