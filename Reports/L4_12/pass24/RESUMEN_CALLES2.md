# CALLES2 — Vicuña, pasada 24

| Intento | Horneado | EditMode | Capturas y comparativa |
|---|---|---|---|
| 1 | Exit 198 antes de cargar el proyecto | Sin ejecutar | Sin regenerar |
| 2a | Conexión local de licencia rechazada en sandbox, ejecución interrumpida | Sin ejecutar | Sin regenerar |
| 2b | Claude desde la sesión del dueño, salida 0 | 1002 aprobadas, 0 fallidas, 3 omitidas de 1005, salida 0 | Captura con salida 0, 08/09/11 y comparativa revisadas |

## Cierre técnico de Codex — 17 de diciembre

El horneado guardó 05_Vicuna con 652.236 celdas y una estimación de 29,93 MB. Los registros finales son step1.log, tests.log, editmode.xml y capturas.log. El primer error está en intento1.log y el rechazo del canal en intento2_sandbox.log. intento2.log es una copia parcial del arranque posterior.

### 2026-12-16 — Codex — CALLES2 bloqueada por Unity Hub (198)

- Modifiqué `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs`. Alineé ejes por nombre y nodos OSM compartidos, filtré pasajes y vías de servicio, aumenté a seis casillas el umbral de poda de extremos libres y añadí una segunda capa de solera para cerrar esquinas en L.
- Revisé 09 y 11 de CALLES1 y la trama local. Los lazos al sur de Chacabuco son service. Supuse que un pasaje de tierra debe tener extremos sobre nodos pavimentados separados al menos seis casillas. Falta verificar enlaces entre calles distintas y extremos largos sin salida.
- En `Reports/L4_12/pass24` dejé `antes.unity.bak` (escena con cambios previos), `step1.log` y `RESUMEN_CALLES2.md`. Añadí esta entrada a `Assets/_Projet/Documentation/AI_SESSION_LOG.md`. Ejecución con guardas temporales en `Reports/Dispatch/unity_pass24.ps1` para omitir borrado de bloqueo y detenerse en 198.
- `git diff --check` del generador sin errores. Unity salió con 198 antes de compilar. Pendiente iniciar sesión en Unity Hub, hornear 05_Vicuna, ejecutar EditMode hasta cero fallos, regenerar y revisar 08, 09, 11 y calles_osm_vs_unity.png en cada vuelta. No se modificaron aserciones ni arte.

## Intento 2 — 2026-12-17 00:08 (relanzado por Claude)
- Causa del bucle de licencias: el Editor corría como usuario `CodexSandboxOffline` (sandbox de Codex) y no podía abrir el canal `LicenseClient-seba5` del dueño. Relanzado desde la sesión del dueño: conecta al instante.
- BuildVicunaCity2026Batch: EXIT 0. EditMode: 1005 total, 1002 pass, 0 fail, 3 skip.
- Capturas en `Reports/QA_Capturas/` (08, 09, 11) revisadas por Claude: damero ortogonal alrededor de la plaza, cruces limpios con soleras, sin escalones. Quedan algunos muñones cortos en la periferia oeste/norte y manzanas vacías (siguiente fase: diseño por manzana).
- Regla: Codex NO debe lanzar Unity (usuario sandbox sin licencia); Unity lo corre Claude.

### 2026-12-17 — Codex — CALLES2, verificación final de pass24

- Generador en `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs` y escena horneada en `Assets/_Projet/Scenes/05_Vicuna.unity`. La ejecución local quedó bloqueada al conectar con el cliente de licencias. Claude completó la vuelta desde la sesión del dueño. Se conservó su filtro del Editor en unity_pass24.ps1.
- Revisé personalmente `Reports/QA_Capturas/08_mapa_general.png`, `09_ciudad_general.png`, `11_ciudad_barrios.png` y actualicé y revisé `Reports/QA_Arte/calles_osm_vs_unity.png` con la vista OSM a la izquierda y Unity a la derecha. En 09 se ven rectos San Martín y Arturo Prat y se distinguen las esquinas con solera. En 08 y 11 desaparecieron los rectángulos asfaltados de servicio al sur de Chacabuco y los grupos densos de pasajes asfaltados. Se conservaron las diagonales de acceso y las manzanas vacías.
- Límites de la solución. La poda de seis casillas opera por segmento. El ajuste a cruces cercanos alcanza 4,5 casillas. Persisten extremos libres al oeste y norte, incluido el ramal de Carlos Ansieta. El filtro de tierra acepta dos nodos pavimentados aunque pertenezcan a la misma calle. En la trama original ocurre en way_768249590 y way_1494502099 de Alameda Las Delicias. Queda pendiente revisar esos extremos y accesos antes de considerar cerrada toda la geometría periférica.
- Verifiqué `Reports/L4_12/pass24/editmode.xml` y los registros de horneado, pruebas y capturas. Las tres etapas terminaron con código 0. De 1005 pruebas, 1002 pasaron, 0 fallaron y 3 de Radio Elqui se omitieron por Audius sin ID, stream ccMixter no disponible y audio local inactivo en batch. Sin cambios en aserciones ni arte del juego. Actualicé `Reports/L4_12/pass24/RESUMEN_CALLES2.md` y esta bitácora.
