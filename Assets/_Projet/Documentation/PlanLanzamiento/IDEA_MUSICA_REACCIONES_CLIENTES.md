# Idea futura: la música influye en los clientes

**Fecha:** 2026-12-16
**Origen:** decisión del dueño.
**Estado:** idea documentada, no implementada.

## Decisión sobre Spotify y YouTube Music

- El código y los íconos de Spotify y YouTube Music **no se borran**. Quedan **comentados o desactivados**, por si se retoman más adelante como botones dentro del juego.
- Mientras tanto rige R29 de AGENTS.md: la única interfaz de música visible es **Radio Elqui**.
- No se pide al jugador ninguna contraseña, token ni credencial.

**Archivos involucrados:**
- `Scripts/Phone/SpotifyRemoteBridge.cs`
- `Scripts/Phone/UnifiedMusicHub.cs`
- `Scripts/UI/Music/InGameMusicJukeboxUI.cs`
- `Scripts/UI/PhoneUIController.cs`
- `Scripts/Core/Editor/RestaurantSceneSetupEditor.cs` (agregaba `SpotifyRemoteBridge` a la escena)
- `Art/UI/Phone/icon_spotify.png` e `icon_youtube.png`

## La idea de juego

Para cada canción que suena se toman **el título y el artista** desde los metadatos que ya maneja Radio Elqui (Audius, ccMixter, Openverse o archivos locales). Con eso se **identifica el tipo de música**: cueca, folclor andino, cumbia, rock, pop, jazz, clásica, electrónica, etc.

Ese tipo de música cambia el comportamiento de los clientes según sus gustos:

| Efecto | Ejemplo |
|---|---|
| **Propinas** | Un cliente folclórico deja más propina si suena cueca o música andina. |
| **Paciencia o tiempo de espera** | Con música que le gusta, el cliente espera más antes de irse; con música que le molesta, espera menos. |
| **Reacciones visibles** | Burbuja con nota musical, corazón o ceño fruncido; algunos clientes bailan o mueven la cabeza. |
| **Reputación** | Que la música acompañe la hora (tranquila al almuerzo, animada en la noche) suma reputación. |

## Diseño técnico sugerido (para cuando se implemente)

1. **`MusicGenreClassifier`:** recibe el título, el artista y las etiquetas de la fuente (Audius trae género; ccMixter y Openverse traen tags) y devuelve un `MusicGenre`.
   - Primero usa las etiquetas de la fuente y después palabras clave en el título y el artista.
   - Si no logra clasificar, devuelve `Unknown`, que no tiene efecto.
2. **Gustos del cliente:** `CustomerSO.musicLikes` y `musicDislikes`, de tipo `MusicGenre[]`.
3. **Aplicación del efecto:** `CustomerController` lee el género actual desde un evento `GameEvents.OnTrackChanged(trackInfo, genre)` y aplica modificadores acotados:
   - propina entre −10 % y +20 %;
   - paciencia entre −15 % y +25 %.
4. **Persistencia:** sigue la regla R29.3, en `RadioElqui/musica_usuario.json`. No se toca `SaveData`.
5. **Pruebas:**
   - el clasificador con títulos de ejemplo;
   - los modificadores acotados;
   - el género `Unknown` no tiene efecto.
