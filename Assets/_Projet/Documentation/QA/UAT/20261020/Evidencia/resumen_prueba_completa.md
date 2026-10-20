# Resumen de la prueba completa — UAT-02

**Corte:** 2026-10-20  
**Alcance:** las 52 fichas `VDC-UAT-001..052` de la sección 8 de `TAREAS_PENDIENTES_CONSOLIDADAS_20261020.md`.  
**Build:** Windows x64 Development, `Builds/Windows/VillaDelChef/VillaDelChef.exe`.  
**HEAD:** `7fbdedee` (más parches locales sin commit).  

## 1. Resultado ejecutivo

| Comprobación | Resultado |
|---|---|
| Compilación `Assembly-CSharp-Editor.csproj` | **0 errores**, 5 warnings conocidos |
| EditMode | **126/126 PASS**, 0 failed, 0 skipped |
| Smoke PlayMode de `02_Restaurant` | Escena activa correcta, `PauseMenuUI` presente, 135 colliders, 12/12 props, pausa `timeScale=0`, sin excepciones |
| Smoke del ejecutable | `00_Boot` → `01_MainMenu`, sin excepciones |
| Build Windows | **Succeeded**, 0 errores, 8 warnings, 811,4 MB |

## 2. Cobertura de las 52 UAT

El checklist completo está en `checklist_uat.csv`. Recorrió las 52 filas, pero **no** se autoaceptó ninguna:

| Estado | Cantidad | Significado |
|---|---:|---|
| `PARCIAL_AUTOMATIZADO` | 10 | Hay parche y/o prueba de código; falta la reproducción humana o de input. |
| `REQUIERE_REVISION_HUMANA` | 1 | `027`; depende de assets/animaciones y aprobación visual. |
| `PENDIENTE_APROBACION_ARTE` | 1 | `030`; no se modificó el horno. |
| `PENDIENTE_RUNTIME` | 1 | `032`; hipótesis de escala no reproducida con el mueble exacto. |
| `NOT_RUN` | 39 | Requieren interacción gráfica, capturas, hardware Android o decisión del propietario. |

**Ninguna UAT se marca PASS.** `PARCIAL_AUTOMATIZADO` no es PASS: significa que la causa raíz se atacó y hay evidencia de compilación/test, pero la aceptación de la ficha sigue pendiente.

## 3. Cobertura P0

Los 12 P0 quedaron así:

- **9 parciales:** `003`, `007`, `016`, `017`, `018`, `021`, `037`, `043`, `049`.
- **3 pendientes:** `027` (revisión humana), `030` (arte) y `032` (runtime).

El detalle de archivos, cambios y límites está en `informe_parches_p0.md`.

## 4. Evidencia durable

- `Logs/QA_UAT_20261020/EditMode_Final3.xml`
- `Logs/QA_UAT_20261020/EditMode_Final3.log`
- `Logs/QA_UAT_20261020/PlayMode_Smoke_Final2.log`
- `Logs/QA_UAT_20261020/Player_Final2_Smoke.log`
- `Logs/QA_UAT_20261020/Build_Windows_Final2.log`
- `Evidencia/checklist_uat.csv`
- `Evidencia/informe_parches_p0.md`

## 5. Hallazgos abiertos relevantes

1. **Friends omitidos del Main Menu:** el `Player.log` repite `[AmbientCharacterSpawner] '<id>' omitido ... frames insuficientes o no elegible` para todos los Friends. Afecta la ambientación y está relacionado con `UAT-019`/`027`; no se tocaron los assets de Codex.
2. **Horno (`UAT-030`):** no hay evidencia visual nueva; sigue pendiente de captura y aprobación.
3. **Ghost/escala (`UAT-032`):** no se reprodujo con el mueble exacto; no se cambió la escala sin medir.
4. **Botones de pausa:** el smoke confirma que el panel existe y que `Pause()` congela el tiempo; no se pulsaron “Guardar y volver al menú”, fullscreen ni salir en una sesión gráfica.
5. **Android:** no hay dispositivo físico; `VDC-ANDROID-001` sigue bloqueada.

## 6. Limitaciones

- El smoke PlayMode abre `02_Restaurant` directamente porque el bucle de `00_Boot` no avanza de forma fiable en batchmode. El ejecutable sí se probó desde `00_Boot` hasta `01_MainMenu`.
- No hay capturas 16:9/20:9 ni video de input en esta pasada.
- El save del jugador se abrió al lanzar el build; no se creó un respaldo previo.
- No se hizo `git commit` ni `git push`.
- No se sustituyeron assets ni se aceptó release 1.0.

## 7. Próxima revisión humana

Para cerrar las 52 fichas faltan, como mínimo:

1. Abrir el build en una sesión gráfica y probar pausa, guardado, menú, fullscreen/ventana, teléfono, cocina y compras.
2. Capturar 16:9 y 20:9 de las UAT visuales.
3. Reproducir `027`, `030` y `032` con los assets/muebles exactos y aprobar o rechazar los cambios.
4. Medir la apertura de 5 minutos y un pedido inicial completo sin helper.
5. Ejecutar Android en dispositivo físico y firmar una build Release cuando el propietario lo autorice.
