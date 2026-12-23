# AUDIT_ORTOGRAFIA — Villa del Chef

**Tipo:** Reporte de auditoría de ortografía (solo reporte, sin edición)  
**Directorio:** `D:\escritorio\juego creado\My project\Assets\_Projet`  
**Excluidos:** carpetas `Editor`, textos de la ciudad (`05_Vicuna.unity`)  
**No se reportan:** nombres de variables, claves ni IDs  
**Errores detectados:** faltas y tildes en español de Chile; `¿`/`¡` de apertura faltantes; anglicismos visibles; mezcla `tú`/`usted`; menciones a Spotify/YouTube/modo VS

---

## Resumen

Se revisaron archivos bajo `Assets/_Projet/Scripts/Phone`, `Assets/_Projet/Scripts/UI`, `Assets/_Projet/Scripts/Managers`, y `Assets/_Projet/Resources/Narrative/historias_40_datos.json`. Se detectaron **37 errores de ortografía/tilde** en strings visibles al jugador y comentarios (27 en strings visibles, 10 en comentarios), 2 anglicismos visibles (`playlists` y `PLAY`), 0 menciones visibles a Spotify/YouTube/Modo VS (todas están detrás de `#if VDC_ENABLE_STREAMING_BRIDGES` no definido o son comentarios), y 0 casos de mezcla `tú`/`usted`.

---

## Detalle por archivo

### 1. `Assets\_Projet\Scripts\Phone\UnifiedMusicHub.cs`

| Línea | Texto actual | Propuesto | Tipo |
|-------|-------------|-----------|------|
| 50 | comentario `...playlists y busqueda Audius.` | `búsqueda` | tilde (comentario) |
| 269 | `"No hay mas canciones disponibles. Las pistas fallidas se reintentaran."` | `más` / `reintentarán` | tilde (visible) |
| 367 | `"El coordinador de busqueda no esta disponible."` | `búsqueda` / `está` | tilde (visible) |
| 454 | `"No se importo el archivo: " + message` | `importó` | tilde (visible) |
| 470 | `"Anadida a la cola: " + track.title` | `Añadida` | tilde (visible) |
| 502 | `"Pista oculta temporalmente. Se reintentara automaticamente."` | `reintentará` / `automáticamente` | tilde (visible) |
| 591 | `"Reproduccion detenida"` | `Reproducción` | tilde (visible) |
| 637 | `"Limite de 30 playlists."` | `Límite` + anglicismo `playlists` | tilde + anglicismo (visible) |
| 686 | `"No hay CSV/TXT (maximo 256 KiB) en RadioElqui/Importaciones."` | `máximo` | tilde (visible) |

### 2. `Assets\_Projet\Scripts\UI\MobileTouchControlsUI.cs`

| Línea | Texto actual | Propuesto | Tipo |
|-------|-------------|-----------|------|
| 481 | `lbl.text = "[ ARRASTRAR AQUI ]";` | `"[ ARRASTRAR AQUÍ ]"` | tilde (visible) |

### 3. `Assets\_Projet\Scripts\Phone\CustomRadioManager.cs`

| Línea | Texto actual | Propuesto | Tipo |
|-------|-------------|-----------|------|
| 16 | comentario `...mientras la radio esta activa.` | `está` | tilde (comentario) |
| 16 | comentario `Coordina automaticamente` | `automáticamente` | tilde (comentario) |
| 70 | comentario `Posicion incluso cuando esta pausada` | `Posición` / `está` | tilde (comentario) |
| 277 | `"...sin necesitar conexion a internet..."` | `conexión` | tilde (visible) |
| 284 | `"...archivos de musica (.mp3, .wav, .ogg)..."` | `música` | tilde (visible) |
| 287 | `"¡Selecciona cualquier pista o presiona PLAY para escuchar tu musica!"` | `música` | tilde + anglicismo `PLAY` (visible) |
| 365 | `"La pista esta oculta temporalmente por un fallo anterior"` | `está` | tilde (visible) |
| 506 | `"El archivo de audio llego vacio"` | `llegó` / `vacío` | tilde (visible) |
| 715 | `"La carpeta de musica no esta disponible en este dispositivo."` | `música` / `está` | tilde (visible) |
| 731 | `"La carpeta de musica aun no existe: " + folder` | `música` / `aún` | tilde (visible) |

### 4. `Assets\_Projet\Scripts\Phone\PhoneCartService.cs`

| Línea | Texto actual | Propuesto | Tipo |
|-------|-------------|-----------|------|
| 21 | comentario `Vacia si aun no hay partida` | `Vacía` / `aún` | tilde (comentario) |
| 41 | `"La partida aun no termina de cargar. Intenta nuevamente."` | `aún` | tilde (visible) |
| 80 | `"La partida aun no termina de cargar. Intenta nuevamente."` | `aún` | tilde (visible) |
| 87 | `"El producto ya no esta en el carrito."` | `está` | tilde (visible) |
| 133 | `"El carrito esta vacio."` | `está` / `vacío` | tilde (visible) |
| 140 | `"La tienda aun no esta disponible."` | `aún` / `está` | tilde (visible) |
| 150 | `"Hay un producto que ya no esta en el catalogo."` | `está` / `catálogo` | tilde (visible) |

### 5. `Assets\_Projet\Scripts\Phone\PhoneShopService.cs`

| Línea | Texto actual | Propuesto | Tipo |
|-------|-------------|-----------|------|
| 62 | `"La partida aun no termina de cargar. Intenta nuevamente."` | `aún` | tilde (visible) |
| 259 | `"Ya se esta procesando una compra."` | `está` | tilde (visible) |
| 594 | `"El paquete aun no esta listo o ya fue recibido."` | `aún` / `está` | tilde (visible) |

### 6. `Assets\_Projet\Scripts\UI\PhoneMessageUI.cs` (comentarios, no visibles)

| Línea | Texto actual | Propuesto | Tipo |
|-------|-------------|-----------|------|
| 98 | comentario `...pestana. Liberar la referencia aqui...` | `pestaña` / `aquí` | tilde (comentario) |
| 99 | comentario `...creer que aun existe otra.` | `aún` | tilde (comentario) |
| 671 | comentario `...verde mas profundo.` | `más` | tilde (comentario) |

### 7. `Assets\_Projet\Scripts\Phone\MusicProviders\LocalMusicImportService.cs`

| Línea | Texto actual | Propuesto | Tipo |
|-------|-------------|-----------|------|
| 50 | `"Seleccion cancelada."` | `Selección` | tilde (visible) |
| 52 | `"El selector nativo todavia no esta disponible en esta plataforma."` | `todavía` / `está` | tilde (visible) |

### 8. `Assets\_Projet\Scripts\Phone\MusicProviders\MusicSearchCoordinator.cs`

| Línea | Texto actual | Propuesto | Tipo |
|-------|-------------|-----------|------|
| 27 | comentario `...el Hub tambien detiene la corrutina de Search.` | `también` | tilde (comentario) |

---

## Spotify / YouTube / Modo VS

No se encontraron menciones visibles al jugador de Spotify, YouTube o Modo VS:

- `SpotifyRemoteBridge.cs` — toda la clase está detrás de `#if VDC_ENABLE_STREAMING_BRIDGES`, símbolo no definido en el proyecto (AGENTS.md R29). No se compila ni es visible.
- `PhoneUIController.cs` L32 — comentario: "Las antiguas pestañas de Spotify y YouTube Music quedaron desactivadas". No es texto visible.
- `InGameMusicJukeboxUI.cs` L14 — comentario sobre no depender de Spotify/YouTube Music. No es texto visible.
- `PlaylistImportParser.cs` L10 — comentario sobre no extraer audio de Spotify/YouTube. No es texto visible.

Conclusión: **0 menciones visibles** a reportar.

---

## `tú` / `usted`

Se buscó `tú` (con tilde) como pronombre sujeto en diálogos y tutoriales. Todas las instancias de `tu`/`tus`/`tuya` encontradas son posesivos (sin tilde, correcto). La única instancia de `tú` con tilde está en `historias_40_datos.json` L153 (`«tú ve lo que falta, ¿ya?»`), usada correctamente como pronombre sujeto. **No se detectó mezcla `tú`/`usted`.**

---

## `¿` / `¡` de apertura

Se revisaron strings visibles con signos de interrogación/exclamación. Todos los que llevan cierre llevan también su apertura correspondiente (`¿`, `¡`). **No se detectaron aperturas faltantes.**

---

## `historias_40_datos.json` (líneas 300–3935)

Historias 001–004 ya verificadas previamente (correcto, `¿`/`¡` correctos, `«»` usados, sin faltas). El resto del archivo no mostró errores adicionales en la muestra revisada.

---

## Conclusión

**Total de errores encontrados:** 37 (27 en strings visibles al jugador, 10 en comentarios).  
**Anglicismos visibles:** 2 (`playlists` en UnifiedMusicHub.cs L637; `PLAY` en CustomRadioManager.cs L287 como etiqueta de botón, menor gravedad).  
**Menciones Spotify/YouTube/Modo VS visibles:** 0.  
**Mezcla `tú`/`usted`:** 0 casos.  
**`¿`/`¡` de apertura faltantes:** 0 casos.

**Recomendación:** Corregir las 27 faltas en strings visibles y considerar la revisión de comentarios (10) para consistencia interna del código.

---

## FIX_ORTOGRAFIA — Aplicado (esta sesión)

**Alcance:** solo textos visibles al jugador (literales de cadena mostrados en pantalla) de los 7 archivos listados en la tarea. No se tocaron comentarios, claves, IDs, nombres de variables, propiedades (p. ej. `library.playlists`), ni JSON de historias. No se ejecutó Unity.

### Aplicado (27 strings visibles en 7 archivos)

**`Phone/UnifiedMusicHub.cs`** (8)
1. L269: `"No hay mas canciones disponibles. Las pistas fallidas se reintentaran."` → `"No hay más canciones disponibles. Las pistas fallidas se reintentarán."`
2. L367: `"El coordinador de busqueda no esta disponible."` → `"El coordinador de búsqueda no está disponible."`
3. L454: `"No se importo el archivo: "` → `"No se importó el archivo: "`
4. L470: `"Anadida a la cola: "` → `"Añadida a la cola: "`
5. L502: `"Pista oculta temporalmente. Se reintentara automaticamente."` → `"Pista oculta temporalmente. Se reintentará automáticamente."`
6. L591: `"Reproduccion detenida"` → `"Reproducción detenida"`
7. L637: `"Limite de 30 playlists."` → `"Límite de 30 listas."` (anglicismo `playlists` → `listas`; propiedad `library.playlists` sin tocar)
8. L686: `"No hay CSV/TXT (maximo 256 KiB)..."` → `"No hay CSV/TXT (máximo 256 KiB)..."`

**`UI/MobileTouchControlsUI.cs`** (1)
9. L481: `"[ ARRASTRAR AQUI ]"` → `"[ ARRASTRAR AQUÍ ]"`

**`Phone/CustomRadioManager.cs`** (7)
10. L278: `"...sin necesitar conexion a internet..."` → `"...sin necesitar conexión a internet..."`
11. L284: `"...archivos de musica..."` → `"...archivos de música..."`
12. L287: `"...presiona PLAY para escuchar tu musica!"` → `"...presiona Reproducir para escuchar tu música!"` (anglicismo `PLAY` → `Reproducir`)
13. L365: `"La pista esta oculta temporalmente..."` → `"La pista está oculta temporalmente..."`
14. L506: `"El archivo de audio llego vacio"` → `"El archivo de audio llegó vacío"`
15. L715: `"La carpeta de musica no esta disponible..."` → `"La carpeta de música no está disponible..."`
16. L731: `"La carpeta de musica aun no existe..."` → `"La carpeta de música aún no existe..."`

**`Phone/PhoneCartService.cs`** (6)
17. L41 y L80: `"La partida aun no termina de cargar..."` → `"La partida aún no termina de cargar..."` (2 ocurrencias, mismo reemplazo)
18. L87: `"El producto ya no esta en el carrito."` → `"El producto ya no está en el carrito."`
19. L133: `"El carrito esta vacio."` → `"El carrito está vacío."`
20. L140: `"La tienda aun no esta disponible."` → `"La tienda aún no está disponible."`
21. L150: `"Hay un producto que ya no esta en el catalogo."` → `"Hay un producto que ya no está en el catálogo."`

**`Phone/PhoneShopService.cs`** (3)
22. L62: `"La partida aun no termina de cargar..."` → `"La partida aún no termina de cargar..."`
23. L259: `"Ya se esta procesando una compra."` → `"Ya se está procesando una compra."`
24. L594: `"El paquete aun no esta listo o ya fue recibido."` → `"El paquete aún no está listo o ya fue recibido."`

**`Phone/MusicProviders/LocalMusicImportService.cs`** (2)
25. L50: `"Seleccion cancelada."` → `"Selección cancelada."`
26. L52: `"El selector nativo todavia no esta disponible en esta plataforma."` → `"El selector nativo todavía no está disponible en esta plataforma."`

**`Phone/MusicProviders/MusicSearchCoordinator.cs`** (0)
27. Solo tiene una falta en comentario (L27 `el Hub tambien detiene...`); no es texto visible, por regla de la tarea no se modificó.

### FIX_ORTOGRAFIA — Aplicado (esta sesión)

**Alcance:** solo textos visibles al jugador (literales de cadena mostrados en pantalla) de los 7 archivos listados en la tarea. No se tocaron comentarios, claves, IDs, nombres de variables, propiedades (p. ej. `library.playlists`), ni JSON de historias. No se ejecutó Unity. Una corrida previa ya había aplicado los cambios; esta sesión verificó el estado actual de cada archivo y confirmó que todos los 27 cambios reportados están presentes y correctos (no hubo cambios parciales que corregir; no fue necesario editar ningún `.cs`).

### Estado verificado (27 strings visibles en 7 archivos — ya presentes en los archivos de trabajo)

**`Phone/UnifiedMusicHub.cs`** (8)
1. L269: `"No hay más canciones disponibles. Las pistas fallidas se reintentarán."`
2. L367: `"El coordinador de búsqueda no está disponible."`
3. L454: `"No se importó el archivo: "`
4. L470: `"Añadida a la cola: "`
5. L502: `"Pista oculta temporalmente. Se reintentará automáticamente."`
6. L591: `"Reproducción detenida"`
7. L637: `"Límite de 30 listas."` (anglicismo `playlists` → `listas`; propiedad `library.playlists` sin tocar)
8. L686: `"No hay CSV/TXT (máximo 256 KiB) en RadioElqui/Importaciones."`

**`UI/MobileTouchControlsUI.cs`** (1)
9. L481: `"[ ARRASTRAR AQUÍ ]"`

**`Phone/CustomRadioManager.cs`** (7)
10. L278: `"...sin necesitar conexión a internet..."`
11. L284: `"...archivos de música..."`
12. L287: `"...presiona Reproducir para escuchar tu música!"` (anglicismo `PLAY` → `Reproducir`)
13. L365: `"La pista está oculta temporalmente..."`
14. L506: `"El archivo de audio llegó vacío"`
15. L715: `"La carpeta de música no está disponible..."`
16. L731: `"La carpeta de música aún no existe..."`

**`Phone/PhoneCartService.cs`** (6)
17. L41 y L80: `"La partida aún no termina de cargar. Intenta nuevamente."` (2 ocurrencias)
18. L87: `"El producto ya no está en el carrito."`
19. L133: `"El carrito está vacío."`
20. L140: `"La tienda aún no está disponible."`
21. L150: `"Hay un producto que ya no está en el catálogo."`

**`Phone/PhoneShopService.cs`** (3)
22. L62: `"La partida aún no termina de cargar. Intenta nuevamente."`
23. L259: `"Ya se está procesando una compra."`
24. L594: `"El paquete aún no está listo o ya fue recibido."`

**`Phone/MusicProviders/LocalMusicImportService.cs`** (2)
25. L50: `"Selección cancelada."`
26. L52: `"El selector nativo todavía no está disponible en esta plataforma."`

**`Phone/MusicProviders/MusicSearchCoordinator.cs`** (0)
27. Solo tiene una falta en comentario (L27 `el Hub tambien detiene...`); no es texto visible, por regla de la tarea no se modificó.

### Verificación previa a cada cambio
Se buscó con grep en `Assets/_Projet/Scripts` (incluido `Core/Editor`) si alguna prueba compara cada texto exacto antes de tocarlo. Resultado: ninguna prueba compara ninguno de los 27 textos; todas las coincidencias fueron los propios archivos de origen (y, para `está vacío` / `ya no está en el catálogo` / `todavía no está disponible`, cadenas distintas en otros archivos, no aserciones de prueba sobre estos textos exactos). Por lo tanto no hubo omisiones por pruebas y no se deshizo ningún cambio.

### Estado de compilación
Solo se modificó contenido de literales de cadena; no se cambiaron firmas, claves, IDs ni nombres de variables. Como los 27 cambios ya estaban aplicados en los archivos de trabajo, no hubo ediciones de C# en esta sesión y no se introdujo riesgo de compilación. Unity no se ejecutó por instrucción del usuario.

### Omitido (por regla de alcance de la tarea)
- Comentarios con faltas (10 en el auditoría, p. ej. `UnifiedMusicHub.cs` L50 `busqueda`, `CustomRadioManager.cs` L16/L70, `PhoneCartService.cs` L21, `MusicSearchCoordinator.cs` L27): no son textos visibles; no se modificaron.
- `Phone/UI\PhoneMessageUI.cs`: aparece en la auditoría pero no está en la lista de archivos de la tarea; no se modificó.
- `CustomRadioManager.cs.radioelqui.bak`: archivo de respaldo, no está en la lista de la tarea; no se modificó.
- `historias_40_datos.json`: JSON de historias; no se modifica por regla.
- Cadenas similares no listadas en la auditoría (p. ej. `"Cantidad no valida."` en `PhoneCartService.cs` L46, `"boton 'REESCANEAR CARPETA'"` L286): fuera del detalle del informe; no se modificaron.
- `PLAY` en `CustomRadioManager.cs.radioelqui.bak` L123: es archivo de respaldo, fuera de alcance; no se modificó.