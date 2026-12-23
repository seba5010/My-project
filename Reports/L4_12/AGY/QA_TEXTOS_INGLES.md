# QA_TEXTOS_INGLES — Revisión de textos visibles (inglés residual y ortografía)

- **Fecha**: 2026-12-23
- **Ámbito revisado**: `Assets/_Projet/Scripts/` → `UI`, `Phone`, `Managers`, `Customers`, `Cooking` (menú principal, intro/prólogo, HUD del restaurante y teléfono).
- **Método**: búsqueda de literales de cadena asignados a `.text`, botones, `FloatingTextManager`, avisos, tooltips y mensajes de estado; verificación manual de cada hallazgo contra el código.
- **Sistema de traducción**: no existe (no se encontró ningún sistema de localización/i18n activo). Los textos están escritos directamente en español en el código, así que las correcciones se hicieron sobre el literal español.
- **Unity**: NO se ejecutó Unity (lo corre el usuario después). Solo se editaron archivos `.cs` de texto; no se tocaron escenas, arte, `.meta`, `SaveData`, fórmulas, `SaveManager`, `CustomerManager` ni `RecipeManager`.

---

## 1. Correcciones aplicadas

| Archivo:Línea | Antes | Después | Motivo |
| :--- | :--- | :--- | :--- |
| `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs:212` | `"Reproduciendo musica"` | `"Reproduciendo música"` | Falta tilde; se muestra en la pantalla Radio Elqui del teléfono (`musicHub.Info` → `PhoneUIController.MusicUnified.cs:231`). |
| `Assets/_Projet/Scripts/Phone/MusicProviders/LocalMusicImportService.cs:194` | `"Importar musica personal a Radio Elqui"` | `"Importar música personal a Radio Elqui"` | Falta tilde; es el título del diálogo de archivos del sistema al importar música local. |
| `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:279` | `"Producto no disponible en el catalogo."` | `"Producto no disponible en el catálogo."` | Falta tilde; aviso de compra visible en la tienda del teléfono. |
| `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:290` | `"Cantidad o precio no valido."` | `"Cantidad o precio no válido."` | Falta tilde; aviso de compra visible. |
| `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:346` | `"Fallo el guardado. Se revirtio la compra en memoria; comprueba el archivo de partida."` | `"Falló el guardado. Se revirtió la compra en memoria; comprueba el archivo de partida."` | Faltan tildes en pretéritos; aviso de error visible. |
| `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:635` | `"No se pudo guardar la entrega. Se revirtio en memoria."` | `"No se pudo guardar la entrega. Se revirtió en memoria."` | Falta tilde; aviso de error visible. |
| `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:652` | `"Aun no hay paquetes listos."` | `"Aún no hay paquetes listos."` | `aún` (todavía) lleva tilde; aviso visible en la app Paquetes. |
| `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:710` | `"Fall? el guardado. Se revirti? el env?o expr?s."` | `"Falló el guardado. Se revirtió el envío express."` | Texto corrupto (caracteres acentuados reemplazados por `?`); aviso de error visible. |
| `Assets/_Projet/Scripts/Phone/PhoneCartService.cs:46` | `"Cantidad no valida."` | `"Cantidad no válida."` | Falta tilde; aviso del carrito visible. |
| `Assets/_Projet/Scripts/Phone/PhoneCartService.cs:161` | `"Cantidad no valida en «" + item.ingredientName + "»."` | `"Cantidad no válida en «" + item.ingredientName + "»."` | Falta tilde; aviso del carrito visible. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.Multijugador.cs:18` | `string roleLabel = mgr != null ? mgr.Role.ToString() : "Sin sesión";` | `string roleLabel = mgr != null ? GetMultiplayerRoleLabel(mgr.Role) : "Sin sesión";` | El enum `NetworkRole` se mostraba crudo en inglés (`Host`, `Client`, `None`) en la app Multijugador. Ahora: `Anfitrión`, `Cliente`, `Sin sesión`. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.Multijugador.cs:19` | `string modeLabel = mgr != null ? mgr.ActiveMode.ToString() : "SinglePlayer";` | `string modeLabel = mgr != null ? GetMultiplayerModeLabel(mgr.ActiveMode) : "Individual";` | El enum `MultiplayerGameMode` se mostraba crudo en inglés (`SinglePlayer`, `Coop`, `ChefVsChef`, `RecipeTrading`). Ahora: `Individual`, `Cooperativo`, `Chef VS Chef`, `Intercambio de recetas`. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.Multijugador.cs:125-144` | (no existía) | Helpers `GetMultiplayerRoleLabel(NetworkRole)` y `GetMultiplayerModeLabel(MultiplayerGameMode)` | Mapeo de presentación (solo texto, no altera IDs ni lógica). |
| `Assets/_Projet/Scripts/UI/Multiplayer/CoopSessionHUD.cs:152` | `$"Rol: {mgr.Role} | Esperando sincronización"` | `$"Rol: {(mgr.Role == NetworkRole.Host ? "Anfitrión" : "Cliente")} | Esperando sincronización"` | El enum `NetworkRole` se mostraba en inglés en el HUD cooperativo. |
| `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs:885` | `"⭐ Chef Specials"` | `"⭐ Especiales del Chef"` | Título de sección en inglés dentro de la pestaña Especiales del Libro de Historias (el resto de la app usa "Especial del chef" en español, p. ej. línea 165). |
| `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs:889` | `"Chef Special: Receta Secreta del Abuelo"` | `"Especial del Chef: Receta Secreta del Abuelo"` | Mismo caso: rótulo del ítem especial en inglés mezclado con español. |

---

## 2. Casos dudosos (NO modificados)

| Archivo:Línea | Texto | Por qué no se cambió |
| :--- | :--- | :--- |
| `Assets/_Projet/Scripts/UI/Multiplayer/MultiplayerLobbyUI.cs:239` | `"[ONLINE] LOBBY MULTIJUGADOR LOCAL (P2P)"` | "Online" y "lobby" son anglicismos de uso común en español gamer; no son un error claro. Se deja para decisión del propietario. |
| `Assets/_Projet/Scripts/UI/Multiplayer/MultiplayerLobbyUI.cs:500,858,863` | `"QA Playtest VS: OFF/ON"`, `"[VS] CHEF VS CHEF [QA]/[BLOQ]"` | Rótulos de un interruptor de QA/prueba interno, no texto canónico de jugador. |
| `Assets/_Projet/Scripts/UI/Multiplayer/MultiplayerLobbyUI.cs:759` | `[{host.gameMode}]` | El texto llega ya formateado como enum inglés desde `MultiplayerManager.cs:278` (`ActiveMode.ToString()`), en `Scripts/Network` (fuera de mi ámbito). "Coop" es comprensible, pero se podría mapear a español si el propietario lo desea. |
| `Assets/_Projet/Scripts/UI/PhoneUIController.Multijugador.cs:38` | `"Lobby Multijugador Local (P2P)"` | Anglicismo aceptado; se mantiene por consistencia con el lobby. |
| `Assets/_Projet/Scripts/UI/VendorUI.cs:878,964` | `"Stock: ..."` / `"Stock disponible: ..."` | "Stock" es un préstamo comercial de uso extendido en español; no se considera error claro. |
| `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:319-335` | README `LEEME_COMO_AGREGAR_MUSICA.txt`: `"Telefono -> MUSICA -> RADIO PERSONALIZADA"`, `"Toca el boton"`, `"Ubicacion actual"` | Es un archivo de texto generado en `persistentDataPath`, no UI del juego; además solo se escribe si no existe. Se lista para revisión futura. |
| `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs:341` | `Debug.LogWarning("[CustomRadioManager] Error inicializando directorio de musica: ...")` | Es `Debug.Log`; la tarea prohíbe tocarlos. |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs:307` | `station.stationType.ToString()` (fallback) | Solo se usa si falta `stationData`; los nombres del enum `StationType` ya están en español salvo `None`. Caso límite, no es texto canónico. |

---

## 3. Pendientes fuera de mi ámbito editable (documentados, no modificados)

| Archivo:Línea | Texto | Observación |
| :--- | :--- | :--- |
| `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs:343` | `"Gana $25.000 CLP atendiendo clientes y ampliando tu menu."` | Falta tilde: `menú`. La carpeta `Economy` no está en mi tarea. Es texto de misión visible. |
| `Assets/_Projet/Scripts/ScriptableObjects/MiracleSO.cs:39` | Tooltip `"Multiplicador de velocidad de coccion (1.0 = normal)"` | Falta tilde: `cocción`. Es tooltip de Inspector, no texto de jugador. |
| `Assets/_Projet/Scripts/Core/GameManager.cs:53` | `Debug.Log("... Welcome back! ... Your crops continued growing!")` | `Debug.Log` en inglés; prohibido tocar por la tarea. |
| `Assets/_Projet/Scripts/Managers/RecipeManager.cs:224` | `Debug.Log("[RecipeManager] New recipe unlocked: ...")` | `Debug.Log` en inglés y archivo excluido (otro agente). |
| `Assets/_Projet/Scripts/Save/SaveManager.cs:1289` | `Debug.LogError("[SaveManager] Failed to save game: ...")` | `Debug.Log` en inglés y archivo excluido (otro agente). |
| `Assets/_Projet/Scripts/Core/Editor/CreateCampaignContractAsset.cs:37,74` | `"Do you want to re-initialize it with default chapters (CH01-CH12)?"`, `"OK"` | Diálogo del editor de Unity, no visible para el jugador. |
| `Assets/_Projet/Scripts/Core/Editor/DailyOrdersEditModeTests.cs:180` | `"Aun con bloqueos debe haber 3 encargos elegibles."` | Mensaje de aserción de test (`Aun` → `Aún`); no visible al jugador. |

---

## 4. Verificación

- Cada hallazgo se contrastó en el código antes de cambiarlo; no se aplicaron cambios sobre falsos positivos (p. ej. `Start`, `Open`, `Close`, `Track`, `Info` aparecen muchas veces como nombres internos de GameObjects o métodos, no como texto visible).
- No se modificaron claves, IDs, nombres de recursos ni textos de historia/diálogo.
- No se ejecutó Unity; la compilación y las suites de regresión quedan pendientes de la corrida del usuario.
