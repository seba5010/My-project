# TÉLEFONO DE LA VILLA — Especificación funcional y roadmap

**Clasificación:** NUEVA PROPUESTA DEL PROPIETARIO (17-10-2026). Enfoque: agregar teléfono desplegable abajo a la derecha con tienda, paquetes/inventario, música y chat preparado para social. **No modificar** la línea narrativa ni la economía existente para realizar esto.

**Estado real:** fuente C# escrita en paquete externo; NO compilada en Unity, NO integrada a GitHub, NO autorizada para push. Versiones de precios y tiempos marcadas PROVISIONALES.

## A. Experiencia de jugador

**Desde la escena restaurante:** la pestaña `TELÉFONO` permanece abajo a la derecha y abre un teléfono con transición horizontal hacia dentro del mapa, sin cambiar de escena. El panel usa los temas de madera/UI existentes y se cierra con X, pestaña o la tecla Escape en PC. El usuario no pierde el estado de cocina ni la mesa seleccionada; el reloj continúa avanzando y el mundo no se pausa automáticamente.

### Aplicaciones

1. **Tienda online:** ordena ingredientes existentes, muestra precios CLP del juego, controla nivel y cantidad; utiliza saldo real de `EconomyManager`.
2. **Mis paquetes:** histórico de pedidos, estado `EN CAMINO`, `LISTO PARA RETIRAR`, `ENTREGADO`; botón `ABRIR PAQUETE` que entrega a `InventoryManager` exactamente una vez.
3. **Música:** control independiente de música local con `AudioManager`; accesos oficiales externos Spotify y YouTube Music (sin descarga/extracción de audio).
4. **Chat:** historial de borradores locales del protagonista; interfaz textual como prototipo de mensajería futura, sin fingir conexión a otro usuario.
5. **Perfil:** nombre del jugador, saldo y resumen de pedidos; base de perfil social futuro.

## B. Flujo transaccional de la tienda

```mermaid
flowchart TD
 A[Abre Tienda] --> B[Selecciona IngredienteSO]
 B --> C[Elige cantidad 1 a 20]
 C --> D{Modo de entrega}
 D -->|Directo| E[Subtotal + recargo configurable]
 D -->|Paquete| F[Subtotal + envío configurable]
 E --> G{Validar datos nivel y saldo}
 F --> G
 G -->|No| X[Rechazar sin cobro]
 G -->|Sí| H[Cobrar con EconomyManager]
 H --> I[Crear pedido con ID único]
 I --> J{Modo}
 J -->|Directo| K[Agregar al inventario y marcar Entregado]
 J -->|Paquete| L[Guardar fecha UTC y estado EnCamino]
 K --> M[SaveManager guarda todo en un JSON]
 L --> M
 M -->|Error| N[Revertir en memoria y reportar fallo]
 M -->|Bien| O[Mostrar confirmación]
 L --> P[Al vencimiento UTC: Listo para retirar]
 P --> Q[Reclamar en teléfono o buzón]
 Q --> R[Entregar inventario una vez y persistir]
```

**Invariantes de compra:** No aceptar cantidades negativas, saldos insuficientes ni montos `int` fuera de rango. No reentregar pedidos reclamados. Un pedido tiene ID UUID único. Mantener una fuente de verdad en SaveData; los objetos físicos del mundo son solo interfaces de reclamo. `SpendCoins`, `AddItem`, `MarkDirty` y `SaveGame` se usan desde los managers originales; el servicio no crea una segunda moneda.

**Balance provisional:** 25% de recargo inmediato; paquete con envío fijo de 5 monedas y 120 segundos reales; editable en `PhoneShopPricing`. Es una decisión de prueba, no una regla definitiva. Tras pruebas de economía decidir umbrales para embalaje, capacidad máxima de inventario, cargo progresivo y variantes por distancia.

**Catálogo:** solo `IngredientSO` v0.1 porque coincide con `InventoryManager` y sus IDs reales. Las compras de `FurnitureSO` no se transforman incorrectamente en ingredientes; deben pasar en la fase siguiente por `pendingFurnitureToPlace` y `BuildManager`, con QA del inventario y colisión de grilla. Integrar stock de `VendorSO` si el producto representa inventario regional compartido; por defecto la tienda digital **NO** reduce el stock del NPC físico (no deducir ese contrato sin diseño explícito).

## C. Paquetes y ubicación física futura

MVP: cada paquete es un registro persistente y una fila interactiva en la bandeja, con botón `ABRIR PAQUETE` para hacer claim. Se incluye `PhoneParcelPickup` como interfaz opcional `IInteractable` que permite reclamar en un buzón físico; el arte de buzón/paquete no se inventa ni reemplaza diseños actuales. La futura implementación debe crear un paquete de pixel art 2.5D isométrico, notificación móvil, mensajero y punto de entrega válido en la cuadra actual. El objeto no debe tapar puertas, mesas, rutas de workers ni proveedores vecinos.

**Especificación visual futura:** cartel digital flotante 'PEDIDO EN CAMINO', caja de cartón con textura, cinta, sombra de contacto, y una etiqueta pixel art que refleje el volumen. Mantener calidad alta que exige `AGENTS.md`; no crear una caja cúbica plana como entrega final. Si varios paquetes llegan simultáneamente, el punto de entrega agrupa pedidos por ID sin duplicar rewards. Regenerar las marcas visuales desde SaveData al cargar, nunca guardar un simple `GameObject` como fuente de verdad.

## D. Música: diseño compatible

**V0.1:** accesos explícitos a plataformas oficiales y control de pista ambientada con AudioManager. La apertura de apps del dispositivo NO garantiza continuidad al primer plano de Unity. Es legítimo dejar ambas marcas como enlaces, manteniendo el audio del juego separado.

**V0.4:** biblioteca de pistas originales/licenciadas, playlists locales, controles play/pausa/adelante, slider de volumen y transiciones por estado del restaurante, con preferencia al sistema interno, y audio focus móvil.

**Integraciones futuras (requieren evaluación):** Spotify App Remote en Android controla la app Spotify tras autorización, no extrae música libremente. Spotify Web Playback requiere cuenta Premium y está sujeto a políticas, incluida restricción comercial y prohibición de sincronización con medios visuales. YouTube permite reproductores embebidos autorizados siguiendo las reglas de tamaño/controls/branding; no permitir extracción de audio ni reproducir "audio only" escondiendo el video. Vincular cuentas por OAuth con scopes mínimos cuando corresponda; no almacenar contraseñas.

**Logotipos:** usar logos oficiales obtenidos de las guías del proveedor, completos y clicables. Añadir PNG a `Resources/UI/Phone/icon_spotify.png` e `icon_youtube.png` cuando el propietario revise el resultado.

Fuentes oficiales relevantes:
- Spotify Android SDK: https://developer.spotify.com/documentation/android
- Spotify Web Playback: https://developer.spotify.com/documentation/web-playback-sdk
- Spotify branding: https://developer.spotify.com/documentation/design
- YouTube IFrame API: https://developers.google.com/youtube/iframe_api_reference
- YouTube mínimos funcionales: https://developers.google.com/youtube/terms/required-minimum-functionality
- YouTube branding: https://developers.google.com/youtube/terms/branding-guidelines

## E. Chat social / perfil: progresión

**Fase local (implementada en fuente):** chat personal para guardar borradores de texto asociados a la partida y a `selectedPlayerCharacterID`; el encabezado advierte que los textos NO viajan a otros jugadores. Guardar historial con ID único y timestamp UTC en SaveData.

**Fase narrativa offline:** NPCs autorizados enviarán mensajes prediseñados (misiones, cumpleaños de NPC, pedidos especiales, incidentes del mercado) mediante `ConversationDataSO` y eventos locales. Las conversaciones deben ser distinguibles de mensajes reales, no fingir que otros jugadores han escrito.

**Fase social real:** requiere servidor, cuentas, autenticación, identidad estable por cuenta (no solo nombre editable de personaje), conversaciones y amigos, bloqueo, reportes, moderación, rate limits, opción de no recibir mensajes, eliminación de datos, privacidad y retención. Los mensajes públicos/privados se entregan y almacenan en backend con IDs y permisos; `SaveData` local solo cachea lo apropiado. Mensajes con enlaces deben validarse/sanitizarse; usuarios menores requieren medidas adicionales. Diseñar restricciones de plataforma y costes antes de operar el servicio.

## F. Arquitectura por fichero

| Fichero | Responsabilidad |
|---|---|
| `PhoneShopModels.cs` | Ordenes, tipos de entrega, estado y reglas de precio probables de testear. |
| `PhoneShopService.cs` | Catálogo, transacciones, fecha UTC, delivery, persistencia, borradores. |
| `PhoneParcelPickup.cs` | Retiro opcional en world mediante `IInteractable`. |
| `PhoneUIController.cs` | Crea menú desplegable y vistas usando `UnityEngine.UI`; reutiliza temas pixel art. |
| `PhoneShopTests.cs` | Cinco tests de reglas de precio y temporizador. |
| `install_phone.py` | Verifica/instala scripts y dos modificaciones de SaveData/SaveManager con respaldo. |

## G. Criterios de cierre

**Funcional:** los pasos de compra/directo/paquete/claim/chat persisten y no duplican recompensas, y se pueden completar en Android landscape con touch.

**Estética:** el propietario aprueba captura real de UI, fuentes, escalado safe area, logos, fondo y composición. La maqueta de código no equivale a una entrega de arte final.

**Evidencia técnica:** Unity C# sin errores + test EditMode 5/5 + escenario E2E + build Android + test de guardado/recarga + pruebas con inventario lleno/monedas insuficientes + regresión de cliente/worker/table.

**Documentación:** bitácora (`AI_SESSION_LOG`), incidencias (`KNOWN_ISSUES`), avance real (`ROADMAP`), decisiones (`TECHNICAL_DECISIONS`) con fecha y commit solo cuando el propietario lo autorice.
