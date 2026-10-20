# Informe de parches P0 — UAT-02

**Fecha:** 2026-10-20  
**HEAD de referencia:** `7fbdedee`  
**Árbol:** parches locales sin commit ni push; no se sobrescribieron assets de personajes ni escenas.  
**Build de referencia:** `Builds/Windows/VillaDelChef/VillaDelChef.exe` (Development, Windows x64).  
**Hash SHA-256 del ejecutable:** `6833A3B986DA4ACF7EF8B009BAE7136A01BE3734071D9DDC57B3DD115830536A`.  
**Hash SHA-256 de `Assembly-CSharp.dll` del build:** `930964CCD9343C6F8C8D70A4F6E555D84A4074580C0165E6A2A1DB4F0D1C2F50`.

> Este documento distingue **código/test automatizado** de **UAT humana**. Ninguna ficha se declara PASS sin una reproducción completa sobre el build y, cuando es visual o de input, sin revisión del propietario.

## 1. Parches aplicados

| UAT | Archivo(s) | Cambio | Límite de la evidencia |
|---|---|---|---|
| `VDC-UAT-001` | `Scripts/UI/CookStationUI.cs` | Se añadió cierre con Escape y botón “X” de alto contraste, creado después del disco para quedar por encima. | No se probó el clic real ni el layout en 16:9/20:9. |
| `VDC-UAT-003` | `Scripts/Input/TouchInputManager.cs` | Se retiró el zoom por rueda del input táctil; `CameraController2D.HandleMouseWheelZoom()` queda como único dueño y conserva el guard de UI. | No se midió `orthographicSize` con eventos reales de rueda. |
| `VDC-UAT-007` | `Scripts/UI/PauseMenuUI.cs` | Menú runtime con botón PAUSA, Escape, reanudar, guardar/menú, alternar fullscreen/ventana, guardar/salir y Alt+Enter. | Smoke confirma panel y `Time.timeScale=0`; los botones no se pulsaron en una sesión gráfica. |
| `VDC-UAT-016` | `Scripts/Managers/FrenzyManager.cs`, `Scripts/UI/FrenzyUI.cs` | El frenesí termina al cerrar el local; la UI reconcilia estado al arrancar y cada frame. | Smoke confirma `bannerHidden=True` al cerrar; no se esperó la expiración completa. |
| `VDC-UAT-017` | `Scripts/Managers/CustomerManager.cs` | Gracia de 3 s, ventana inicial de 30 s con máximo 2 comensales y sin grupos; reinicio al reabrir. | No se midió la tasa de clientes/minuto durante 5 minutos. |
| `VDC-UAT-018` | `Scripts/Customers/CustomerController.cs` | La paciencia efectiva es `max(paciencia base, cocción + 18 s)`. | Test EditMode de la fórmula; no se completó un pedido real. |
| `VDC-UAT-021` | `Scripts/Urban/PedestrianWalker.cs`, `Scripts/Urban/VicunaPedestrianSpawner.cs` | `Physics2D.LinecastAll`, exclusión de triggers, desvío lateral o parada ante obstáculo. | No se grabó una ruta completa de varios NPC. |
| `VDC-UAT-037` | `Scripts/Urban/CityPropColliderBootstrap.cs` | `BoxCollider2D` no trigger para 12 props; se excluyen `Scenery_*` y el vano del arco. | Smoke verifica 12/12 props conocidos con collider; no se recorrió el corredor. |
| `VDC-UAT-043` | `Scripts/ScriptableObjects/IngredientSO.cs`, `Scripts/UI/MarketUI.cs`, `Scripts/Phone/PhoneShopService.cs`, `Scripts/NPC/VendorController.cs`, `Scripts/UI/VendorUI.cs` | `IsPurchasable` excluye descompuestos y precios inválidos; mercado, teléfono y vendedor filtran/bloquean la compra. | Tests EditMode de propiedad y de catálogo del vendedor; no se intentó una compra real desde la UI. |
| `VDC-UAT-049` | `Scripts/Phone/PhoneShopService.cs`, `Scripts/UI/PhoneUIController.cs` | Guardias de reentrada en pedido/checkout y bloqueo temporal de doble clic; se conserva el rollback de monedas/inventario/pedidos. | Tests EditMode de transacción; no se ejecutó el recorrido UI real que exige la ficha. |

Los parches de `017`, `018`, `021`, `037`, `043` y `049` no modifican arte ni escenas. Los cambios de `PauseMenuUI` y `CookStationUI` son UI runtime construida por código.

## 2. Evidencia ejecutada

### Compilación

```text
dotnet build Assembly-CSharp-Editor.csproj --nologo -v:minimal -m:1
0 errores, 5 warnings conocidos
```

Warnings: `CS0219` (`MiseEnPlacePlanner`), `CS0618` (`OrderBoardInitializer`), dos `CS0414` (`_hydrated`) y `UAC1015` (`RestaurantIdentityEvaluator.metrics`).

### EditMode

- XML: `Logs/QA_UAT_20261020/EditMode_Final3.xml`
- Log: `Logs/QA_UAT_20261020/EditMode_Final3.log`
- Resultado: **126/126 passed, 0 failed, 0 skipped**; incluye `VendorCatalog_RejectsSpoiledIngredientEntry` para UAT-043.

### Smoke PlayMode dirigido

- Log: `Logs/QA_UAT_20261020/PlayMode_Smoke_Final2.log`
- Se abrió directamente `02_Restaurant` en batchmode para evitar que el bucle de `00_Boot` —que no avanza de forma fiable en batchmode— ocultara el resultado.
- Resultados:
  - Escena activa: `02_Restaurant`.
  - `PauseMenuUI`: presente.
  - Colliders totales: **135**.
  - Props verificados con collider: **12/12**.
  - `FrenzyManager` y `FrenzyUI`: presentes.
  - Al cerrar el local, el frenesí no queda activo y `bannerHidden=True`.
  - `Pause()` deja `Time.timeScale=0`.
- Excepciones: solo el aviso de licencia batchmode (`Access token is unavailable`); no hubo `NullReferenceException` ni errores de runtime.

### Smoke del ejecutable

- Log: `Logs/QA_UAT_20261020/Player_Final2_Smoke.log`
- `00_Boot` cargó `01_MainMenu` (se observa `AmbientCharacterSpawner.Start`).
- Sin excepciones ni null refs.
- Aviso abierto: todos los Friends se omiten del Main Menu con “frames insuficientes o no elegible”; está relacionado con `UAT-019/027` y requiere revisión de los assets/animaciones de Codex, no una sustitución masiva.

### Build Windows

- Log: `Logs/QA_UAT_20261020/Build_Windows_Final2.log`
- Resultado: **Succeeded**, 0 errores, 8 advertencias, 811,4 MB, 00:00:58.
- Las 8 advertencias incluyen los 5 warnings de compilación, advertencias de Unity Services y la referencia a `System.Windows.Forms` no soportada en el player.

## 3. Estado de las 12 UAT P0

| UAT | Estado | Evidencia | Falta para cerrar |
|---|---|---|---|
| `003` | `PARCIAL_AUTOMATIZADO` | Código y guard de UI. | Medición real de rueda dentro/fuera del teléfono. |
| `007` | `PARCIAL_AUTOMATIZADO` | Panel presente; pausa verificada; Alt+Enter implementado. | Probar botones, guardado, menú, fullscreen y ventana en build gráfico. |
| `016` | `PARCIAL_AUTOMATIZADO` | Cierre de local y banner oculto en smoke. | Expiración, cancelación y cambio de escena. |
| `017` | `PARCIAL_AUTOMATIZADO` | Rampa de apertura en código. | Medición de 5 minutos y capacidad real de mesas. |
| `018` | `PARCIAL_AUTOMATIZADO` | Fórmula + test EditMode. | Pedido inicial completo sin helper. |
| `021` | `PARCIAL_AUTOMATIZADO` | Evitación y colliders. | Grabación de rutas y comprobación de muros. |
| `027` | `REQUIERE_REVISION_HUMANA` | Assets de Codex y warning de elegibilidad. | Tira QA por personaje/acción y aprobación. |
| `030` | `PENDIENTE_APROBACION_ARTE` | No modificado. | Captura del horno y decisión visual del propietario. |
| `032` | `PENDIENTE_RUNTIME` | Hipótesis en ghost/`KitchenFurniturePresentation`. | Reproducir con el mueble exacto y medir escala. |
| `037` | `PARCIAL_AUTOMATIZADO` | 12/12 props y 135 colliders. | Recorrer el corredor y confirmar que no se bloquea. |
| `043` | `PARCIAL_AUTOMATIZADO` | Propiedad + filtros + test. | Compra real desde mercado/teléfono/vendedor. |
| `049` | `PARCIAL_AUTOMATIZADO` | Guardias + tests de transacción. | Compra desde UI, entrega, save/load y reintento. |

## 4. Pendientes que no se tocaron

- `VDC-UAT-030`: requiere arte/opacidad del horno y aprobación visual; no se reemplazó ningún sprite.
- `VDC-UAT-032`: no se reprodujo en Unity con el mueble señalado; no se cambió la escala a ciegas.
- `VDC-UAT-027`, `019`, `024`, `025`, `026`, `028`: dependen de revisión visual y de los assets de Codex; no se hizo una modificación masiva.
- Las UAT que requieren interacción gráfica, capturas 16:9/20:9, Android físico o aprobación del propietario quedan `NOT_RUN` en el checklist, no PASS.

## 5. Reglas respetadas

- No se hizo `git commit` ni `git push`.
- No se borraron scripts, `.meta` ni assets.
- No se reemplazaron sprites de personajes, comidas, escenas o prefabs para “hacer pasar” una prueba.
- El save del jugador se abrió al lanzar el build; no se creó un respaldo previo en esta sesión.
