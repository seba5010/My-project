# 09 — Auditoría de Interfaz y Aplicaciones del Smartphone
**Proyecto**: Villa del Chef 1.0 (Windows PC)  
**Fecha**: 24 de Octubre de 2026  
**Área**: Interfaz de Usuario, HUD, Teléfono Inteligente y Comercio  

---

## 1. Disposición del HUD y Dock de Acciones [Regla R11]

El HUD del restaurante presenta una interfaz despejada y optimizada para resolución nativa y compatibilidad táctil/mouse:

- **Dock de Acciones**: Cuenta estrictamente con 3 botones de acceso directo:
  1. `CONSTRUIR`: Activa la cuadrícula y el catálogo de mobiliario (`BuildUI`).
  2. `INVENTARIO`: Despliega la despensa organizada por categorías de ingredientes y platos.
  3. `MISIONES`: Abre el registro de objetivos y misiones activas.
- **Prohibición de Botón Genérico "TIENDA"**: El botón genérico "TIENDA" en el HUD fue retirado y prohibido por redundante, canalizando el comercio a través de los dos medios oficiales del juego.
- **Acceso al Smartphone**: Ubicado en la esquina inferior derecha mediante una pestaña cápsula moderna (`phoneTab`), libre de solapamientos con el dock de acciones.

---

## 2. Los Dos Canales Oficiales de Comercio

Villa del Chef implementa dos modalidades de comercio diferenciadas que aportan variedad y profundidad:

### 2.1. Canal Físico: Comercio en la Plaza y Locales de la Villa
- Interacción cara a cara con puesteros y comerciantes (`MarketUI`, `VendorController`).
- Precios estándar de feria, disponibilidad sujeta al horario del reloj mundial (09:00 - 20:00) y diálogos con sabor local.

### 2.2. Canal Digital: App Tienda en el Smartphone (`PhoneUIController.ShowShop`)
- **Catálogo Digital Completo**: Filtrado por categorías semánticas: `Todos`, `Verduras`, `Carnes`, `Despensa`, `Condimentos`, `Procesados`.
- **Tarjeta Superior de Selección**: Muestra imagen grande del ingrediente, precio unitario en pesos chilenos, stock actual en despensa e indicador de cadena de frío.
- **Selector de Cantidades Rápido**: Botones dedicados `-`, `1`, `5`, `10`, `+` con límite seguro de 20 unidades por orden.
- **Modalidades de Despacho**:
  - *Directo (+25% de recargo)*: Despacho exprés que entrega de inmediato el stock en la despensa del restaurante.
  - *Paquete Buzón (+5🪙 tarifa plana)*: Despacho económico que tarda 120 segundos reales en llegar al buzón exterior del local.
- **Carrito Multilínea Transaccional (`PhoneCartService`)**:
  - Permite acumular compras de varios ingredientes distintos.
  - Al ejecutar `Checkout`, se procesa una única transacción atómica: valida saldo total, descuenta el dinero una sola vez, entrega los ítems y reproduce el sonido de monedas (`AudioManager.PlayCoin()`).
  - Ante cualquier fallo en la entrega, se ejecuta rollback completo del cobro.

---

## 3. Catálogo de Aplicaciones del Smartphone
1. **Tienda**: Compra digital y carrito multilínea con descuentos activos por milagros.
2. **Misiones**: Seguimiento de objetivos por pestañas ("En Curso", "Completadas", "Comerciantes") con cobro de recompensas.
3. **Libro Culinario**: Catálogo de recetas desbloqueadas, ingredientes requeridos, estaciones de cocción e insignias de maestría de 1 a 3 estrellas.
4. **Mensajería**: Diálogos con vecinos y pedidos especiales locales (100% offline).
5. **Radio Elqui**: Emisora local y reproductor de música ambiental offline, sin dependencias de streaming externo (Spotify/YouTube).

- Estado: **COMPLETO_VERIFICADO**.
