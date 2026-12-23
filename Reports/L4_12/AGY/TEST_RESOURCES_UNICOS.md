# Test EditMode: claves únicas en carpetas Resources

**Fecha:** 2026-12-20  
**Alcance:** solo creación del test (no se ejecutó Unity).

## Archivo creado

- `Assets/_Projet/Scripts/Core/Editor/ResourcesUniqueKeysEditModeTests.cs`

## Qué protege

- Recorre con `System.IO` todas las carpetas llamadas exactamente `Resources` bajo `Application.dataPath` (Assets).
- Enumera archivos de forma recursiva, ignorando carpetas cuyo nombre termina en `~`.
- Ignora archivos `.meta`.
- Calcula la clave de carga de cada archivo como la ruta relativa a su raíz `Resources`, sin extensión y con separadores normalizados a `/`.
- Falla si la misma clave aparece en **raíces Resources distintas**, listando en el mensaje las colisiones detectadas (clave, raíz y ruta de archivo).

## Contexto

- Sigue el estilo de los otros tests EditMode de la carpeta (`#if UNITY_EDITOR`, `NUnit`, namespace `VillaDelChef.EditorTests`, `[TestFixture]`, categoría).
- Usa solo miembros públicos y declara variables explícitamente antes de usarlas.
- No se ejecutó Unity ni se modificaron assets/arte. No se usaron comandos git.
- Referencia de contexto: `Reports/L4_12/AGY/RESOURCES_EXTRA_Y_PRECIOS.md` indica 0 colisiones al momento de la auditoría.
