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
