# Plan de prueba completa — cierre UAT-02

**Objetivo:** verificar el build completo después de aplicar los parches, cubriendo las 52 fichas UAT, el flujo G1 y las regresiones de sistemas.  
**Regla:** ninguna UAT se cierra por inspección visual aislada; cada una requiere reproducción, evidencia y PASS/FAIL/NOT_RUN.

## 1. Precondiciones

- Build de Windows x64 generado desde el HEAD posterior a los parches.
- Copia de seguridad del save del jugador.
- Resoluciones objetivo: 16:9 (1920x1080 o 1280x720) y 20:9 vertical cuando aplique.
- Logs de Unity/Player accesibles.
- Un solo proceso Unity/Editor sobre el proyecto.
- No hacer commit/push durante la prueba.

## 2. Secuencia

### Fase 0 — Compilación

```powershell
dotnet build Assembly-CSharp-Editor.csproj --nologo -v:minimal -m:1
```

Criterio: **0 errores**. Los 5 warnings conocidos se registran; cualquier warning nuevo es regresión.

### Fase 1 — EditMode completa

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe' `
  -batchmode -nographics -projectPath 'D:\escritorio\My project' `
  -runTests -testPlatform EditMode `
  -testResults 'Logs\QA_UAT_20261020\EditMode_Results.xml' `
  -logFile 'Logs\QA_UAT_20261020\EditMode.log'
```

Criterio: **0 failed, 0 skipped**. Guardar XML, log y conteo exacto.

### Fase 2 — Smoke PlayMode / escenas

1. `00_Boot` → `01_MainMenu` → clic real → botones visibles.
2. `01_MainMenu` → `02_Restaurant` → carga sin excepciones.
3. Abrir/cerrar pausa, teléfono, cocina, construcción y recetas.
4. Guardar, salir y volver a cargar.

Criterio: sin excepciones C0/C1; `Player.log` limpio salvo avisos ya clasificados.

### Fase 3 — Build Windows

Generar build Development con `DetailedBuildReport`, verificar:

- `Succeeded`, 0 errores, warnings comparados con el baseline.
- Ejecutable lanzable.
- `Player.log` sin excepciones.

### Fase 4 — Recorrido UAT completo

Se usa la tabla de la sección 8 de `TAREAS_PENDIENTES_CONSOLIDADAS_20261020.md` como checklist. Para cada ficha:

| Campo | Registro |
|---|---|
| ID | `VDC-UAT-0xx` |
| Build/fecha | hash/ruta del ejecutable |
| Pasos | reproducción mínima |
| Esperado | criterio de aceptación |
| Resultado | PASS / FAIL / NOT_RUN |
| Evidencia | captura, video, log o XML |
| Regresión | sistemas vecinos comprobados |

Orden de cobertura, sin lotes cerrados:

1. Teléfono, compras, scroll, hora, radio y música.
2. Cocina, recetas, estaciones, horno, escalas y construcción.
3. Clientes, paciencia, oleadas, spawn, rutas, colisiones y muros.
4. Mesas, sillas, servicio, cobro, propinas y save/load.
5. Ciudad, exterior, lámparas, clima horario y letreros.
6. Personajes, animaciones, recortes, transparencias, halos e iconos.
7. Economía, precios, XP, niveles y balance inicial.
8. Tutorial, primer servicio y flujo G1 completo.
9. UI responsive 16:9/20:9, safe area, pausa, fullscreen y modo ventana.
10. Regresión final: EditMode + smoke + build.

### Fase 5 — Cierre

- Actualizar cada UAT con su estado real.
- Las que dependan de hardware Android o aprobación visual del propietario quedan `BLOQUEADA` o `ENTREGADA_PARA_REVISION`, nunca `ACEPTADA` por inferencia.
- Registrar `NOT_RUN` explícito para lo que no se haya podido ejecutar.
- No declarar 1.0 hasta que el propietario apruebe arte/UI y exista build Release firmado.

## 3. Evidencia durable

Guardar en `Assets/_Projet/Documentation/QA/UAT/20261020/Evidencia/`:

- `EditMode_Results.xml` y log.
- `Player.log` del build.
- Capturas 16:9/20:9 por UAT.
- `checklist_uat.csv` con 52 filas y estado.
- `resumen_prueba_completa.md` con PASS/FAIL/NOT_RUN y limitaciones.

## 4. Limitaciones conocidas

- Android físico no está disponible en este entorno.
- La aprobación de arte/UI es del propietario.
- Varias UAT son visuales o de input y requieren interacción humana; se documentarán como `NOT_RUN` si no pueden automatizarse.
- Este plan no sustituye la revisión visual ni la firma de release.

## 5. Estado de la ejecución 2026-10-20

Se ejecutaron compilación, EditMode, smoke PlayMode, build Windows y smoke del ejecutable. El detalle está en `Evidencia/resumen_prueba_completa.md`.

- 52 UAT recorridas en el checklist: 10 `PARCIAL_AUTOMATIZADO`, 1 `REQUIERE_REVISION_HUMANA`, 1 `PENDIENTE_APROBACION_ARTE`, 1 `PENDIENTE_RUNTIME` y 39 `NOT_RUN`.
- El smoke PlayMode abre `02_Restaurant` directamente porque el bucle de `00_Boot` no avanza de forma fiable en batchmode; el ejecutable sí se probó desde `00_Boot` hasta `01_MainMenu`.
- No se pulsaron botones ni se tomaron capturas gráficas; por eso no se declaró PASS de ninguna UAT.
