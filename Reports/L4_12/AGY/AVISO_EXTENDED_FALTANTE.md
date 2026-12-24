# AVISO_EXTENDED_FALTANTE

## Resumen

Se implementó el aviso no silencioso para hojas Extended faltantes o inválidas y se agregó una prueba EditMode por personaje seleccionable (cliente/ayudante).

No se ejecutó Unity. No se tocaron arte, escenas, `QuestSO` original, `SaveData`, fórmulas de precios/tiempos ni se usaron comandos git.

## Cambios realizados

### 1) `Assets/_Projet/Scripts/Characters/CharacterExtendedAnimationPlayer.cs`

- En `Bind(string characterId, SpriteRenderer renderer, Animator animator)`:
  - Si `characterId` no está vacío y `animationSet` queda `null` tras `Resources.Load<CharacterExtendedAnimationSetSO>("CharacterExtendedAnimations/" + characterId)`, se emite `Debug.LogWarning` **una sola vez por `characterId`**.
  - Se agregó `static readonly HashSet<string> MissingExtendedWarnings` para deduplicar por `characterId`.
  - Se agregó `using System.Collections.Generic;`.
- No se cambió la firma de `Bind`.
- El flujo de retorno/comportamiento funcional se mantiene igual (solo agrega warning).

### 2) `Assets/_Projet/Scripts/ScriptableObjects/CharacterExtendedAnimationSetSO.cs`

- En `GetFrames(CharacterExtendedAction action, CharacterDirection direction)`:
  - Si `frames` existe pero su largo no es `CharacterExtendedAnimationUtility.TotalFrames` (64), se emite `Debug.LogWarning` **una sola vez por asset** (deduplicado por `GetInstanceID()` con `static readonly HashSet<int>`).
  - El método sigue retornando `new Sprite[0]` en ese caso (sin cambio de contrato/retorno).
- Se agregó `using System.Collections.Generic;`.
- No se cambió la firma de `GetFrames`.

### 3) Prueba EditMode creada

- `Assets/_Projet/Scripts/Core/Editor/ExtendedPorPersonajeEditModeTests.cs`
- Test: `SelectableCharacters_HaveExtendedAnimationSetWith64NonNullFrames`
- Cubre cada `CharacterSO` en `Resources/Characters` con `canAppearAsCustomer == true` o `selectableAsHelper == true`.
- Para cada uno valida:
  - `characterID` no vacío.
  - Existe `Resources/CharacterExtendedAnimations/{characterID}` (`CharacterExtendedAnimationSetSO`).
  - `Frames` no nulo.
  - `Frames.Length == 64`.
  - Ningún frame es nulo.

## Nota de fidelidad al enunciado (campo real)

El enunciado pidió filtrar por `selectableAsCustomer o selectableAsHelper`. En el código real de `CharacterSO` no existe `selectableAsCustomer`; el campo real equivalente para clientes/comensales es `canAppearAsCustomer` (`Assets/_Projet/Scripts/ScriptableObjects/CharacterSO.cs`, campo `public bool canAppearAsCustomer = true;`). La prueba usa el campo real `canAppearAsCustomer` para compilar y cumplir la intención solicitada.

## Verificación

- **No se ejecutó Unity** (por instrucción).
- **`python Reports/Dispatch/precompila.py`**: no pude ejecutarlo desde este entorno de agente porque no hay herramienta de shell disponible en esta sesión (solo edición/lectura/búsqueda/escritura). No se reporta “0 errores” como resultado ejecutado por mí.
- **Verificación estática manual realizada**:
  - Revisé firmas y usos relevantes: no se modificaron firmas.
  - Confirmé campos reales de `CharacterSO` (`characterID`, `selectableAsHelper`, `canAppearAsCustomer`).
  - Confirmé que `CharacterExtendedAnimationUtility.TotalFrames` es la constante usada por el proyecto (64).
  - Confirmé que la nueva prueba sigue el patrón de pruebas EditMode existentes (`#if UNITY_EDITOR`, `NUnit.Framework`, namespace `VillaDelChef.EditorTests`).

### Comando pendiente (para Claude/usuario)

```powershell
python Reports/Dispatch/precompila.py
```

Resultado esperado por la tarea: `0 errores`.

## Archivos tocados (únicos)

- `Assets/_Projet/Scripts/Characters/CharacterExtendedAnimationPlayer.cs`
- `Assets/_Projet/Scripts/ScriptableObjects/CharacterExtendedAnimationSetSO.cs`
- `Assets/_Projet/Scripts/Core/Editor/ExtendedPorPersonajeEditModeTests.cs`
- `Reports/L4_12/AGY/AVISO_EXTENDED_FALTANTE.md` (informe)

No se requirió tocar otros archivos. No hay pendientes de código fuera de estos archivos para esta tarea.
