# Auditoría del teléfono e interfaces: versión 1

**Fecha:** 2026-12-15
**Autor:** Claude (Dirección)
**Alcance:** lanzador, aplicaciones, íconos, cobertura de sistemas y estilo visual.
**Método:** lectura de `PhoneUIController*.cs` (unas 5.700 líneas), revisión de `Art/UI/Phone` con una lámina de contacto y cruce de cada app con los sistemas del juego.

## 1. Inventario actual (13 apps)

| Fila | Apps |
|---|---|
| 1 | Tienda · Paquetes · Radio Elqui |
| 2 | Chat · Mensajes · Mi perfil · Carta |
| 3 | Recetario · Misiones |
| 4 | Mapa · Multijugador · Milagros |
| Banner | 3 platos destacados de la carta |

La paleta es crema, esmeralda, ámbar y dorado, con tarjetas blancas: un estilo coherente y cálido. La estructura ya existe; lo que falla es la consistencia y la cobertura.

## 2. Hallazgos visuales

| # | Severidad | Hallazgo |
|---|---|---|
| V1 | Alta | `icon_app_chat` y `icon_app_messages` traen el contador rojo **dibujado en el PNG** ("3" y "1"). Siempre muestran notificaciones falsas, aunque no haya nada nuevo. El contador debe ser dinámico; el código ya lo soporta en `CreateAppTile(..., badge)`. |
| V2 | Alta | Los estilos de los íconos no coinciden. Chat, perfil, tienda y paquetes usan una baldosa crema con relieve; Misiones, una placa naranja con degradado; Música, una nota roja genérica de estilo app comercial; Mensajes, más pequeño y sin baldosa. |
| V3 | Alta | **Cinco apps sin ícono propio**: Mapa usa un marcador urbano de respaldo, Multijugador reutiliza el ícono de Chat, y Carta, Recetario y Milagros usan recursos de respaldo. |
| V4 | Media | Radio Elqui usa una nota musical genérica, aunque existe `icon_retro_radio` (más coherente con R29, pero pequeño y plano). Hace falta un ícono de radio con el estándar premium. |
| V5 | Media (R29) | `icon_spotify.png` e `icon_youtube.png` siguen en `Art/UI/Phone`, y `SpotifyRemoteBridge` se agrega en el setup de escena y en 2 tests. El jugador no los ve, pero R29 prohíbe reintroducir esas integraciones. Propuesta: desactivar el componente en el setup y archivar los íconos, con autorización del dueño (regla 5). |
| V6 | Baja | Los avatares de comerciantes y del chef tienen buena calidad. Se mantienen. |

## 3. Cobertura funcional: qué falta en el teléfono

| Sistema del juego | ¿En el teléfono? | Propuesta |
|---|---|---|
| Encargos diarios (L3-01, nuevo) | **No.** La app Misiones filtra por Todas / En curso / Hechas / Historias. | Pestaña **"Diarias"** con racha, bono y reinicio. |
| Misiones de Historia (L2-05) | Mezcladas. La pestaña "Historias" muestra los arcos de comerciantes, no la columna de Historia. | Dividir en **Historia** (columna) y **Comerciantes** (arcos). |
| Resumen del día (L3-03) | Solo aparece al cerrar. | App **"Mi día"**: estadísticas de hoy y de los últimos 7 días (`DayStatsTracker`). |
| Personal y ayudante | No. `StaffMenuUI` existe fuera del teléfono. | App **"Personal"**: ayudante actual, estado y acceso a `StaffMenuUI`. |
| Álbum y cuaderno (`AlbumService`, `NotebookService`) | **Huérfanos.** `AlbumUI` existe, pero nadie lo abre. | App **"Álbum"** que abre `AlbumUI`, con postales y notas. |
| Relación con comerciantes (L3-04) | Parcial, en `VendorUI`. | En Chat o en "Contactos": nivel de relación y descuento de cada comerciante. |
| Clima, estación y eventos (`SeasonsAndEvents`) | No. | Widget en la pantalla de inicio con la hora, la fase del día, la estación y el evento activo. Reemplaza el banner estático. |
| Ajustes | No. Solo existe `PauseMenuUI`. | App **"Ajustes"**: volumen de música y efectos, tamaño de texto (R28) y controles táctiles. |
| Economía | No. | En "Mi día": ingresos, gastos y saldo. |

## 4. Rediseño propuesto del lanzador

- **Grilla 4×4 fija** con 16 apps y baldosas uniformes: Tienda, Paquetes, Radio Elqui, Mapa / Misiones, Mi día, Carta, Recetario / Chat, Mensajes, Personal, Álbum / Milagros, Mi perfil, Multijugador, Ajustes.
- **Barra de estado superior** con hora del juego, fase del día (ícono sol, atardecer o luna), oro y estrellas.
- **Widget principal** en lugar del banner: "Próximo objetivo" (el mismo del tracker L2-07) y el clima de Vicuña.
- **Contadores dinámicos** en todas las apps con novedades: misiones para cobrar, paquetes listos, mensajes nuevos y encargos diarios pendientes.
- **Íconos nuevos** al estándar premium (regla 6): misma baldosa crema con bisel, luz desde arriba a la izquierda, 4 a 6 tonos por material y sin contador dibujado.

## 5. Tarjetas que nacen de esta auditoría

| Tarjeta | Responsable | Contenido |
|---|---|---|
| `VDC-PH-01` | Codex (arte) | Familia completa de 16 íconos candidatos en `Candidatos/PhoneIcons_V2/`, sin contadores dibujados. Incluye Radio Elqui, Mapa, Multijugador, Carta, Recetario, Milagros, Mi día, Personal, Álbum y Ajustes. El dueño aprueba antes de integrar. |
| `VDC-PH-02` | Antigravity o Codex (código) | Misiones: pestañas Historia / Comerciantes / Diarias / Hechas, con racha y bono en Diarias. |
| `VDC-PH-03` | Antigravity o Codex (código) | Lanzador 4×4, barra de estado y widget "Próximo objetivo + clima"; contadores dinámicos. |
| `VDC-PH-04` | Código | Apps nuevas: Mi día (`DayStatsTracker`, historial de 7 días en memoria o PlayerPrefs, nunca en `SaveData` sin reserva), Personal (abre `StaffMenuUI`), Álbum (abre `AlbumUI`) y Ajustes (volumen y tamaño de texto en PlayerPrefs). |
| `VDC-PH-05` | Claude + dueño | R29: desactivar `SpotifyRemoteBridge` en el setup y archivar los íconos de Spotify y YouTube, con autorización. |
| `VDC-PH-06` | Claude | Capturas del teléfono antes y después, en 16:9 y 20:9, para el dueño. |
