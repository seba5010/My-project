# Radio Elqui V5 — tres fuentes, una búsqueda

Parche para **Villa del Chef** (`seba5010/My-project`), preparado contra el código de Radio Elqui V2 y la interfaz móvil de octubre de 2026. **No se ha instalado en GitHub ni compilado en Unity.**

## Funciones incluidas

- **Una sola búsqueda:** Audius + ccMixter (solo Creative Commons BY) + Openverse (solo CC0/CC BY), consultas en paralelo y resultados progresivos.
- **Un solo resultado por combinación normalizada de título y artista:** prioridad Audius → ccMixter → Openverse; no mezcla audio entre servicios ni acepta pistas irrelevantes.
- **Solo audio elegible:** `is_streamable` en Audius; archivos HTTPS MP3/OGG/WAV con metadatos de licencia permitida en ccMixter/Openverse. Se usa la URL de la propia fuente; nunca se convierte una ficha sin audio en pista reproducible.
- **Si falla una canción:** se oculta de resultados cinco minutos, se intenta continuar la cola sin repetir en bucle esa pista, y se conserva en playlists, cola e historial.
- **Si falla una API:** pausa nuevas consultas a ese proveedor durante al menos 2 minutos (5 minutos en 429), con retroceso exponencial si persiste el error; las otras APIs siguen funcionando. Cuando vence el tiempo, se reconsulta automáticamente **solo si el teléfono está abierto en Radio Elqui** y hay una consulta activa, o mediante el botón Actualizar.
- **Sin duplicar reproductores:** las pistas aprobadas de ccMixter/Openverse usan `CustomRadioManager` y la cola original `UnifiedMusicHub`.
- **Atribución:** se guardan nombre, artista, fuente, tipo de licencia, URL de licencia, atribución y enlace a la fuente; la interfaz presenta código de licencia y botón de créditos.
- **Compatibilidad prevista con la barra de progreso V4**: no reemplaza sus componentes. Se debe probar seek real en audio comprimido y Android.

### Importante sobre licencias

Que Openverse o ccMixter etiqueten un archivo como CC BY/CC0 **no certifica** que quien lo publicó posea todos los derechos, especialmente remixes. Revisar derechos de cada obra antes de distribución comercial. No se ofrece música comercial protegida desde Spotify, SoundCloud ni YouTube.

## Instalación local, Windows 10 / PowerShell

1. Cierra Unity y extrae este ZIP **fuera de `Assets`**.
2. Antes de modificar, ejecutar:

```powershell
py "C:\Ruta\RadioElqui_V5_Unificada\Tools\aplicar_radio_elqui_v5.py" "D:\escritorio\My project" --dry-run
```

3. Solo si dice `OK DRY-RUN`, realizar integración real:

```powershell
py "C:\Ruta\RadioElqui_V5_Unificada\Tools\aplicar_radio_elqui_v5.py" "D:\escritorio\My project"
```

4. Se crea backup **fuera de Assets**, en `RadioElqui_Backups/V5_YYYYMMDD_HHMMSS/`. El script modifica:

   - `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs`
   - `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs`
   - `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs`
   - `AGENTS.md` (solo la regla canónica de proveedores musicales, si está presente).

   Añade `RadioElquiFederatedProviders.cs` y `RadioElquiFederatedTests.cs`.

5. Reabrir Unity, compilar y lanzar pruebas en `Window > General > Test Runner > EditMode` filtrando `RadioElquiFederatedTests`.
6. Probar audius, ccMixter y Openverse separadamente con términos como `rock`, `jazz`, `hip hop`, pistas con CC BY, y al menos un resultado reproducible de cada API.
7. Probar desaparición temporal: forzar 429 en cada proveedor mediante proxy/mocks de red de pruebas y provocar un fallo de canción. Verificar que **no desaparezcan de playlists** ni se pierdan al reiniciar.

## Resultados verificados en este paquete

- ✅ Python `py_compile` del instalador.
- ✅ `--dry-run` y aplicación a fixture sintético construido con Hub/UI de Radio Elqui V2.
- ✅ Copia, backup, imposibilidad de instalación doble.
- ✅ Pruebas estructurales de los filtros y del circuito de errores.
- ⏳ Las **5 pruebas NUnit EditMode del paquete** están escritas pero NO se han ejecutado en Unity.
- ⏳ No se pudieron consultar los tres endpoints desde el contenedor (DNS restringido).
- ⏳ No se ha validado reproducción de audio ni compilación C# en Unity Editor, Windows o Android.

## Limitaciones conocidas

- Las APIs pueden cambiar su formato JSON, límites o autorización; ante respuesta distinta se muestra no disponible y el jugador podrá volver a intentar, no se inventan canciones.
- Openverse es un índice; algunos enlaces de origen tienen caducidad o redirecciones que Unity puede no decodificar. Se ocultan al fallar hasta reintentar.
- Solo MP3, OGG y WAV reproducibles por `UnityWebRequestMultimedia.GetAudioClip`, no HLS ni FLAC.
- Las listas del jugador no se borran si un proveedor cae, pero una canción temporalmente suspendida se omite durante reproducción de playlists hasta que vuelva a estar habilitada.
- El agregado de CC BY exige atribución accesible; antes del lanzamiento comercial debe existir también pantalla de créditos persistente o equivalente que cubra todas las canciones reproducidas.
- No se ha modificado remotamente GitHub. AGENTS.md prohíbe commits y pushes sin aprobación expresa.

Ver también `Docs/PLAN_PRUEBAS.md` y `Docs/PROMPT_ANTIGRAVITY.md`.
