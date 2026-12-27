# INTERIORES_250 — Sistema de interiores guiado por datos

## 1. Archivos creados
- `Assets/_Projet/Scripts/Urban/Interiores/InteriorLocalDatos.cs`: clases serializables (`InteriorLocalDatos`, `InteriorRectanguloDatos`, `InteriorMuebleDatos`, `InteriorPuntoDatos`, `InteriorPersonaDatos`) y `InteriorLocalCatalogo.Cargar(id)` con validacion de medidas positivas, entrada dentro del salon y fuera de muros/muebles, e IDs de puntos sin repetir (devuelve `null` con `Debug.LogWarning` sin lanzar excepciones).
- `Assets/_Projet/Scripts/Urban/Interiores/InteriorLocalConstructor.cs`: `InteriorLocalConstructor.Construir(datos, padre)` a escala `32 px = 1 casilla`, con fondo en `sortingOrder = -100`, `OrdenPorPie(float yMundo)` compartido para muebles y personas, colisionadores de muros y muebles, disparador de salida, puntos de interaccion y omision segura con aviso cuando falta un sprite.
- `Assets/_Projet/Scripts/Urban/Interiores/InteriorLocalInteraccion.cs`: muestra aviso sobre placa crema con borde de madera (texto >= 16 pt) segun `EntradaActual.Tipo` (`Pulsa E`, `Botón A`, `Toca`), dispara el evento estatico `InteriorLocalInteraccion.AccionPedida(accion, idLocal)` y maneja `abrir_banco` abriendo el telefono en la vista del banco.
- `Assets/_Projet/Resources/Interiores/banco_patito.json`: definicion del Banco Patito (`512 x 384 px`, coordenadas convertidas a origen inferior izquierdo con `y = 384 - valor`).
- `Assets/_Projet/Scripts/Core/Editor/InteriorLocalEditModeTests.cs`: suite EditMode (`[Category("VDC_INTERIORES")]`) con las 6 pruebas solicitadas.

## 2. Metodo publico del telefono para `abrir_banco`
En `Assets/_Projet/Scripts/UI/PhoneUIController.cs` y `Assets/_Projet/Scripts/UI/PhoneUIController.Banco.cs` **si existe** de forma publica:
- `PhoneUIController.EnsureInstalled()` (estatico publico): asegura la instancia del telefono.
- `PhoneUIController.OpenToView(PhoneUIController.View.Banco)` (publico): abre el panel del telefono si estaba cerrado y llama a `ShowBank()`.
- `PhoneUIController.ShowBank()` (publico): renderiza la pantalla del Banco Patito.

Por lo tanto, `InteriorLocalInteraccion.EjecutarAccion("abrir_banco", idLocal)` abre el telefono directamente en `View.Banco` y ademas invoca `AccionPedida?.Invoke("abrir_banco", idLocal)`.

## 3. Como conectar la puerta de cada local de la ciudad (sin conectarla todavia)
Actualmente las puertas comerciales de la ciudad usan:
1. **`Assets/_Projet/Scripts/NPC/ShopDoorTrigger.cs`**:
   - Metodo `OpenDoorAndEnter()` (linea 90) -> calcula `returnPosition` con `returnOffset` y llama a `ShopTransitionManager.EnterShop(shopID, shopName, npcID, returnPosition)`.
2. **`Assets/_Projet/Scripts/NPC/VendorBuilding.cs`**:
   - Metodo `EnterShopInterior()` (linea 146) -> delega en `doorTrigger.EnterFromInteraction()` o llama directamente a `ShopTransitionManager.EnterShop(...)`.
3. **`Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs`**:
   - Metodo `EnterShop(string shopId, string shopName, string npcId, Vector3 exteriorPlayerPos)` (linea 359) -> guarda el retorno y carga `04_ShopInterior`.
4. **`Assets/_Projet/Scripts/NPC/ShopInteriorController.cs`**:
   - Metodo `Start()` (linea 144) -> hoy llama a `TryActivateBakedRoom()` o `BuildShopEnvironment()`.

Para conectar locales nuevos (banco, cafes, hoteles, museos):
- En el generador de la ciudad (`PlazaCompositionBuilder.VicunaCity2026.cs`), al instanciar el POI (por ejemplo `Store_BancoPatito_Vicuna` / `VIC-021`), se agrega un hijo `DoorTrigger` en la posicion de la puerta con `BoxCollider2D` (`isTrigger = true`) y `ShopDoorTrigger` (o un componente equivalente con `interiorID = "banco_patito"`).
- En `ShopTransitionManager.EnterShop(...)` se puede guardar `CurrentInteriorID` (ej. `"banco_patito"`) antes de cargar `04_ShopInterior` (o una escena dedicada de interiores).
- En `ShopInteriorController.Start()`, antes de `TryActivateBakedRoom()`, se consulta `InteriorLocalDatos datos = InteriorLocalCatalogo.Cargar(interiorId);`: si existe, se construye con `InteriorLocalConstructor.Construir(datos, null)` y se ubica al jugador en `(datos.entradaX / 32f, datos.entradaY / 32f)`.

## 4. Como volveria el jugador a la misma puerta al salir
- Al entrar, `ShopDoorTrigger.OpenDoorAndEnter()` pasa `returnPosition = parent.position + returnOffset` (fuera del collider de la puerta) a `ShopTransitionManager.EnterShop(...)`.
- `ShopTransitionManager.EnterShop(...)` guarda `ReturnSceneName`, `ReturnPosition` (en memoria y `PlayerPrefs` `VDC_ShopReturnX/Y/Z`) y `RecordExteriorPosition(exteriorPlayerPos)` (tambien en `SaveData`).
- Al salir del interior (pisando `InteriorLocalSalidaTrigger` o accionando el punto `salida`), el manejador suscrito a `InteriorLocalInteraccion.AccionPedida` para `"salir"` llama a `ShopTransitionManager.ExitShop()`.
- `ShopTransitionManager.ExitShop()` carga `ReturnSceneName`, y al cargar la escena de ciudad `RestaurantBootstrap` / `ShopTransitionManager.ConsumePendingSpawnPosition(...)` coloca al jugador en `ReturnPosition` frente a la misma puerta.

## 5. Arte faltante (regla de arte)
- **TODO (Codex)**: crear en `Assets/_Projet/Resources/Interiores/` los sprites de `banco_patito_fondo`, `banco_patito_meson` (400x124, vidrio semitransparente incluido), `banco_patito_cajero` (40x64), `banco_patito_pendon` (34x70), `banco_patito_planta` (38x58) y `banco_patito_sillas` (80x34). Mientras no existan, `InteriorLocalConstructor` los omite con `Debug.LogWarning` y no deja cuadros blancos.

## 6. Riesgos detectados
1. **Retorno a `Ciudad_Base` vs `05_Vicuna`**: en `ShopTransitionManager.EnterShop(...)` (linea 370), si la escena activa no es `02_Restaurant`, fuerza `ReturnSceneName = CitySceneName` (`"05_Vicuna"`). Si el jugador entra desde `Ciudad_Base`, al salir volveria a `05_Vicuna` en lugar de `Ciudad_Base` salvo que se use `CiudadSecciones.EsEscenaCiudad(activeName)` para conservar `activeName`.
2. **Escala del jugador (`32 px/casilla` vs `16 PPU`)**: el resto del juego usa PPU 16; al instanciar al `PlayerController` dentro de un `InteriorLocal` de `32 px = 1 casilla`, habra que asegurar que su `LateUpdate` use `InteriorLocalConstructor.OrdenPorPie(transform.position.y)` (o que el interior le pase la referencia) para respetar el orden delante/detras de muebles y personas.
3. **Camara en interiores pequenos**: `512 x 384 px` equivale a `16 x 12` casillas; `CameraController2D.SetupInteriorCamera` debe recibir `min = (0, 0)`, `max = (16, 12)` y un `zoom` acorde (ej. `6f`) para no mostrar bordes negros fuera del fondo.
