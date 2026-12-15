# MANIFIESTO DE AUDIO, LICENCIAS Y COBERTURA DE EFECTOS (1 BGM + 11 SFX)
## Villa del Chef 1.0 — Módulo de Certificación de Audio (VDC-AUDIO-001)

**Fecha**: 2026-11-05  
**Autoridad de Certificación**: Dirección Técnica y QA (Antigravity / VIC-AUDIT)  
**Estado Backlog**: ACEPTADA_TECNICA (`VDC-AUDIO-001`)  
**Licenciamiento Global**: Royalty-Free, CC0 / Procedural Sound Design para Villa del Chef (100% Offline Comercial y Standalone).

---

## 1. Inventario y Especificaciones Técnicas de Assets de Audio

Todos los archivos de audio oficiales se encuentran en `Assets/_Projet/Audio/` y replicados en `Assets/_Projet/Resources/SFX/` para auto-resolución dinámica sin referencias rotas:

| Archivo | Tipo | Tamaño (Bytes) | Formato / Canales | Duración / Loop | Uso / Evento Asociado |
|---|---|---|---|---|---|
| `Music/cozy_restaurant_bgm.wav` | BGM | 1.058.444 | PCM 44.1 kHz, 16-bit, Mono/Stereo | 24.0 s, `Loop = true` | Banda sonora ambiental de la casona y comedor. Controlada por `AudioManager.musicSource`. |
| `SFX/button_click.wav` | SFX | 5.336 | PCM 44.1 kHz, 16-bit | 0.06 s, One-Shot | Clics en botones de interfaz UI y dock del HUD (`PlayButtonClick()`, `OnBuildModeToggled`). |
| `SFX/coin_clink.wav` | SFX | 30.914 | PCM 44.1 kHz, 16-bit | 0.35 s, One-Shot | Cobro de pedidos pagados, propinas y ventas de mercado (`PlayCoin()`, `OnCoinsChanged`). |
| `SFX/cooking_sizzle.wav` | SFX | 176.444 | PCM 44.1 kHz, 16-bit | 2.00 s, One-Shot | Siseo de cocción estándar en hornallas a gas, sartenes y mesones (`PlayCooking()`, `OnCookingStarted`). |
| `SFX/crop_harvest.wav` | SFX | 24.740 | PCM 44.1 kHz, 16-bit | 0.28 s, One-Shot | Cosecha de hortalizas, papas y hierbas en las parcelas del huerto (`PlayHarvest()`, `OnCropHarvested`). |
| `SFX/dish_ready.wav` | SFX | 70.604 | PCM 44.1 kHz, 16-bit | 0.80 s, One-Shot | Campanilla de plato terminado y listo para servir (`PlayDishReady()`, `OnDishReady`). |
| `SFX/door_close.wav` | SFX | 30.912 | PCM 44.1 kHz, 16-bit | 0.35 s, One-Shot | Cierre de puerta vaivén y accesos comerciales (`DoorController.CloseDoor()`, `PlayDoorClose()`). |
| `SFX/door_open.wav` | SFX | 39.734 | PCM 44.1 kHz, 16-bit | 0.45 s, One-Shot | Apertura de puertas al paso de comensales o el chef (`DoorController.OpenDoor()`, `PlayDoorOpen()`). |
| `SFX/level_up.wav` | SFX | 97.064 | PCM 44.1 kHz, 16-bit | 1.10 s, One-Shot | Fanfarria de ascenso de nivel de reputación o maestría culinaria (`PlayLevelUp()`, `OnLevelUp`). |
| `SFX/microwave_hum.wav` | SFX | 176.444 | PCM 44.1 kHz, 16-bit | 2.00 s, One-Shot | Zumbido característico de microondas gourmet en `station_microondas` (`PlayMicrowave()`). |
| `SFX/oven_flame.wav` | SFX | 220.544 | PCM 44.1 kHz, 16-bit | 2.50 s, One-Shot | Resplandor y calor de leña de hornos industriales y a la piedra en `station_horno` (`PlayOven()`). |
| `SFX/touch_pop.wav` | SFX | 7.100 | PCM 44.1 kHz, 16-bit | 0.08 s, One-Shot | Respuesta táctil ligera con micro-variación de tono al tocar objetos del entorno (`WorldObjectJuice`). |

---

## 2. Arquitectura de Control y Resiliencia en Dispositivo

1. **Auto-Resolución Dinámica**: `AudioManager.AutoResolveClips()` carga automáticamente cualquier clip faltante desde `Resources/SFX/`, garantizando que escenas cargadas dinámicamente o clones de desarrollo nunca fallen por referencias nulas.
2. **Diferenciación Sonora por Estación de Cocina**: Al activarse `GameEvents.OnCookingStarted`, `AudioManager.PlayCookingForStation(station)` despacha de forma inteligente:
   - `ovenFlameSFX` si la estación contiene "horno".
   - `microwaveHumSFX` si la estación contiene "microondas".
   - `cookingSFX` para estaciones convencionales (sartén, cocina a gas, parrilla).
3. **Pausa y Reanudación Limpia**: Soporte explícito para `PauseMusic()` y `ResumeMusic()` coordinados con `PauseMenuUI` y la aplicación de radio del smartphone.
4. **Resiliencia de Hardware**: Inmune a fallos en entornos sin tarjeta de sonido activa (batchmode, headless testing o dispositivos con permisos de audio silenciados).
5. **Persistencia de Volúmenes**: Sincronización bidireccional inmediata con `SaveData.musicVolume` y `SaveData.sfxVolume`.
