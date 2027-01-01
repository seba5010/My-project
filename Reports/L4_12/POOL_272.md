# POOL_272 — Pool El Taco Chueco (Bola 8)

## Resumen
Se implementó el juego completo de **Pool Bola 8** (*Pool El Taco Chueco*) sin apuestas ni ranking: ficha de `$1.000` en **Un Jugador** contra un bot del catálogo (`CharacterCatalog`), y modos gratuitos **Multijugador** (Wi-Fi e Internet con código de sala), **Dos en este aparato** y **Practicar**.

## Archivos creados / modificados
- `Assets/_Projet/Scripts/Pool/PoolFisica.cs` (NUEVO): física 2D determinista en píxeles (Y hacia abajo), paso fijo `1/240 s`, subpasos continuos, restitución `0.95` entre bolas y `0.75` en bandas, abertura de bandas frente a troneras, efecto `efectoX`/`efectoY`, lectura de `Resources/UI/Pool/pool_mesa.json` y clonado/simulación rápida.
- `Assets/_Projet/Scripts/Pool/PoolReglas.cs` (NUEVO): reglas de Bola 8 (saque desde cabecera, triángulo en `pieX` con la 8 al centro, lisas 1–7 y rayadas 9–15, asignación tras saque, todas las faltas con bola en mano, reposición de la 8 si cae en el saque y exportación/aplicación de estado).
- `Assets/_Projet/Scripts/Pool/PoolRival.cs` (NUEVO): bot con niveles `Fácil`, `Normal` (por defecto) y `Difícil` calibrados desde una única tabla de constantes, cálculo repartido en cuadros (`< 4 ms`), demora de `1,0–2,5 s`, selección de rival desde `CharacterCatalog.GetIds(CharacterFilter.Customer)` excluyendo al jugador y deshabilitados.
- `Assets/_Projet/Scripts/Pool/PoolRegistro.cs` (NUEVO): persistencia atómica de partidas ganadas por rival en `Application.persistentDataPath/Pool/pool.json` con ruta configurable para pruebas y tolerancia a JSON corrupto.
- `Assets/_Projet/Scripts/Pool/PoolRed.cs` (NUEVO): sincronización de red para Pool (turnos, validación de paquetes repetidos/viejos/fuera de rango/fuera de turno, corrección suave por `PoolEstado`, apuntado ~8 Hz, reloj de 45 s, revancha mutua con saque del perdedor y continuación contra bot Normal ante desconexión).
- `Assets/_Projet/Scripts/Network/MultiplayerManager.cs` (EDITADO): agregado `MultiplayerGameMode.Pool` al final del enum, despacho de paquetes Pool sin exigir desbloqueo del VS y notificación de desconexión.
- `Assets/_Projet/Scripts/Network/Protocol/NetworkPacket.cs` (EDITADO): agregados `PoolTiro`, `PoolApunta`, `PoolEstado`, `PoolOtra` y sus payloads al final de `NetworkPacketType`.
- `Assets/_Projet/Scripts/UI/Pool/PoolUI.cs` (NUEVO): pantalla `640x360` x3 (`1920x1080`), recorte de `pool_bolas` (16x16 celdas de 18x18, vuelta cada 50 px), guías de apunte, barra de fuerza, selector de efecto, teclado/mando/táctil, menú de inicio, lobby propio (Crear sala, Entrar con código, Wi-Fi), cobro único de `$1.000` y cartel de fin/desconexión.
- `Assets/_Projet/Scripts/UI/UIInputFocusGuard.cs` (EDITADO): bloqueo de movimiento del jugador mientras `PoolUI.Abierta`.
- `Assets/_Projet/Scripts/URBAN/Interiores/InteriorLocalInteraccion.cs` (EDITADO): acción `"pool"` en `EjecutarAccion`.
- `Assets/_Projet/Scripts/Core/Editor/PoolEditModeTests.cs` (NUEVO): suite `[Category("VDC_POOL")]`.

## Estado de compilación y pruebas
- **NOT_RUN**: La consola y la apertura de Unity estuvieron prohibidas durante esta sesión. La compilación C# y la ejecución de `PoolEditModeTests` (incluyendo la medición de 300 tiros del bot) quedan pendientes para Unity.

## Pendientes de arte / escena
- Colocar `pool_mesa.json` y los sprites (`pool_fondo`, `pool_mesa`, `pool_bolas`, `pool_sombra`, `pool_taco`, `pool_tiza`, `pool_marco`) en `Assets/_Projet/Resources/UI/Pool/` (mientras falten, las `Image` quedan desactivadas).
- Ubicar el local de Pool El Taco Chueco en la ciudad cuando el dueño defina la calle.
