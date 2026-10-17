# Teléfono de la Villa — Manual de construcción (versión 2.0)

**Proyecto:** Villa del Chef | Unity 2D / isométrico 2.5D | objetivo Android e interfaz PC.
**Fuentes:** repo privado `seba5010/My-project`, ramas `main` (head 499c87b…) y `feature/gravitas-full-integration` (head 90091c6… observados el 17-10-2026); código previo del teléfono empacado en v0.1 y dos imágenes conceptuales aprobadas.
**Estado:** PLAN DE IMPLEMENTACIÓN + PROTOTIPO DE CÓDIGO V0.1, NO COMPILADO EN UNITY NI INTEGRADO AL GIT.

## 1. Primero leer

1. `00_Maquetas_Aprobadas/01_Vista_Interfaces_Telefono.png`: es el lenguaje visual objetivo (no un prefab listo).
2. `00_Maquetas_Aprobadas/02_Vista_Hitos_Implementacion.png`: mapa visual de áreas de trabajo.
3. `02_Plan_Construccion/02_PANTALLAS_SUBMENUS_Y_CADA_BOTON.md`: contrato completo de pantallas y orden de controles.
4. `02_Plan_Construccion/03_MATRIZ_COMPLETA_BOTONES.csv`: **195 controles** con acción, condiciones y error.
5. `02_Plan_Construccion/04_BACKLOG_HITOS_TAREAS.csv`: **132 tareas atómicas** en diez hitos.
6. `02_Plan_Construccion/05_QA_CASOS_DE_PRUEBA.csv`: **112 casos de verificación**. Todos parten como NO EJECUTADA.
7. `01_Modulo_Prototipo_V01/`: se conserva el código y el instalador del ZIP anterior; NO equivale a la versión visual final.

## 2. Diagnóstico del repositorio (real, no inferido)

- `Assets/_Projet/Scripts/UI/HUDController.cs` controla botones actuales: construir, inventario, misiones, mercado y personal. En rama feature incluye maestría; **no sustituir el HUD**.
- `Assets/_Projet/Scripts/Economy/EconomyManager.cs` maneja el saldo y `SpendCoins`, `HasCoins` y `AddCoins`. No crear otras monedas ni gemas.
- `Assets/_Projet/Scripts/Inventory/InventoryManager.cs` administra `AddItem`, `GetItemCount`, `RemoveItem`. Solo usarlo para ítems inventariables, no para muebles.
- `Assets/_Projet/Scripts/ScriptableObjects/IngredientSO.cs` define categorías y costo `buyPrice`; `FurnitureSO.cs` tiene reglas separadas de colocación.
- `Assets/_Projet/Scripts/NPC/VendorController.cs` vende artículos con stock real. **No suponer** que la tienda digital comparte ese stock; resolver como decisión de diseño.
- `Assets/_Projet/Scripts/Save/SaveData.cs` usa `saveVersion = 4` en `main` y `saveVersion = 5` en `feature` (comprobado). `SaveManager.cs` controla migración, backups y persistencia. No bajar la versión.
- `Assets/_Projet/Scripts/Managers/AudioManager.cs` mantiene música/SFX del juego. No puede controlar Spotify sin integración externa autorizada.
- `Assets/_Projet/Scenes/02_Restaurant.unity` es la escena jugable que se debe usar para pantalla. No transformar la plaza en restaurante ni abrir mundo nuevo.
- `AGENTS.md` restringe edición masiva de sprites, regula arte premium y **prohíbe commit/push sin revisión visual y autorización del dueño**.

## 3. Qué hace el prototipo que ya te entregué

- `PhoneUIController.cs` posee las vistas Inicio, Tienda, Producto, Paquetes, Música, Chat, Perfil; genera UI procedural simple. Tiene botón TELÉFONO, panel deslizante, enlaces Spotify/YouTube Music y texto local.
- `PhoneShopService.cs` busca ingredientes, cobra, crea pedidos, entrega directo o por retiro, y guarda mensajes locales.
- `PhoneShopModels.cs` define orden y temporizador; recargo inmediato 25%, envío paquete 5 unidades y espera de 120 segundos: **parámetros de prueba, no economía definitiva**.
- `PhoneParcelPickup.cs` conecta opcionalmente retiro físico con la interacción del mundo.
- `install_phone.py --check` valida anclajes sin modificar archivos; `--apply` instala script + parches. **Primero comprobar compatibilidad con HEAD elegido en rama feature; respaldar antes.**

## 4. Qué NO hace todavía y está en este plan

No hay aún catálogo por pestañas con render final, generador declarativo reusable de submenús, carrito multi-ítem, checkout multi-artículo, pantallas de tracking detalladas, playlists propias administradas desde UI completa, OAuth real, chat multiplayer real, panel Friends online, perfil social persistente o iconografía final creada como prefab. Esto se marca PENDIENTE y se implementa hito por hito. No falsificar botón Vinculada ni pista externa reproduciéndose.

## 5. Principio de entrega incremental

**Una tarea solo es DONE cuando** existe ruta de pantalla visible, C# compila, contrato funcional se cumple, prueba después de última modificación pasa, queda evidencia, y si modifica arte el dueño aprueba pantallazo. Si solo existe un script: `IMPLEMENTADO_ESTÁTICO`, no `VERIFICADO_PLAYMODE`.

## 6. Lectura correcta de las PNG conceptuales

Las maquetas muestran números de monedas, supuestos estados de Spotify "Vinculada", controles de reproducción y una barra con corazón/energía como ejemplo visual. **NO implementar energía o gemas**, pues el diseño de Villa del Chef lo excluye. **NO mostrar Spotify vinculado ni controles externos funcionales salvo SDK autorizado efectivamente instalado y autenticación comprobada.** Precios/stock/personajes en PNG son ejemplos, NO datos canónicos del juego.
