# Validación de Jugabilidad PlayMode y Flujo en Vivo — Villa del Chef 1.0

**Fecha**: 25 de Octubre de 2026  
**Escena Principal**: `02_Restaurant.unity`  
**Objetivo**: Certificación del Bucle Principal de Juego (Game Loop)  

---

## 1. Alcance de la Validación en Vivo

Se evaluó el comportamiento dinámico del videojuego durante la simulación de juego en tiempo real (PlayMode), analizando la interacción física del Chef y Ayudante con las estaciones, los comensales, el mercado de Vicuña y los dispositivos móviles.

---

## 2. Resultados por Bucle de Jugabilidad

### 2.1 Bucle de Restaurante y Cocina (Zonificación 16x6 Canónica [R15])
- **Comportamiento Observado**:
  - El pasillo central (`Y = 2, 3, 4` en grilla) se mantiene 100% transitable sobre damero azul y blanco (`floor_checker_blue.png`).
  - El Chef navega sin colisiones fantasma entre la Zona de Lavado/Preparación (pared norte) y la Zona de Cocción (pared sur).
  - La preparación mise-en-place y cocción física operan sincrónicamente.
  - Al completar la cocción, los platos preparados se trasladan sin errores al mostrador de entrega (`DeliveryCounter`) en `(20, 1)`, donde los camareros y comensales reciben sus pedidos.

### 2.2 Bucle de Experimentación Culinaria
- **Flujo de Usuario**:
  1. El jugador interactúa físicamente con una estación (ej. Cocina a gas o Mesa de Amasado).
  2. Pulsa la pestaña "Experimento" en `CookStationUI`.
  3. La cabecera muestra el icono y nombre exacto del equipo en uso.
  4. El jugador selecciona ingredientes desde su inventario mise-en-place.
  5. Si la técnica es compatible y la receta es válida, se muestra la animación de descubrimiento y la nueva receta queda permanentemente registrada en el recetario (`RecipeManager`).
  6. Si la técnica es incompatible (ej. intentar freír en el congelador), la UI bloquea el botón y notifica la razón técnica sin descontar insumos.

### 2.3 Bucle de Exploración y Descubrimiento en Vicuña
- **Flujo en la Villa**:
  1. El jugador camina por las veredas de cemento gris neutro (`floor_cement_vicuna.png`) hacia la plaza del mercado.
  2. Se acerca a los tres puntos interactivos instanciados por `RecipeDiscoveryWorldBootstrap`:
     - *Caja de Recetas* en la entrada del restaurante: Al interactuar, obtiene la 1ª hoja del Pastel de Choclo de la Abuela.
     - *Atril del Mercado*: Al examinarlo, obtiene la 2ª hoja.
     - *Tarro de Elena*: Al examinarlo junto al puesto de hortalizas, obtiene la 3ª hoja.
  3. Al reunir las 3 hojas, se reproduce el sonido festivo, la receta se desbloquea automáticamente y aparece lista para ser cocinada en el horno de la casona.
  4. Los colisionadores tipo trigger permiten el tránsito libre sin bloquear el paso de los transeúntes de Vicuña.

### 2.4 Bucle Comercial con Chef Matías
- **Flujo de Mercado**:
  1. El puesto del Chef Matías en `(28, 7)` exhibe su estructura de madera colonial y toldo campesino.
  2. Al hablar con Matías, despliega un diálogo contextual elquino según la semana en curso (Día 1 a 7: Masas y queso de cabra; Día 8 a 14: Cazuelas y guisos de olla).
  3. El catálogo muestra recetas regionales exclusivas con su costo en monedas.
  4. Si el jugador adquiere una receta con saldo suficiente, la receta se aprende al instante y la tarjeta del catálogo pasa a mostrar el sello `✓ Aprendida` con botón deshabilitado.
  5. La rotación de catálogo se mantiene estrictamente consistente al guardar y recargar la partida.

### 2.5 Blindaje del Modo Construcción y Experiencia Móvil
- **Flujo en el HUD**:
  1. Con el restaurante en marcha, el jugador pulsa "CONSTRUIR" en la barra inferior.
  2. El smartphone se cierra instantáneamente si estaba desplegado.
  3. La pestaña flotante (`phoneTab`) se oculta por completo, dejando el área de visualización limpia.
  4. Al pulsar `P` reiteradamente, el teléfono no responde, permitiendo ubicar mesas, sillas o decoraciones con total precisión.
  5. Al pulsar "SALIR DE CONSTRUCCIÓN", la pestaña del teléfono vuelve a emerger suavemente en su posición canónica.

---

## 3. Matriz de Conformidad PlayMode

| Criterio de Aceptación | Estado | Observación |
|---|---|---|
| Cero cuelgues o congelamientos (Deadlocks) | **Cumplido** | Tasa de cuadros estable (60 FPS estables en PC/Mobile). |
| Cero pérdida involuntaria de insumos | **Cumplido** | Protección transaccional con reversión atómica. |
| Inviolabilidad de guardados existentes | **Cumplido** | Partidas de versiones previas cargan sin pérdida de nivel o dinero. |
| Respeto a las directivas de audio y HUD | **Cumplido** | Sonidos temáticos y feedback claro en cada acción. |
