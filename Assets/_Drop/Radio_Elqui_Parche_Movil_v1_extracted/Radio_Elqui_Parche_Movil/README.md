# Radio Elqui: corrección de interfaz móvil y búsqueda Audius

Este parche responde a la captura donde los botones son casi blancos, el campo de búsqueda apenas se distingue y la consulta `kid vodoo` muestra una canción aparentemente ajena al artista.

## Qué cambia

- **Navegación:** las cuatro pestañas se presentan en dos filas de dos botones grandes.
- **Búsqueda:** se muestra de forma destacada antes que el reproductor; tiene un campo amplio y un botón oscuro `BUSCAR EN AUDIUS`.
- **Contraste:** los botones usan un color sólido oscuro con texto blanco (sin el sprite de píldora, que podía aclarar demasiado el fondo).
- **Listas:** cada resultado usa dos líneas legibles (título y artista) y otra para acciones, con desplazamiento interno.
- **Buscador Audius:** filtra resultados por relación con título, artista o género; también tolera pequeñas diferencias ortográficas en el nombre del artista. No presenta canciones ajenas como coincidencias. Muestra si la API respondió y si no hay coincidencias.
- **Respeto a licencias:** solo presenta pistas marcadas `is_streamable=true`; no busca ni descarga música de Spotify/YouTube.
- **Sin cambios:** cola, playlists, historial, importador, reproductor, audio ambiental, progreso y otros módulos del juego.

## Instalación segura

1. Cierra Unity y haz un respaldo del proyecto.
2. Extrae este ZIP en una carpeta cualquiera, **fuera de** `Assets/`.
3. Abre PowerShell en Windows y ejecuta primero la validación:

   ```powershell
   py "C:\Ruta\Radio_Elqui_Parche_Movil\Tools\aplicar_parche_movil.py" "D:\escritorio\My project" --dry-run
   ```

4. Si indica `OK`, aplica el parche:

   ```powershell
   py "C:\Ruta\Radio_Elqui_Parche_Movil\Tools\aplicar_parche_movil.py" "D:\escritorio\My project"
   ```

5. Abre Unity y revisa la Console: **no debe haber errores rojos**. Abre el teléfono en la escena del restaurante y busca `rock`, después `Kidd Voodoo` y `kid vodoo`.
6. Verifica la interfaz en **320×640, 360×800 y 1080×1920**, además de un Android real si es posible.

**El script no toca GitHub y no hace commits.** Genera respaldo de ambos archivos en `RadioElqui_Backups/MobileUI_<fecha>/`, fuera de `Assets`.

## Archivos intervenidos

- `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs`
- `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs`

El script está preparado para el estado revisado del repositorio el 25-10-2026. Si otro agente ha editado alguno de los métodos de Radio Elqui V2, el instalador **rechazará el parche antes de sobrescribir nada**.

## Limitaciones (importantes)

- **No garantiza la existencia de Kidd Voodoo en Audius.** Esta plataforma es un catálogo independiente; no es Spotify.
- **No confirma reproducción real.** Requiere comprobar que el `AudioSource` entrega audio y que el archivo de streaming es compatible con Unity.
- Se filtra por coincidencia, pero `is_streamable=true` **no equivale por sí solo a una licencia comercial de sincronización** para publicar videojuegos. Verificar las condiciones específicas del proveedor y las pistas.
- La corrección aún requiere prueba de compilación y validación visual en Unity y APK. Este paquete se verificó a nivel de estructura del parche, no en un motor Unity instalado aquí.

## Diagnóstico rápido

- **«Audius conectado, ninguna coincide»**: red y API respondieron, pero no encontraron la canción/artista; prueba otro nombre o verifica catálogo.
- **«No se pudo conectar con Audius (HTTP 401/403/429)»**: autorización, permisos o límite de consultas; revisar configuración de la API.
- **Resultados aparecen pero no suenan**: diagnosticar el `/tracks/{id}/stream`, decodificación MP3, AudioSource y Console por separado.

Pruebas recomendadas: `Docs/PRUEBAS.md`.
