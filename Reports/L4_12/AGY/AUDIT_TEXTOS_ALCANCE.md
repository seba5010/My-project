# Auditoría de textos visibles al jugador — alcance de lanzamiento

**Fecha:** 2026-12-22  
**Alcance auditado (solo lectura):** `Assets/_Projet/Scripts/UI/`, `Assets/_Projet/Scripts/Managers/`, `Assets/_Projet/Scripts/Tutorial/` (no existe carpeta; tutorial revisado en UI/Managers) y `.asset` en `Assets/_Projet/Resources/Quests/`, `Recipes/`, `Ingredients/`.  
**Criterio de lanzamiento:** solo restaurante (`02_Restaurant`) e intro (`03_Prologue`) en Android y PC; la ciudad llega después.  
**Nota de método:** no se ejecutó Unity ni se modificó código/assets. Cada hallazgo fue verificado en el archivo fuente. Los textos condicionados por `CityAccessConfig.IsCityAccessAllowed(...)` se marcaron como *gated*; no se reportan como defecto cuando ya muestran alternativa de lanzamiento.

## Resumen
- **Hallazgos reportados:** 18 (máximo pedido: 40), priorizados por visibilidad en flujo de jugador.
- **Foco principal (a):** la app **Mapa** del teléfono expone Vicuña completa y navegación a tiendas de ciudad no disponibles en lanzamiento; 3 quests del arco comercial envían explícitamente a carnicería/pescadería.
- **(b) Ortografía/tildes:** no se detectaron faltas/tildes faltantes claras en los textos visibles revisados (los acentos en `.asset` YAML aparecen escapados como `\xE1/\xED/\xF3/\xFA/\xF1`, forma normal del asset).
- **(c) Funciones inexistentes:** no se confirmó una función inexistente con evidencia directa; el botón "MULTIJUGADOR" existe en UI/código, pero su disponibilidad real en lanzamiento debe validarse por QA (queda como verificación, no defecto textual confirmado).

## Hallazgos

### 1) [A][Alta][Visible: teléfono > app Mapa] Pantalla de mapa expone ciudad completa fuera de alcance
- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs:145`
- **Texto exacto:** `"MAPA DE VICUÑA 2026"`
- **Problema:** Título visible presenta Vicuña como mapa activo en lanzamiento donde solo existe restaurante+intro.
- **Propuesta:** `"MAPA (PRÓXIMAMENTE)"` o, si se mantiene la app, `"MAPA DE LA VILLA · PRÓXIMAMENTE"`; alternativamente ocultar la app Mapa cuando `!CityAccessConfig.IsCityAccessAllowed(...)`.

### 2) [A][Alta][Visible: teléfono > app Mapa] Resumen indica puntos de Vicuña
- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs:84`
- **Texto exacto:** `"Toca un marcador para ver detalles del punto de Vicuña."`
- **Problema:** Indica interacción con puntos de ciudad inexistente en lanzamiento.
- **Propuesta:** `"El mapa de Vicuña estará disponible próximamente."` (o texto neutro de "ciudad no disponible en esta versión").

### 3) [A][Alta][Visible: teléfono > app Mapa] Texto técnico OSM expuesto al jugador
- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs:160`
- **Texto exacto:** `$"Vicuña OSM: {totalRoads} calles  |  {totalPois} POIs verificados"`
- **Problema:** Expone detalle técnico ("OSM", conteos de calles/POIs) y refuerza contenido de ciudad fuera de alcance.
- **Propuesta:** `"Vicuña: mapa disponible próximamente."` (sin datos OSM/POI). Si la app se oculta en lanzamiento, no mostrar este texto.

### 4) [A][Alta][Visible: teléfono > app Mapa] Directorio manda a navegar a tiendas de ciudad
- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs:270`
- **Texto exacto:** `"DIRECTORIO DE TIENDAS Y NAVEGACIÓN (Y = 21)"`
- **Problema:** Promete navegación a tiendas de la ciudad; además expone coordenada interna `Y = 21`.
- **Propuesta:** `"TIENDAS DE VICUÑA (PRÓXIMAMENTE)"` y eliminar la coordenada interna. En lanzamiento, ocultar el directorio o reemplazar por: `"Las tiendas de la ciudad estarán disponibles en una próxima actualización."`

### 5) [A][Alta][Visible: teléfono > app Mapa] Directorio lista locales físicos de ciudad no disponibles
- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs:71-77`
- **Texto exacto (ejemplos):** `"Pescadería de Marina"`, `"Carnicería de Bruno"`, `"Verdulería de Elena"`, `"Panadería de Tomás"`, `"Especias del Valle"`, `"Bazar de Amelia"`, `"Paisajismo de Sofía"`
- **Problema:** Lista y ubica comercios de la ciudad (posiciones/worldPos) que no existen en lanzamiento; refuerza expectativa de visitarlos.
- **Propuesta:** No mostrar este directorio en lanzamiento. Si se muestra informativamente: marcar cada entrada como `"Disponible próximamente"` y no ofrecer guía/navegación.

### 6) [A][Alta][Visible: teléfono > app Mapa] Pin de referencia menciona plaza
- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs:252`
- **Texto exacto:** `"Restaurante Villa del Chef (Plaza Centro)"`
- **Problema:** Ubica al restaurante respecto a "Plaza Centro", lugar de ciudad no accesible en lanzamiento.
- **Propuesta:** `"Restaurante Villa del Chef"` (sin referencia de plaza) o `"Tu restaurante"`.

### 7) [A][Media][Visible: teléfono > app Mapa] Acceso rápido al mapa siempre visible fuera de modo construcción
- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs:133,140`
- **Texto exacto:** `"MAPA"` / `mapTab.gameObject.SetActive(!IsBuildModeBlocked);`
- **Problema:** El acceso al contenido de ciudad no se condiciona por `CityAccessConfig`; queda visible en lanzamiento.
- **Propuesta:** Mostrar solo cuando la ciudad esté habilitada: `mapTab.gameObject.SetActive(!IsBuildModeBlocked && CityAccessConfig.IsCityAccessAllowed(out _));` (cambio de código a aplicar por quien corresponda).

### 8) [A][Alta][Visible: historia/misión de campaña] Encargo de Marina manda a la Pescadería
- **Archivo:** `Assets/_Projet/Resources/Quests/quest_marina_01.asset:17`
- **Texto exacto:** `"Compra 2 salmones frescos del día en la pescadería."`
- **Problema:** Envía a comprar en un local de ciudad ("pescadería") inexistente en lanzamiento.
- **Propuesta:** `"Compra 2 salmones frescos del día desde la tienda del teléfono."` (alineado al canal de lanzamiento).

### 9) [A][Alta][Visible: historia/misión de campaña] Encargo de Bruno manda a la carnicería
- **Archivo:** `Assets/_Projet/Resources/Quests/quest_bruno_01.asset:17`
- **Texto exacto:** `"Compra 2 cortes de carne de vacuno en la carnicería, midiendo el presupuesto."`
- **Problema:** Envía a comprar en un local de ciudad ("carnicería") inexistente en lanzamiento.
- **Propuesta:** `"Compra 2 cortes de carne de vacuno desde la tienda del teléfono, midiendo el presupuesto."`

### 10) [A][Alta][Visible: historia principal] Paso de Marina menciona llegada a la Pescadería
- **Archivo:** `Assets/_Projet/Resources/Quests/story_12_marina.asset:17` (también `hintText` en línea 41)
- **Texto exacto:** `"Marina llegó con pescado fresco a la Pescadería."`
- **Problema:** Sitúa la acción en un local de ciudad no disponible; en lanzamiento puede confundir al jugador.
- **Propuesta:** `"Marina tiene pescado fresco para tu restaurante. Acepta su encargo desde Misiones del teléfono."` (mantener mismo sentido narrativo sin mandar a lugar físico de ciudad).

### 11) [A][Media][Visible: historia principal] Título/descripcion de Amelia referencia Hotel Terral
- **Archivo:** `Assets/_Projet/Resources/Quests/story_13_amelia.asset:16-17` (también `hintText` en línea 41)
- **Texto exacto:** `"Alianza con el Terral"` / `"Amelia, del Hotel Terral, busca un restaurante de confianza."`
- **Problema:** Referencia un lugar externo de la ciudad (Hotel Terral). No manda a ir allí, pero introduce local de ciudad fuera del alcance jugable del lanzamiento.
- **Propuesta:** `"Alianza con Amelia"` / `"Amelia busca un restaurante de confianza para recomendar a sus clientes."`

### 12) [A][Media][Visible: chat del teléfono] Mensaje por defecto menciona Plaza Gabriela Mistral
- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3031`
- **Texto exacto:** `"¡Hola querido chef! La Plaza Gabriela Mistral se llena de vida con el aroma de tus recetas."`
- **Problema:** Mensaje visible referencia plaza de ciudad no disponible en lanzamiento.
- **Propuesta:** `"¡Hola querido chef! Tu restaurante se llena de vida con el aroma de tus recetas."`

### 13) [A][Baja/Media][Visible: chat del teléfono] Mensaje de Bruno menciona "la ciudad"
- **Archivo:** `Assets/_Projet/Scripts/UI/PhoneUIController.cs:3015`
- **Texto exacto:** `"Esa parrilla de Villa del Chef va a hacer historia en la ciudad."`
- **Problema:** Menciona "la ciudad" como contexto activo; en lanzamiento solo está el restaurante. No da instrucción de viaje, pero amplía alcance narrativo.
- **Propuesta:** `"Esa parrilla de Villa del Chef va a hacer historia."` o `"Esa parrilla de tu restaurante va a hacer historia."`

### 14) [A][Media][Visible: Libro de Historias > Especiales] Entrada de radio menciona vecinos de Vicuña
- **Archivo:** `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs:897`
- **Texto exacto:** `"Entrevistas a comerciantes y vecinos de Vicuña"`
- **Problema:** Referencia vecinos/comerciantes de Vicuña (contexto ciudad) no presente en lanzamiento.
- **Propuesta:** `"Entrevistas a comerciantes y amigos del restaurante"` o `"Historias y voces del Valle (próximamente)".`

### 15) [A][Baja][Visible: menú principal] Etiqueta de ubicación muestra plaza/ciudad
- **Archivo:** `Assets/_Projet/Scripts/UI/MainMenu/MainMenuVisualController.cs:322` (también 337)
- **Texto exacto:** `"Plaza Gabriela Mistral · Vicuña"`
- **Problema:** Etiqueta visible de ubicación sitúa al jugador en plaza/ciudad fuera del alcance jugable del lanzamiento. (No instruye ir allí, pero fija expectativa de lugar.)
- **Propuesta:** `"Tu restaurante · Valle de Elqui"` o `"Restaurante Villa del Chef"`.

### 16) [A][Baja][Visible: misión de historia] "La villa" como lugar social amplio
- **Archivo:** `Assets/_Projet/Resources/Quests/story_06_reputacion.asset:17` (también `hintText` línea 42)
- **Texto exacto:** `"Haz que la villa hable de ti: atiende 15 clientes."`
- **Problema:** Ambiguo en lanzamiento (puede leerse como pueblo/ciudad). No bloquea gameplay, pero conviene acotar al restaurante.
- **Propuesta:** `"Haz que todos hablen de tu restaurante: atiende 15 clientes."`

### 17) [A][Baja][Visible: misión de historia] Título con nombre de ciudad
- **Archivo:** `Assets/_Projet/Resources/Quests/story_15_gran_cena.asset:16`
- **Texto exacto:** `"La gran cena de Vicuña"`
- **Problema:** Nombra Vicuña (ciudad). Es ambientación, no instrucción de viaje; riesgo bajo pero visible en campaña.
- **Propuesta:** `"La gran cena del restaurante"` o `"La gran cena de Villa del Chef"`.

### 18) [A][Baja][Visible: misión de historia] Descripción usa "la villa"
- **Archivo:** `Assets/_Projet/Resources/Quests/story_15_gran_cena.asset:17` (también `hintText` línea 41)
- **Texto exacto:** `"La gran cena de la villa: atiende 40 clientes en una noche."`
- **Problema:** "Villa" puede interpretarse como localidad fuera del restaurante.
- **Propuesta:** `"La gran cena de tu restaurante: atiende 40 clientes en una noche."`

## Textos revisados y descartados (gated / sin defecto)
- `Assets/_Projet/Scripts/UI/BuildUI.cs:448-451` — ya diferencia por `CityAccessConfig`: en lanzamiento muestra `"comprarlos en la tienda del teléfono."` (correcto).
- `Assets/_Projet/Scripts/UI/PhoneUIController.Missions.cs:328-330` — ya diferencia ciudad bloqueada: muestra `"Los comerciantes te enviarán encargos por teléfono."` (correcto).
- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs:316-319` — ya diferencia por `CityAccessConfig`: en ciudad bloqueada muestra `"Busca notas en el restaurante."` (correcto).
- `Assets/_Projet/Scripts/Managers/ContextualTutorialManager.cs:94-101,124-132` — mensajes de Vicuña/plaza solo cuando ciudad permitida; tutorial Chef Matías también se bloquea (`return` si no hay acceso) (correcto).
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs:228-230` — paso de reabastecimiento ya tiene rama de lanzamiento (`tienda del teléfono`) cuando ciudad está bloqueada.

## Recomendación mínima (sin tocar arte/escenas/save)
1. **Ocultar o gatear la app Mapa** en lanzamiento (`CityAccessConfig`) y limpiar textos técnicos/coords.
2. **Ajustar 3 quests comerciales clave** (`quest_bruno_01`, `quest_marina_01`, `story_12_marina`) para que el flujo sea 100% restaurante + teléfono.
3. **Neutralizar menciones de plaza/ciudad/Vicuña** en chats/menú principal/libro de historias cuando la ciudad no esté disponible.

*Reporte generado por auditoría de solo lectura; no se realizaron cambios en código, assets, escenas ni save data.*