# Villa del Chef — Protocolo Maestro de Pruebas Visuales y de Gameplay

> **Documento Oficial de Certificación QA**: Este protocolo define la suite completa y exhaustiva de pruebas visuales, mecánicas y de experiencia de usuario (UAT) para certificar **Villa del Chef**.
> **Destinatario de ejecución**: Agente Codex / QA Tester Humano.
> **Versión del motor**: Unity 6000.6.2f1 (2D URP).
> **Fecha de corte**: 21 de octubre de 2026.

---

## 1. Instrucciones Generales de Ejecución

1. **Configuración de Pantalla**:
   - Probar en **16:9 PC (1920x1080)** y verificar compatibilidad en **20:9 Móvil (2400x1080)** con Safe Area habilitada.
2. **Generación de Evidencia**:
   - Cada prueba que lo requiera debe generar una captura de pantalla guardada en:
     `QA/UAT/Capturas/caso_{id}_{nombre_corto}.png`
3. **Escena de Arranque**:
   - Iniciar siempre desde `Assets/_Projet/Scenes/00_Boot.unity` para validar el flujo completo de managers, saltando a `01_MainMenu` y luego a `02_Restaurant`.
4. **Criterios de Estado**:
   - `PASS`: Cumple 100% el criterio visual y de gameplay sin defectos.
   - `FAIL`: Presenta error visual, bloqueo o comportamiento no deseado (describir anomalía y adjuntar log).
   - `OBSERVACIÓN`: Funciona pero requiere ajuste fino estético menor.

---

## 2. Índice de Bloques de Prueba

- [Bloque 1: Pruebas de las 8 Correcciones Críticas de Sesión](#bloque-1-correcciones-críticas-de-sesión)
- [Bloque 2: Entorno Urbano y Ciudad de Vicuña](#bloque-2-entorno-urbano-y-ciudad-de-vicuña)
- [Bloque 3: Teléfono de la Villa y Servicios Digitales](#bloque-3-teléfono-de-la-villa-y-servicios-digitales)
- [Bloque 4: Cocina, Recetario y Estaciones](#bloque-4-cocina-recetario-y-estaciones)
- [Bloque 5: Personajes, Clientes y Ayudantes (Friends)](#bloque-5-personajes-clientes-y-ayudantes)
- [Bloque 6: Modo Construcción, Grilla y Mobiliario](#bloque-6-modo-construcción-grilla-y-mobiliario)
- [Bloque 7: Cartera de Historia, Momentos y Progresión](#bloque-7-cartera-de-historia-y-progresión)
- [Bloque 8: Checklist de Registro y Certificación](#bloque-8-checklist-de-registro)

---

## Bloque 1: Correcciones Críticas de Sesión

### Caso 1.1 — Menú Principal: Cuadro Transparente y Ribbon de Madera
- **Tarjetas**: `VDC-UI-001`, `VDC-G1-001`
- **Componentes**: `MainMenuVisualController.cs`, `MainMenuController.cs`, `MainMenuJuiceController.cs`
- **Procedimiento**:
  1. Cargar la escena `01_MainMenu`.
  2. Observar la ventana del menú principal y el listón superior (ribbon).
- **Criterio de Aceptación**:
  - El listón superior de madera tiene un margen interior (*inset*) de al menos 16px, sin tocar los bordes de la pantalla.
  - El fondo semitransparente del modal y el marco 9-slice están perfectamente centrados.
  - Los títulos ("Villa del Chef") y botones ("Nueva Partida", "Continuar", "Opciones") no están cortados ni desbordados.
- **Captura requerida**: `caso_01_main_menu.png`

---

### Caso 1.2 — HUD Superior: Botón de Pausa Despejado
- **Tarjetas**: `VDC-UI-001`, `VDC-UAT-007`
- **Componentes**: `PauseMenuUI.cs`, `DayNightClockUI.cs`
- **Procedimiento**:
  1. Iniciar partida y entrar a `02_Restaurant`.
  2. Observar la esquina superior derecha del HUD.
- **Criterio de Aceptación**:
  - El botón de pausa está ubicado a la izquierda del reloj solar/lunar (anclado en `(-195, -16)`).
  - No existe ningún solapamiento entre el botón de engranaje/pausa y la esfera del reloj.
  - El indicador de día/hora es 100% visible y legible.
- **Captura requerida**: `caso_02_hud_pausa.png`

---

### Caso 1.3 — Modal de Pausa: Rediseño Centrado y Proporciones
- **Tarjetas**: `VDC-UI-001`, `VDC-UAT-007`
- **Componentes**: `PauseMenuUI.cs`
- **Procedimiento**:
  1. Hacer clic en el botón de pausa o presionar la tecla `Escape`.
- **Criterio de Aceptación**:
  - El menú de pausa se despliega en el centro exacto de la pantalla (no pegado abajo ni recortado).
  - Presenta un panel estilo madera/pergamino con botones equilibrados: "Reanudar", "Ajustes", "Guardar y Salir".
  - El juego entra en pausa real (`Time.timeScale = 0`). Al pulsar "Reanudar", el panel se oculta limpiamente y el tiempo se reanuda.
- **Captura requerida**: `caso_03_modal_pausa.png`

---

### Caso 1.4 — Banner de Frenesí: Renderizado Exclusivo en UI
- **Tarjetas**: `VDC-UI-001`, `VDC-UAT-009`, `VDC-UAT-016`
- **Componentes**: `FrenzyUI.cs`
- **Procedimiento**:
  1. Activar el estado de Frenesí (por servicio continuo o llamada manual en debug).
  2. Observar la parte superior de la pantalla y el mundo 2D.
- **Criterio de Aceptación**:
  - El banner rojo de Frenesí se renderiza únicamente dentro del `ScreenSpaceOverlay` (HUD superior).
  - Los Canvas de tipo `WorldSpace` son ignorados; el banner **NO** cubre el suelo ni las mesas del restaurante.
  - Al terminar el tiempo de frenesí, el banner se desvanece sin dejar rastros residuales.
- **Captura requerida**: `caso_04_frenesi_banner.png`

---

### Caso 1.5 — Escala de Estaciones de Cocina: Armonía PPU = 32
- **Tarjetas**: `VDC-BUILD-001`, `VDC-UAT-031`
- **Componentes**: Carpeta `Assets/_Projet/Art/Furniture/Kitchen/` (PPU = 32)
- **Procedimiento**:
  1. Observar la zona de cocina del restaurante en una partida nueva.
  2. Comparar el tamaño de los fogones, horno (`station_stove_pro`), mesones de corte y freidoras respecto al chef y los muros.
- **Criterio de Aceptación**:
  - Las estaciones de cocina ocupan una superficie proporcionada (huella de 1 a 2 baldosas de grilla).
  - Ya no se ven sobredimensionadas ni gigantescas en comparación con los personajes.
  - La altura de trabajo de la mesada coincide con la cintura del chef.
- **Captura requerida**: `caso_05_escala_cocina.png`

---

### Caso 1.6 — Mobiliario Inicial: Variedad de Mesas y Sillas
- **Tarjetas**: `VDC-BUILD-001`, `VDC-G1-001`
- **Componentes**: `RestaurantBootstrap.cs`, `RestaurantSceneSetupEditor.cs`
- **Procedimiento**:
  1. Iniciar una partida limpia.
  2. Inspeccionar el salón comedor del restaurante.
- **Criterio de Aceptación**:
  - El salón presenta una combinación variada de mobiliario:
    - Mesa clásica de madera con sillas rústicas.
    - Mesa redonda de roble con sillas de cojín.
    - Mesa bistró pequeña para 1-2 comensales.
  - No hay repetición monótona de 4 mesas idénticas con los mismos colores planos.
- **Captura requerida**: `caso_06_variedad_mesas.png`

---

### Caso 1.7 — Puerta Principal: Apertura Automática y Colisiones
- **Tarjetas**: `VDC-CITY-002`, `VDC-UAT-021`
- **Componentes**: `DoorController.cs`
- **Procedimiento**:
  1. Desplazar al jugador hacia la puerta doble de entrada (`Entrance_DoubleDoors`).
  2. Observar a los clientes y repartidores aproximándose desde la calle.
- **Criterio de Aceptación**:
  - La puerta detecta la proximidad (radio de 2.2 metros) tanto del jugador como de cualquier NPC comensal o trabajador.
  - La hoja de la puerta se abre con animación suave y desactiva su collider mientras esté abierta.
  - Los NPCs ya no traspasan las paredes ni los marcos sólidos; caminan fluidamente por el vano abierto.
  - Al alejarse todos los personajes, la puerta se cierra de manera autónoma.
- **Captura requerida**: `caso_07_puerta_proximidad.png`

---

### Caso 1.8 — Tutorial Interactivo: Diálogo Novela Visual y Flecha Bouncing
- **Tarjetas**: `VDC-ORD-014-NV`, `VDC-UAT-051`
- **Componentes**: `TutorialUI.cs`, `TutorialTargetIndicator.cs`
- **Procedimiento**:
  1. Iniciar el tutorial guiado de nuevo jugador.
  2. Observar la parte inferior de la pantalla y la estación señalada.
- **Criterio de Aceptación**:
  - Aparece un cuadro de diálogo estilo novela visual en la base de la pantalla, con marco ornamental cálido, avatar del mentor y tipografía clara.
  - Sobre la estación objetivo (ej. cocina o mesa) aparece una flecha indicadora (`tutorial_pointer_arrow.png`) con animación de rebote y pulso dorado.
  - La flecha se actualiza en tiempo real siguiendo el objetivo activo y desaparece al cumplir la acción requerida.
- **Captura requerida**: `caso_08_tutorial_dialogo_flecha.png`

---

## Bloque 2: Entorno Urbano y Ciudad de Vicuña

### Caso 2.1 — Plaza Gabriela Mistral y Trazado Patrimonial
- **Tarjetas**: `VDC-CITY-001`, `VDC-UAT-026`
- **Componentes**: `VicunaCityBuilder.cs`, Tilesets elquinos
- **Procedimiento**:
  1. Mover la cámara hacia el exterior norte y oeste del restaurante.
- **Criterio de Aceptación**:
  - La calzada presenta textura de adoquines de río (`road_cobblestone_elqui.png`).
  - Las aceras tienen baldosas de terracota biselada (`floor_vereda_vicuna.png`) con soleras de piedra andesita.
  - Se aprecian los ejes peatonales ceremoniales y la continuidad sin huecos negros en la grilla.
- **Captura requerida**: `caso_09_plaza_mistral.png`

---

### Caso 2.2 — Los 17 Hitos Arquitectónicos de Vicuña
- **Tarjetas**: `VDC-CITY-001`, `VDC-ART-CW02-001`
- **Procedimiento**:
  1. Realizar paneo general del mapa urbano exterior.
- **Criterio de Aceptación**:
  - **Torre Bauer**: Estructura de pino oregón rojo bermellón con molduras blancas y reloj visible de cuatro esferas (`decor_torre_bauer.png`, 64x128 px).
  - **Memorial Gabriela Mistral**: Monumento escultórico con placa conmemorativa y jardineras.
  - **Edificios Municipales y Pueblito**: Siluetas coloniales identificables sin texturas de baja resolución estiradas.
- **Captura requerida**: `caso_10_hitos_vicuna.png`

---

### Caso 2.3 — Ciclo Día/Noche e Iluminación Atmosférica
- **Tarjetas**: `VDC-CITY-001`, `VDC-UAT-039`
- **Componentes**: `DayNightVisualController.cs`, `WorldClockManager.cs`
- **Procedimiento**:
  1. Acelerar el reloj del juego o esperar la transición tarde → noche → madrugada.
- **Criterio de Aceptación**:
  - La paleta ambiental cambia gradualmente: luz diurna neutra → tono dorado cálido en el atardecer → azul profundo índigo en la noche.
  - La transición es suave (sin saltos bruscos de color entre frames).
- **Captura requerida**: `caso_11_ciclo_dia_noche.png`

---

### Caso 2.4 — Faroles Coloniales Elquinos con Iluminación Light2D
- **Tarjetas**: `VDC-CITY-001`, `VDC-UAT-038`
- **Componentes**: `StreetLampController.cs`, URP Light2D
- **Procedimiento**:
  1. Observar los faroles de hierro forjado a lo largo de la vereda durante la noche.
- **Criterio de Aceptación**:
  - Al caer la noche, los faroles encienden su lámpara con una luz 2D cálida y radio de atenuación suave sobre el suelo.
  - Durante el día, la luz permanece apagada y el farol mantiene su aspecto metálico forjado.
- **Captura requerida**: `caso_12_faroles_nocturnos.png`

---

### Caso 2.5 — Transeúntes y Peatones V2
- **Tarjetas**: `VDC-CITY-001`, `VDC-UAT-021`
- **Componentes**: `VicunaPedestrianSpawner.cs`
- **Procedimiento**:
  1. Monitorear el flujo peatonal en las calles perimetrales y senderos de la plaza durante 2 minutos.
- **Criterio de Aceptación**:
  - Mínimo 10 peatones circulando simultáneamente.
  - Exhiben 4 comportamientos diferenciados: transeúnte de calle, caminante circular de plaza, comensal hacia el restaurante y descanso en bancas.
  - No se superponen torpemente ni atraviesan paredes/pircas.
- **Captura requerida**: `caso_13_peatones_plaza.png`

---

### Caso 2.6 — Vegetación Patrimonial: Pimientos Llorones y Buganvilias
- **Tarjetas**: `VDC-CITY-001`, Regla Canónica de Arte 8
- **Componentes**: `decor_arbol_pimiento.png`, `decor_planter_bougainvillea.png`
- **Procedimiento**:
  1. Acercar la cámara a los árboles de pimiento en la plaza.
- **Criterio de Aceptación**:
  - Tronco nudoso volumétrico con textura leñosa profunda y raíces ancladas al suelo.
  - Copa asimétrica llorona con racimos péndulos de pimienta rosa (bayas 3D con destello especular).
  - Cero elipses geométricas o formas planas tipo placeholder.
- **Captura requerida**: `caso_14_pimiento_patrimonial.png`

---

## Bloque 3: Teléfono de la Villa y Servicios Digitales

### Caso 3.1 — Nitidez y Encuadre del Teléfono
- **Tarjetas**: `VDC-PHONE-002`, `VDC-UAT-002`
- **Componentes**: `PhoneUIController.cs`, Canvas de Teléfono
- **Procedimiento**:
  1. Abrir la app del Teléfono de la Villa mediante el acceso del HUD o tecla asignada.
- **Criterio de Aceptación**:
  - El teléfono se muestra nítido en el lateral o centro de la pantalla, respetando proporciones modernas de smartphone.
  - Los iconos de apps (Mercado, Contactos, Banco, Ajustes) tienen píxeles definidos sin artefactos de compresión borrosos.
- **Captura requerida**: `caso_15_telefono_interfaz.png`

---

### Caso 3.2 — Aislamiento de Scroll de Rueda
- **Tarjetas**: `VDC-UI-001`, `VDC-UAT-003`
- **Componentes**: `PhoneUIController.cs`, `CameraController2D.cs`
- **Procedimiento**:
  1. Con el teléfono abierto, posicionar el cursor sobre la lista de productos o mensajes.
  2. Girar la rueda del ratón hacia arriba y hacia abajo rápidamente.
- **Criterio de Aceptación**:
  - La lista del teléfono se desplaza suavemente.
  - **La cámara del restaurante NO realiza zoom**.
  - Al mover el cursor fuera de la pantalla del teléfono, la rueda vuelve a operar el zoom de cámara normalmente.
- **Captura requerida**: `caso_16_telefono_scroll.png`

---

### Caso 3.3 — Sincronización de Reloj del Teléfono
- **Tarjetas**: `VDC-PHONE-002`, `VDC-UAT-013`
- **Componentes**: `PhoneUIController.cs`, `WorldClockManager.cs`
- **Procedimiento**:
  1. Comparar la hora que marca la barra de estado superior del teléfono con el reloj principal del HUD.
- **Criterio de Aceptación**:
  - Ambas lecturas coinciden con precisión de minutos.
  - Si en el mundo es de tarde (18:45), el teléfono muestra 18:45.
- **Captura requerida**: `caso_17_telefono_reloj_sync.png`

---

### Caso 3.4 — Tienda Móvil y Transacciones Seguras
- **Tarjetas**: `VDC-PHONE-002`, `VDC-UAT-043`, `VDC-UAT-049`
- **Componentes**: `PhoneShopService.cs`
- **Procedimiento**:
  1. Abrir la app de mercado en el teléfono y comprar un insumo (ej. saco de papas o harina).
- **Criterio de Aceptación**:
  - El costo en oro se deduce atómicamente.
  - El ítem se deposita correctamente en el inventario/despensa.
  - No aparecen ítems descompuestos o corruptos disponibles para la venta.
- **Captura requerida**: `caso_18_telefono_compra.png`

---

## Bloque 4: Cocina, Recetario y Estaciones

### Caso 4.1 — Botón de Cierre 'X' en Estaciones de Cocina
- **Tarjetas**: `VDC-UI-001`, `VDC-UAT-001`
- **Componentes**: `CookStationUI.cs`, `KitchenUI.cs`
- **Procedimiento**:
  1. Interactuar con cualquier estación (fogón, parrilla, mesón de corte).
  2. Observar la esquina superior del panel emergente.
- **Criterio de Aceptación**:
  - Existe un botón circular o cuadrado con una 'X' roja/madera claramente visible.
  - Al hacer clic o presionar `Escape`, el panel se cierra de inmediato sin alterar el estado de cocción en curso.
- **Captura requerida**: `caso_19_cocina_boton_x.png`

---

### Caso 4.2 — Menú de Recetas sin Superposiciones
- **Tarjetas**: `VDC-UI-001`, `VDC-RECIPES-001`, `VDC-UAT-004`
- **Componentes**: `RecipeBookUI.cs`, `RecipeCardUI.cs`
- **Procedimiento**:
  1. Abrir el libro de recetas completo.
  2. Probar con recetas de 1 ingrediente y recetas complejas de 4 ingredientes.
- **Criterio de Aceptación**:
  - Los nombres, tiempos de cocción, iconos de ingredientes y botones ("Cocinar") tienen márgenes independientes.
  - Cero textos solapados en 16:9 ni en 20:9 móvil.
- **Captura requerida**: `caso_20_recetario_layout.png`

---

### Caso 4.3 — Segregación de Recetas Disponibles vs Bloqueadas
- **Tarjetas**: `VDC-RECIPES-001`, `VDC-UAT-005`
- **Procedimiento**:
  1. Revisar la pestaña de recetas operativas en la cocina.
- **Criterio de Aceptación**:
  - Las recetas que se pueden preparar ahora aparecen activas en color pleno.
  - Las recetas bloqueadas por nivel o ingredientes faltantes se muestran en escala de grises con candado y tooltip explicativo, sin entorpecer el flujo de trabajo rápido.
- **Captura requerida**: `caso_21_recetas_bloqueadas.png`

---

### Caso 4.4 — Opacidad y Sorting del Horno Profesional
- **Tarjetas**: `VDC-BUILD-001`, `VDC-UAT-030`
- **Componentes**: `station_stove_pro.png`, `CookingStation.cs`
- **Procedimiento**:
  1. Inspeccionar el horno profesional sobre el suelo del restaurante tanto en estado inactivo como cocinando a fuego vivo.
- **Criterio de Aceptación**:
  - La chapa metálica y el vidrio del horno son 100% opacos.
  - **No se transparentan las baldosas del suelo a través del cuerpo del horno**.
  - Al encenderse la llama, se ve el resplandor cálido interior con el sorting de capas correcto.
- **Captura requerida**: `caso_22_horno_opacidad.png`

---

### Caso 4.5 — Calidad Culinaria Canónica: Completo Italiano y Platos Típicos
- **Tarjetas**: Regla Canónica de Arte 7, `rec_completo_italiano.png`
- **Componentes**: `Assets/_Projet/Art/Food/InUse/PreparedDishes/`
- **Procedimiento**:
  1. Observar los platos preparados servidos sobre las mesas o en la barra de entrega.
- **Criterio de Aceptación**:
  - Perspectiva isométrica 3/4 en canvas de 64x64 px.
  - Presentación tradicional chilena: canastilla con papel a cuadros para completos/sándwiches; paila de greda para cazuelas/pasteles de choclo; tabla de madera para carnes.
  - Textura rica con medios tonos, vapor ascendente y brillo especular.
- **Captura requerida**: `caso_23_calidad_comida_3d.png`

---

## Bloque 5: Personajes, Clientes y Ayudantes

### Caso 5.1 — Ausencia de Halos Blancos y Contornos Limpios
- **Tarjetas**: `VDC-QA-AMBIENT-001`, `VDC-UAT-025`
- **Procedimiento**:
  1. Situar a un personaje comensal y a un chef sobre un piso oscuro (madera oscura) y sobre un piso claro (vereda beige).
  2. Hacer zoom máximo con la cámara ortográfica.
- **Criterio de Aceptación**:
  - El contorno exterior del sprite no tiene píxeles residuales blancos, grises ni semitransparentes producto de un mal recorte alfa.
- **Captura requerida**: `caso_24_sprites_sin_halos.png`

---

### Caso 5.2 — Opacidad de Sprites y Sombras de Contacto
- **Tarjetas**: `VDC-QA-AMBIENT-001`, `VDC-UAT-024`
- **Procedimiento**:
  1. Observar a los personajes caminando y sentados.
- **Criterio de Aceptación**:
  - El torso, rostro y extremidades son completamente opacos (alfa = 1.0).
  - En la base de los pies se proyecta una sombra elíptica suave de contacto con el suelo.
- **Captura requerida**: `caso_25_personajes_opacos_sombra.png`

---

### Caso 5.3 — Ciclo de Caminata y Anclaje al Suelo
- **Tarjetas**: `VDC-QA-AMBIENT-001`, `VDC-UAT-027`
- **Procedimiento**:
  1. Seguir el movimiento del jugador y de los clientes en las 4 direcciones cardinales (Sur, Norte, Este, Oeste).
- **Criterio de Aceptación**:
  - Los pies tocan la línea de suelo sin saltos de pivote en el eje Y.
  - La cabeza se mantiene a altura erguida y consistente durante la animación.
- **Captura requerida**: `caso_26_caminata_pivotes.png`

---

### Caso 5.4 — Ciclo de Vida del Comensal: Entrada, Consumo y Salida
- **Tarjetas**: `VDC-G1-001`, `VDC-UAT-020`
- **Componentes**: `CustomerController.cs`, `CustomerManager.cs`
- **Procedimiento**:
  1. Abrir el restaurante e inspeccionar la llegada de un cliente desde la calle.
- **Criterio de Aceptación**:
  - El cliente nace en el exterior y camina hacia la entrada (no hace spawn de la nada dentro del restaurante).
  - La puerta se abre, el cliente pasa, busca una mesa libre con silla disponible y toma asiento.
  - Genera su pedido con burbuja contextual de diálogo. Al recibir su plato, come, deja dinero de propina y se retira caminando hacia la salida.
- **Captura requerida**: `caso_27_ciclo_cliente_completo.png`

---

### Caso 5.5 — Ayudante del Restaurante (Helper Friend Canónico)
- **Tarjetas**: Regla Canónica 4.5, `Chapter04_HelperFriend.cs`
- **Componentes**: `WorkerController.cs`, `WorkerManager.cs`
- **Procedimiento**:
  1. Contratar o activar al ayudante de cocina.
- **Criterio de Aceptación**:
  - El ayudante es un personaje legítimo del elenco de amigos (`Assets/_Projet/Art/Characters/Friends/`) vestido con uniforme de chef.
  - No es un muñeco dummy genérico sin texturas.
  - Realiza tareas de transporte de platos y asistencia respetando las rutas de la grilla.
- **Captura requerida**: `caso_28_ayudante_chef.png`

---

## Bloque 6: Modo Construcción, Grilla y Mobiliario

### Caso 6.1 — Previsualización Fantasma (Ghost) a Escala 1:1
- **Tarjetas**: `VDC-BUILD-001`, `VDC-UAT-032`
- **Componentes**: `BuildManager.cs`, `GridManager.cs`
- **Procedimiento**:
  1. Entrar al modo construcción y seleccionar un mueble (ej. mesa o silla).
  2. Mover el cursor arrastrando la previsualización semitransparente (ghost) sobre la grilla.
  3. Hacer clic para colocar el objeto.
- **Criterio de Aceptación**:
  - La escala del ghost mientras flota en la mano es **idéntica (ratio 1:1)** a la escala del objeto colocado final.
  - No hay encogimiento ni salto brusco de tamaño al soltarlo.
- **Captura requerida**: `caso_29_build_ghost_escala.png`

---

### Caso 6.2 — Rotación Multidireccional 2D sin Inversión Z
- **Tarjetas**: Regla Canónica 4.7, `VDC-BUILD-001`
- **Componentes**: `GridObject.cs`, `FurnitureSO.cs`
- **Procedimiento**:
  1. Seleccionar un mueble y presionar el botón o tecla de rotación (`R`).
  2. Observar las 4 orientaciones (0° Sur, 90° Este, 180° Norte, 270° Oeste).
- **Criterio de Aceptación**:
  - El mueble cambia su sprite activo entre frente (`spriteFront`), perfil (`spriteSideRight`) y espalda (`spriteBack`).
  - La rotación del transform se mantiene en `Quaternion.identity` (`0, 0, 0`).
  - El objeto **NO se pone patas arriba** ni hace flotar su sombra.
- **Captura requerida**: `caso_30_rotacion_muebles_2d.png`

---

### Caso 6.3 — Auto-Facing Inteligente de Sillas a Mesas
- **Tarjetas**: Regla Canónica 4.6 y 4.7
- **Componentes**: `Table.cs`, `Chair.cs`
- **Procedimiento**:
  1. Colocar una mesa de comedor de 2x2 casillas.
  2. Colocar 4 sillas alrededor de su perímetro: Norte, Sur, Este y Oeste.
- **Criterio de Aceptación**:
  - La silla al Sur se orienta de espaldas a la cámara mirando hacia la mesa.
  - La silla al Norte mira de frente hacia el Sur.
  - Las sillas laterales adoptan el perfil correspondiente mirando hacia la mesa.
- **Captura requerida**: `caso_31_sillas_auto_facing.png`

---

## Bloque 7: Cartera de Historia y Progresión

### Caso 7.1 — Libro de la Villa y Álbum de Recuerdos
- **Tarjetas**: `VDC-ATR-011`, `VDC-ATR-013`
- **Componentes**: `NotebookService.cs`, `AlbumService.cs`
- **Procedimiento**:
  1. Abrir el Libro de la Villa desde el HUD del restaurante.
- **Criterio de Aceptación**:
  - Se visualizan las pestañas de momentos especiales, fichas de clientes habituales y logros desbloqueados.
  - Cada momento registrado muestra fecha, cliente y miniatura fotográfica.
- **Captura requerida**: `caso_32_libro_villa_album.png`

---

### Caso 7.2 — Especial del Día y Mise en Place
- **Tarjetas**: `VDC-ATR-019`, `VDC-ATR-021`
- **Componentes**: `ChefSpecialService.cs`, `MiseEnPlacePlanner.cs`
- **Procedimiento**:
  1. Revisar la pizarra exterior del restaurante antes de abrir el turno.
- **Criterio de Aceptación**:
  - La pizarra exhibe el "Especial del Día" seleccionado con bonificación de propinas.
  - Las estaciones de preparación previa (*mise en place*) permiten tener ingredientes precortados listos para agilizar el servicio.
- **Captura requerida**: `caso_33_especial_dia_pizarra.png`

---

### Caso 7.3 — Calendario Estacional y Eventos del Valle
- **Tarjetas**: `VDC-ATR-028`
- **Componentes**: `SeasonManager.cs`, `WorldClockManager.cs`
- **Procedimiento**:
  1. Consultar el calendario de la villa.
- **Criterio de Aceptación**:
  - Muestra la estación activa del Valle de Elqui (Vendimia, Temporada Estival, Floración, etc.).
  - Los eventos aplican modificadores visuales y de afluencia acordes al lore.
- **Captura requerida**: `caso_34_calendario_estacional.png`

---

## Bloque 8: Checklist de Registro y Certificación Final

| Nº | Código de Prueba | Componente Principal | Estado | Captura Asociada | Notas de Observación |
|:---:|---|---|:---:|---|---|
| 01 | **Caso 1.1** | Menú Principal Ribbon Inset | `[ ]` | `caso_01_main_menu.png` | |
| 02 | **Caso 1.2** | HUD Superior Pausa Despejado | `[ ]` | `caso_02_hud_pausa.png` | |
| 03 | **Caso 1.3** | Modal Pausa Centrado Cozy | `[ ]` | `caso_03_modal_pausa.png` | |
| 04 | **Caso 1.4** | Frenesí Banner Solo Overlay | `[ ]` | `caso_04_frenesi_banner.png` | |
| 05 | **Caso 1.5** | Escala Cocina Armónica PPU 32 | `[ ]` | `caso_05_escala_cocina.png` | |
| 06 | **Caso 1.6** | Variedad Mobiliario Starter | `[ ]` | `caso_06_variedad_mesas.png` | |
| 07 | **Caso 1.7** | Puerta Proximidad 2.2m | `[ ]` | `caso_07_puerta_proximidad.png` | |
| 08 | **Caso 1.8** | Tutorial Novela Visual + Flecha | `[ ]` | `caso_08_tutorial_dialogo_flecha.png` | |
| 09 | **Caso 2.1** | Plaza Mistral y Veredas Elqui | `[ ]` | `caso_09_plaza_mistral.png` | |
| 10 | **Caso 2.2** | 17 Hitos Torre Bauer/Memorial | `[ ]` | `caso_10_hitos_vicuna.png` | |
| 11 | **Caso 2.3** | Ciclo Atmosférico Día/Noche | `[ ]` | `caso_11_ciclo_dia_noche.png` | |
| 12 | **Caso 2.4** | Faroles Light2D Nocturna | `[ ]` | `caso_12_faroles_nocturnos.png` | |
| 13 | **Caso 2.5** | Peatones Plaza 4 Comportamientos | `[ ]` | `caso_13_peatones_plaza.png` | |
| 14 | **Caso 2.6** | Pimientos Llorones Patrimoniales | `[ ]` | `caso_14_pimiento_patrimonial.png` | |
| 15 | **Caso 3.1** | Teléfono Móvil Resolución Nítida | `[ ]` | `caso_15_telefono_interfaz.png` | |
| 16 | **Caso 3.2** | Teléfono Aislamiento Rueda Zoom | `[ ]` | `caso_16_telefono_scroll.png` | |
| 17 | **Caso 3.3** | Sincronización Reloj Teléfono | `[ ]` | `caso_17_telefono_reloj_sync.png` | |
| 18 | **Caso 3.4** | Mercado Móvil y Transacción Segura | `[ ]` | `caso_18_telefono_compra.png` | |
| 19 | **Caso 4.1** | Botón Cierre 'X' Cocina | `[ ]` | `caso_19_cocina_boton_x.png` | |
| 20 | **Caso 4.2** | Recetario sin Solapamientos | `[ ]` | `caso_20_recetario_layout.png` | |
| 21 | **Caso 4.3** | Recetas Disponibles vs Candado | `[ ]` | `caso_21_recetas_bloqueadas.png` | |
| 22 | **Caso 4.4** | Horno Opaco sin Transparencias | `[ ]` | `caso_22_horno_opacidad.png` | |
| 23 | **Caso 4.5** | Calidad Culinaria Completo Italiano | `[ ]` | `caso_23_calidad_comida_3d.png` | |
| 24 | **Caso 5.1** | Sprites sin Halos Blancos | `[ ]` | `caso_24_sprites_sin_halos.png` | |
| 25 | **Caso 5.2** | Opacidad 100% y Sombra Contacto | `[ ]` | `caso_25_personajes_opacos_sombra.png` | |
| 26 | **Caso 5.3** | Caminata sin Saltos de Altura | `[ ]` | `caso_26_caminata_pivotes.png` | |
| 27 | **Caso 5.4** | Flujo Spawn Exterior → Comedor | `[ ]` | `caso_27_ciclo_cliente_completo.png` | |
| 28 | **Caso 5.5** | Ayudante de Cocina Friend Real | `[ ]` | `caso_28_ayudante_chef.png` | |
| 29 | **Caso 6.1** | Ghost Construcción Escala 1:1 | `[ ]` | `caso_29_build_ghost_escala.png` | |
| 30 | **Caso 6.2** | Rotación 2D sin Flip Z | `[ ]` | `caso_30_rotacion_muebles_2d.png` | |
| 31 | **Caso 6.3** | Sillas Auto-Facing a Centro Mesa | `[ ]` | `caso_31_sillas_auto_facing.png` | |
| 32 | **Caso 7.1** | Libro de la Villa y Álbum | `[ ]` | `caso_32_libro_villa_album.png` | |
| 33 | **Caso 7.2** | Especial del Día en Pizarra | `[ ]` | `caso_33_especial_dia_pizarra.png` | |
| 34 | **Caso 7.3** | Calendario Estacional del Elqui | `[ ]` | `caso_34_calendario_estacional.png` | |

---

> **Firma y Validación de Release**:
> - Evaluador: `___________________________`
> - Fecha de Evaluación: `____ / ____ / 2026`
> - Dictamen Final: `[  ] APROBADO PARA RELEASE 1.0`  /  `[  ] REQUIERE CORRECCIONES`
