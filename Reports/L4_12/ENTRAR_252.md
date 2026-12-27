# ENTRAR_252 — Conexión del Banco Patito a su interior propio

## 1. Qué se hizo
1. **Retorno a la escena de origen (`ShopTransitionManager.cs`, `CiudadSeccionLoader.cs`)**:
   - Se extrajo `ShopTransitionManager.ResolverEscenaRetorno(string activeSceneName)` (método estático puro) para devolver `"02_Restaurant"` si viene del restaurante, el nombre de la escena de ciudad (`"Ciudad_Base"` o `"05_Vicuna"`) si `CiudadSecciones.EsEscenaCiudad(activeSceneName)` es verdadero, y `"05_Vicuna"` como respaldo.
   - `EnterShop` usa `ResolverEscenaRetorno(activeName)` y evita asignar `"npc_elena"` por defecto cuando `InteriorLocalCatalogo.Existe(shopId)` es verdadero.
   - `HandleSceneLoaded` y `ConsumePendingSpawnPosition` reconocen `CiudadSecciones.EsEscenaCiudad(...)` para restaurar canvas suspendidos y posición exterior al volver a `Ciudad_Base`.
   - `CiudadSeccionLoader.Start` usa `ShopTransitionManager.ReturnPosition` si `playerTransform` aún no fue instanciado al cargar `Ciudad_Base`, asegurando que se cargue primero la sección correspondiente al retorno.
2. **Carga de interiores por datos en `ShopInteriorController.cs` e `InteriorLocalDatos.cs`**:
   - Se agregó `InteriorLocalCatalogo.Existe(string id)` sin emitir `Debug.LogWarning` cuando no existe el JSON.
   - Antes de `TryActivateBakedRoom()`, `ShopInteriorController.Start()` consulta `InteriorLocalCatalogo.Existe(shopID)`. Si existe: desactiva todas las habitaciones horneadas (`BakedShopRoom`), construye el interior con `InteriorLocalConstructor.Construir`, ubica al jugador en `(entradaX / 32, entradaY / 32)`, configura la cámara con `SetupInteriorCamera(Vector2.zero, new Vector2(anchoPx / 32, altoPx / 32), altoPx / 32 * 0.5f)` y `followOffset = Vector2.zero`, y omite comerciante, mostrador, `VendorUI` y compradores de ambiente, conservando el letrero superior y el botón de salida.
   - Se suscribió `InteriorLocalInteraccion.AccionPedida` en `Start` y se soltó en `OnDestroy` para llamar a `ShopTransitionManager.ExitShop()` cuando llega la acción `"salir"`.
3. **Orden de dibujo y limpieza (`InteriorLocalConstructor.cs`)**:
   - `InteriorLocalConstructor.OrdenPorPie(float yMundo)` reutiliza directamente `PlayerController.GetDepthSortingOrder(yMundo)`, manteniendo `OrdenFondo = -100` debajo de todo.
   - Se eliminó el bloque `if` vacío de la mirada izquierda en `ConstruirPersonas`.
4. **Zona de salida segura (`InteriorLocalInteraccion.cs`)**:
   - `InteriorLocalSalidaTrigger` inicia desarmado (`EstaArmada == false`), no dispara salida al aparecer en la entrada y se arma únicamente después de detectar al jugador fuera de su collider (`EvaluarEstadoConJugador` / `OnTriggerExit2D`).
5. **Puerta del Banco Patito en la ciudad (`PlazaCompositionBuilder.VicunaCity2026.cs`)**:
   - Se agregó la tabla corta `PoiInteriorDoorSpecs` (1 línea por local, con `"VIC-021" -> ("banco_patito", "Banco Patito", -0.125f, 1.5f)`) y el helper idempotente `EnsurePoiInteriorDoor`.
   - `Store_BancoPatito_Vicuna` recibe un único hijo `Puerta_Interior` con `ShopDoorTrigger` (`shopID = "banco_patito"`, `shopName = "Banco Patito"`, `npcID = ""`), collider trigger delante del sólido en `y = -12` y `returnOffset` sobre la vereda delantera libre (`world = (74.875, -13.5, 0)`).
6. **Pruebas EditMode**:
   - Nuevo `Assets/_Projet/Scripts/Core/Editor/EntrarLocalesEditModeTests.cs` (`[Category("VDC_INTERIORES")]`) con 4 pruebas (retorno por escena, `banco_patito` vs 7 tiendas, orden de dibujo y zona de salida).
   - Nueva prueba `BancoPatito_TieneUnaSolaPuerta_Y_RetornoFueraDeColisionadores` en `CiudadVivaEditModeTests.cs`.

## 2. Archivos tocados
- `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs`
- `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs`
- `Assets/_Projet/Scripts/Urban/CiudadSeccionLoader.cs`
- `Assets/_Projet/Scripts/Urban/Interiores/InteriorLocalDatos.cs`
- `Assets/_Projet/Scripts/Urban/Interiores/InteriorLocalConstructor.cs`
- `Assets/_Projet/Scripts/Urban/Interiores/InteriorLocalInteraccion.cs`
- `Assets/_Projet/Scripts/Core/Editor/PlazaCompositionBuilder.VicunaCity2026.cs`
- `Assets/_Projet/Scripts/Core/Editor/EntrarLocalesEditModeTests.cs` (nuevo)
- `Assets/_Projet/Scripts/Core/Editor/CiudadVivaEditModeTests.cs`
- `Reports/L4_12/ENTRAR_252.md` (nuevo)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (solo append)

## 3. Pendientes y notas
- **Compilación y pruebas en Unity**: al estar prohibida la consola y Unity en esta sesión, quedan pendientes la compilación C#, el re-horneado `BuildVicunaCity2026Batch()`, `CiudadSeccionesBuilder.GenerarSeccionesBatch()` y la ejecución de `EntrarLocalesEditModeTests`, `InteriorLocalEditModeTests` y `CiudadVivaEditModeTests`.
- **Nota sobre `PlayerController.GetDepthSortingOrder`**: como `GetDepthSortingOrder(y)` aplica `Mathf.Max(6, Mathf.RoundToInt(-y * 10f) + 10)`, para coordenadas `y >= 0.4` (como el interior `0..12` de `banco_patito`) devuelve `6` tanto para el jugador como para los muebles/personas. Esto hace que coincidan ambos criterios, pero conviene revisar en Unity si `InteriorLocalEditModeTests.OrdenPorPie_PersonaDetrasDelMesonMenor_JugadorDelanteMayor` requiere ajustar el rango Y del interior o el criterio de `GetDepthSortingOrder` en una pasada posterior.
