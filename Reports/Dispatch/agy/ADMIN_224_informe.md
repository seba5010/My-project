# Informe ADMIN_224 — Correcciones del panel de administración (`/panel/`)

**Fecha:** 2026-12-26
**Agente:** Antigravity (Gemini Hydrogen Medium)
**Estado:** ENTREGADA_PARA_REVISION (sin ejecución de consola por restricción de entorno)

---

## Archivos tocados

- `villa_chef_api/villa_chef_api/settings.py` (EDITADO)
- `villa_chef_api/panel/views.py` (EDITADO)
- `villa_chef_api/panel/templates/panel/base.html` (EDITADO)
- `villa_chef_api/panel/templates/panel/resumen.html` (EDITADO)
- `villa_chef_api/panel/templates/panel/jugador.html` (EDITADO)
- `villa_chef_api/panel/static/panel/panel.css` (EDITADO)
- `villa_chef_api/panel/static/panel/panel.js` (EDITADO)
- `villa_chef_api/panel/static/panel/favicon.svg` (NUEVO)
- `villa_chef_api/panel/tests.py` (EDITADO)
- `villa_chef_api/stats/tests.py` (EDITADO)
- `villa_chef_api/README_BACKEND.md` (EDITADO)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (EDITADO - solo append)
- `Reports/Dispatch/agy/ADMIN_224_informe.md` (NUEVO)

---

## Detalle por punto

### Seguridad
1. **`PANEL_PROXIES_CONFIABLES` y `_ip_cliente` (`settings.py`, `panel/views.py`)**:
   - Se agregó `PANEL_PROXIES_CONFIABLES` en `settings.py` leyendo la variable de entorno homónima (`0` por defecto).
   - `_ip_cliente(request)` usa solo `REMOTE_ADDR` cuando `PANEL_PROXIES_CONFIABLES <= 0`. Cuando `N > 0`, toma el elemento `N` contando desde la derecha de `HTTP_X_FORWARDED_FOR` (`partes[-N]`) o `REMOTE_ADDR` si hay menos de `N` valores.
2. **Límites por IP sola y por usuario solo (`panel/views.py`)**:
   - Además del límite por IP+usuario (`5` fallos / 15 min), se agregaron límites por IP sola (`20` fallos / 15 min) y por usuario solo (`30` fallos / 15 min).
   - Se implementó `_incrementar_fallo(clave)` con `cache.add(clave, 1, timeout=VENTANA_LOGIN_SEGUNDOS)` y `cache.incr(clave)` para evitar pérdida de intentos concurrentes y no extender la ventana con cada fallo.
   - Al ingresar correctamente, se borran los contadores de IP+usuario y de usuario solo, conservando el de IP sola.
3. **Respuesta uniforme `401` en formulario de entrada (`panel/views.py`)**:
   - `entrar` responde siempre con código `401` y el mismo mensaje (`Credenciales inválidas o usuario sin permisos de administrador.`) cuando la clave falla o el usuario existe pero no es administrador.
   - `panel_admin_required` mantiene `403` para sesiones activas sin permisos en las vistas del panel.
4. **Documentación de `LocMemCache` (`villa_chef_api/README_BACKEND.md`)**:
   - Se documentó `PANEL_PROXIES_CONFIABLES`, los tres límites de intento y la advertencia de que con `LocMemCache` cada proceso/worker cuenta intentos por separado.

### Pruebas
5. **`villa_chef_api/stats/tests.py` línea 75**:
   - Se corrigió la expectativa de `money_earned` de `8000` a `7900` sin modificar la lógica del servidor.
6. **Pruebas nuevas en `villa_chef_api/panel/tests.py`**:
   - `cache.clear()` se mantiene en `setUp`.
   - Agregadas: `test_xff_falso_cambiando_no_evita_bloqueo`, `test_limite_por_usuario_desde_ips_distintas`, `test_limite_por_ip_sola_y_limpieza_al_entrar`, `test_no_administrador_recibe_401_en_formulario`, `test_panel_proxies_confiables_1_toma_ultimo_valor`, y aserciones adicionales en `test_panel_datos_busqueda_orden_invalido_y_sin_correos`.

### Aspecto en computador (1360 px)
7. **Eliminación de `Últ. act.` y ancho a 1360 px (`resumen.html`, `panel.js`, `panel.css`, `panel/views.py`)**:
   - Se quitó la columna `Últ. act.` de la tabla y se agregó `last_activity_full` (`dd/mm/YYYY HH:MM:SS`) en el atributo `title` de la insignia `Estado`.
   - Se ajustó `.container` (`max-width: 1320px`) y el espaciado compacto de `.players-table` para que las 14 columnas quepan en 1360 px sin desplazamiento horizontal.
8. **Encabezados agrupados de dos filas (`resumen.html`, `panel/views.py`, `panel.css`)**:
   - Reemplazadas `VS G/P/E` y `CPU G/P/E` por los grupos `Contra personas` y `Contra la máquina`, cada uno con subcolumnas ordenables `Ganadas`, `Perdidas` y `Empates`.
9. **Código `Chef-XXXX` bajo el alias (`panel/views.py`, `resumen.html`, `panel.js`, `jugador.html`)**:
   - Se muestra `Chef-XXXX` en texto pequeño (`.chef-id-sub`) debajo del alias tanto en la tabla, en las fichas móviles y en la ficha individual del jugador.
10. **Orden de secciones y `<details>` cerrado (`resumen.html`, `panel.css`)**:
    - La sección `Jugadores` quedó antes de `Detalle diario`, y `Detalle diario` quedó dentro de un `<details class="daily-details">` cerrado con título `Ver detalle por día`.
11. **Tarjetas parejas y texto de `Partidas VS` (`resumen.html`, `jugador.html`, `panel.js`, `panel.css`)**:
    - En resumen (9 tarjetas), grilla `3×3` en escritorio (`cards-grid--3`); en ficha de jugador (8 tarjetas), `4×2` (`cards-grid--4`).
    - La tarjeta `Partidas VS` ahora muestra `Con ganador: X · Empates: Y` tanto en HTML como en refresco JS.
12. **Escalas y `<title>` nativos en gráficos SVG (`panel/views.py`, `resumen.html`, `panel.js`, `panel.css`)**:
    - Agregado `formato_pesos_corto` (`$ 7,2 M`, `$ 350 mil`), líneas guía suaves horizontales con etiquetas a la izquierda y `<title>` en cada barra y punto, regenerados en cada refresco automático.
13. **Nombres de modo y hora en ficha del jugador (`panel/views.py`)**:
    - Mapeo `MODOS_PARTIDA`: `completo` → `Duelo completo`, `conecta3` → `Solo conecta 3`, `pelea` → `Pura pelea` (desconocidos se muestran tal cual).
    - Fecha de cada partida incluye la hora (`dd/mm HH:MM`).
14. **Favicon SVG (`panel/static/panel/favicon.svg`, `base.html`)**:
    - Creado favicon vectorial propio y enlazado en `<head>` de `base.html`.

### Aspecto en teléfono (400 px)
15. **Tarjetas de a dos por fila (`panel.css`)**:
    - En `<= 600px`, `.cards-grid` usa 2 columnas (`repeat(2, minmax(0, 1fr))`), `.kpi-card.wide` ocupa 2 columnas y `.kpi-value` usa `clamp(...)` y `overflow-wrap: anywhere` para evitar cortes.
16. **Gráficos completos sin recorte en 400 px (`panel.css`, `panel/views.py`, `resumen.html`, `panel.js`)**:
    - Eliminado `min-width: 440px` en `.svg-wrap svg` para que escalen al ancho disponible; el eje X muestra fecha cada 3 días (más el último día) para evitar solapamientos.
17. **Tabla de jugadores en fichas móviles con `Ordenar por` (`resumen.html`, `panel.js`, `panel.css`)**:
    - En `<= 760px` se oculta la tabla y se muestran fichas (`.players-cards`) con alias, `Chef-XXXX`, estado, nivel/día, tiempo, ganada, gastada, actual y ambos marcadores, además de un selector `Ordenar por` + dirección conectado al formulario sin JS en línea ni `innerHTML`.
18. **Usuario y `Salir` en la línea del título (`panel.css`)**:
    - En `<= 600px`, `.brand-group` usa `display: contents` para mantener `.brand` y `.logout-form` en la primera línea y bajar `.live-pill` a la siguiente.

---

## Verificación
- **Pruebas Django (`python manage.py test`)**: `NOT_RUN` (la ejecución de comandos de consola está prohibida en esta sesión).
