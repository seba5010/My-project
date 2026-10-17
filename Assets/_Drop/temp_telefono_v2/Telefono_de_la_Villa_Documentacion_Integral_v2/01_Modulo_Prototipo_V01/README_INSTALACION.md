# Villa del Chef — TELÉFONO, tienda, paquetes, música y chat (v0.1)

## Objetivo
Integración **preparada pero NO validada en Unity** a partir de `feature/gravitas-full-integration`, consultada el 17 de octubre de 2026. No se ha modificado GitHub. El teléfono queda solo en la escena `02_Restaurant`, con pestaña `TELÉFONO` abajo a la derecha, menú lateral animado, aplicaciones y precio en pesos chilenos dentro de la economía existente.

## Requisitos del proyecto
- Unity que abra el repositorio actual, con `UnityEngine.UI` disponible.
- Se reutiliza el `EventSystem` de `02_Restaurant`. Si está ausente, configurarlo con el módulo de entrada que corresponda a la versión real de Input System (NO agregar un segundo EventSystem).
- Archivos de escenas y managers existentes intactos.
- La rama revisada tenía `SaveData` v5; no cambiar automáticamente la versión del guardado porque se incorporan campos JSON opcionales y se normalizan colecciones.

## Instalación
1. Crear copia de seguridad o rama **local** de trabajo antes de instalar; no publicarla sin revisión visual y autorización expresa del propietario.
2. Extraer el ZIP fuera del repositorio.
3. Cerrar Unity antes de aplicar la integración.
4. Desde una consola con Python 3 ejecutar:

   ```bash
   python install_phone.py --repo "RUTA_AL_PROYECTO_UNITY" --check
   python install_phone.py --repo "RUTA_AL_PROYECTO_UNITY" --apply
   ```
5. El instalador copia los 5 scripts `.cs` y parchea solo `SaveData.cs` y `SaveManager.cs`. Guarda copias originales en `Temp/VillaPhone_Backup_FECHA`.
6. Abrir Unity. Iniciar una partida que llegue a `02_Restaurant`. El teléfono se crea automáticamente al cargar esa escena; no hay que modificar el prefab del HUD.
7. Revisar Console, Play Mode, Game View landscape, safe area táctil y pruebas de regresión. Si hay errores, restaurar backup antes de continuar.
8. **No** hacer commit/push ni alterar sprites sin autorización y revisión visual.

## Funciones v0.1
| Vista | Resultado |
|---|---|
| Pestaña TELEFONO | Siempre visible abajo a la derecha en `02_Restaurant`; desplaza panel con animación. |
| Tienda en línea | Busca hasta 60 IngredientSO existentes en `Resources/Ingredients`, evita IDs repetidos y comprueba nivel/monedas. |
| Compra directa | Precio = subtotal + 25% redondeado hacia arriba; agrega al inventario inmediatamente. |
| Envío por paquete | Precio = subtotal + 5 monedas; en 120 s UTC (también sin juego abierto) figura como listo para abrir en Mis Pedidos. |
| Retiro físico opcional | Adjunta `PhoneParcelPickup.cs` a un GameObject con collider y un sprite artesanal autorizado. Compatible con `IInteractable`. |
| Música propia | Pausar/reanudar `AudioManager.musicSource`. |
| Spotify / YouTube Music | Abre webs/apps oficiales mediante `Application.OpenURL`. NO hace streaming dentro de Unity. |
| Chat | Guarda borradores locales en `SaveData`. NO envía ni sincroniza mensajes de otros usuarios. |
| Perfil | Nombre existente del protagonista, saldo actual, pedidos listos. |

## Punto clave de UI y arte
El controlador reutiliza `Resources/UI/Panels/ui_wood_panel_9slice` y botones que ya existan; si el sprite no está disponible aplica un color de respaldo **solo técnico**, no lo consideres diseño final. No redibuja, sobrescribe ni reinterpreta ningún PNG actual. Los logotipos oficiales son opcionales, por `Resources.Load<Sprite>` en estas rutas (si se importan y aprueban):
- `Assets/_Projet/Resources/UI/Phone/icon_spotify.png`
- `Assets/_Projet/Resources/UI/Phone/icon_youtube.png`

Descargarlos del sitio oficial de marcas, conservar proporciones y cumplir las guías de identidad. No se empaquetan logos de terceros. Los botones seguirán siendo legibles sin ellos. No hay transcripción ni extracción ilícita de música de servicios.

## Configuración económica provisional (editable)
En `PhoneShopModels.cs`: `DirectSurchargePercent = 25`, `ParcelFlatFee = 5`, `DeliverySeconds = 120`, `MaxQuantity = 20`. Estos números son valores propuestos para probar balance; cambiar tras Play Mode y pruebas de economía. **Todas son monedas normales del juego; ninguna gema, ticket o monetización premium**.

## Persistencia
El instalador añade campos `phoneShopOrders` y `phoneChatMessages` a `SaveData` y su normalización a `SaveManager`. El sistema utiliza el mismo `SaveManager.SaveGame()` atómico y la misma partida: no hay un archivo extra que se desincronice del inventario. El estado de paquete puede consultarse aunque el proceso de actualización automática no haya corrido, pues el plazo se calcula con UTC.

## Limitaciones reconocidas (sin inventar que están hechas)
- Aún NO fue ejecutado ni compilado en Unity; los 5 tests proporcionados están pendientes de ejecución real.
- Inventario limitado a IngredientSO en v0.1; la compra de mobiliario irá después usando `pendingFurnitureToPlace` + validación de FurnitureSO/BuildManager, no agregando mobiliario como ingrediente.
- El paquete se representa en la bandeja del teléfono con reclamo manual. Una caja **física ilustrada** requiere asignar un prefab/sprite aprobados a `PhoneParcelPickup` en la escena.
- El catálogo muestra hasta 60 entradas, sin paginación y filtros avanzados. No debe declararse terminado el diseño final.
- El chat está separado de la mensajería real; necesita servidor autenticado, IDs estables, permisos, bloqueo/reportes, privacidad y moderación.
- `Application.OpenURL` puede enviar la aplicación al fondo y **no garantiza** que la música continúe al volver o que suene junto al juego. La compatibilidad debe probarse en Android/iOS.
- Spotify Web Playback exige Premium y tiene restricciones para integración comercial y sincronización con contenido visual. Spotify Android App Remote permite controlar reproducción en la app Spotify con consentimiento; no equivale a recibir audio libre en Unity.
- YouTube embebido debe seguir las reglas de su player, incluido el control visible, branding, tamaño y contexto; tampoco autoriza la extracción de audio.

## Reglas de aceptación y prueba manual
1. Entrar al restaurante en Android landscape y ver TELEFONO al lado inferior derecho sin ocultar controles críticos.
2. Abrir/cerrar 10 veces sin paneles duplicados ni clicks a objetos de mundo a través del modal.
3. Comprar 1 ingrediente DIRECTO; exactamente un cargo y una adición al inventario.
4. Comprar x3 directo; validar total (+25%) y 3 unidades entregadas.
5. Probar cantidad 0, >20, precio inválido y saldo insuficiente; no descontar monedas.
6. Comprar x2 por PAQUETE; comprobar registro en camino, espera UTC, cambia a LISTO, abre una vez y añade 2 unidades.
7. Intentar reclamar dos veces; no duplicar productos.
8. Salir del juego y volver cuando el envío está en tránsito; comprobar plazo persistente.
9. Simular pérdida de persistencia/backup; no permitir estados de pedido incompatibles con inventario.
10. Comprar y luego reiniciar aplicación: dinero/pedido/inventario coinciden.
11. Cambiar de partida desde nueva partida; no arrastrar pedidos viejos al nuevo SaveData.
12. Comprobar que el catálogo proviene de IngredientSO y no ofrece recetas no desbloqueadas o muebles como ingredientes.
13. Escribir borrador de chat y reiniciar; aparece, sin señalar falsamente que fue enviado.
14. Probar enlaces Spotify y YouTube en PC y en móvil; comprobar salida/retorno sin bloquear Unity.
15. Sin conexión a Internet, música propia y tienda local siguen funcionando; externos pueden no abrir.
16. Revisar logotipos opcionales y sus reglas de uso, fuentes legibles, adaptaciones 16:9 y 20:9, safe area.
17. Ejecutar `PhoneShopTests`: 5/5 PASS y suites de regresión existentes, en el Editor real.
18. Guardar video/screenshot de pantalla real del juego; obtener conformidad del propietario para estética y luego decidir commit/push.

## Próximos incrementos
- Phone V0.2: inventario de cajas con animación de llegada junto a la puerta, mensajero NPC, prefabs isométricos propios, notificación HUD, persistencia de pickup y rutas libres.
- Phone V0.3: catálogo de estaciones y muebles por `FurnitureSO`; catálogo de proveedores conectados a `VendorSO` sin duplicar stock.
- Phone V0.4: música local con pistas originales/licenciadas, biblioteca, colas, fondos persistentes, manejo Android de audio focus.
- Phone V1.0: perfil social local completo, amigos, avatares, notificaciones y conversaciones narrativas NPC offline.
- Phone V2.0: chat real, red y validaciones server-side, autenticación segura, moderación, consentimiento, privacidad y retención.

## Rastro de trabajo de IA
Registrar cambios en `Assets/_Projet/Documentation/AI_SESSION_LOG.md`, nuevos riesgos en `KNOWN_ISSUES.md`, decisiones en `TECHNICAL_DECISIONS.md`, pruebas con evidencias y estado en `ROADMAP.md`. Nunca marcar `VERIFICADO` sin compilación/PlayMode ejecutado, y preservar las reglas de `AGENTS.md`.
