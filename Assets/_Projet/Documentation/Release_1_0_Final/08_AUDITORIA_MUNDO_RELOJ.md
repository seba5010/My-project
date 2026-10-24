# 08 — Auditoría de Mundo, Reloj y Ciclo de Iluminación
**Proyecto**: Villa del Chef 1.0 (Windows PC)  
**Fecha**: 24 de Octubre de 2026  
**Área**: Entorno, Iluminación, Horarios y Patrimonio de Vicuña  

---

## 1. Autoridad Única del Tiempo: `WorldClockManager`

El sistema de tiempo opera bajo un único reloj sincronizado que gobierna todos los subsistemas dependientes:

- **Evolución Temporal**: Tiempo transcurrido escalado a razón de minutos de juego por segundo real.
- **Transición de Medianoche**: A las `23:59:59` → `00:00:00`, se incrementa el contador de días (`dayCount++`) una sola vez y se emite `GameEvents.OnDayChanged`.
- **Horarios Comerciales**:
  - `08:00`: Despertar de la villa y apertura temprana de panaderías.
  - `09:00`: Apertura oficial de la feria de abastos y puestos de la plaza.
  - `13:00 - 15:00`: Hora punta de almuerzo en el restaurante.
  - `20:00`: Cierre paulatino de puestos ambulantes (lonas rústicas y persianas de madera colonial).
  - `21:00 - 23:30`: Servicio de cena bajo las estrellas y encendido de faroles públicos.
  - `00:00 - 06:00`: Penumbra nocturna, calma urbana y descanso.
- **Persistencia**: `hour`, `minute`, `day` y `season` se serializan en `SaveData.worldClock`, restaurándose exactamente en el mismo instante de la jornada al recargar.

---

## 2. Iluminación y Variantes Nocturnas

### 2.1. Regla Canónica de Iluminación de Cocina [Regla R10]
- **Prohibición de Halos Frontales**: Los electrodomésticos, fogones y mesones de cocina NUNCA son opacados, blanqueados o enturbiados por luces frontales o halos circulares.
- **Renderizado Detrás**: Todo resplandor ambiental se posiciona en capas inferiores (`sortingOrder = stationRenderer.sortingOrder - 1`), manteniendo el pixel art de la comida en preparación (`sortingOrder = 9/10`) y la interfaz 100% nítidos y legibles en todo momento.

### 2.2. Variantes Nocturnas en Fachadas y Puestos [Regla R9]
- **Sin Parches Negros**: Prohibición absoluta de cuadros negros o cajas planas para simular cierre o noche.
- **Tratamiento Quirúrgico**:
  - Fachadas residenciales: Ventanas con luz cálida interior filtrada (2400K, crema suave) mostrando carpintería original y cortinas en silueta.
  - Puestos de feria (`stall_*`): Estructura de madera intacta con lonas rústicas de arpillera cubriendo los cajones de mercadería.
  - Tiendas (`store_*`): Vitrinas y postigos de madera colonial cerrados respetando molduras y zócalos de adobe.

---

## 3. Escenarios y Entorno Patrimonial de Vicuña 2026
- **Hitos Patrimoniales Aprobados**:
  - *Torre Bauer*: Ícono histórico de madera roja de Vicuña preservado íntegramente.
  - *Memorial Gabriela Mistral*: Homenaje a la poetisa elquina en la Plaza de Armas.
  - *Árbol de Pimientos (`decor_arbol_pimiento.png`)*: Rediseño botánico de alta fidelidad (supersampling 4x, >2.400 colores únicos, tronco retorcido y follaje llorón en cascada con pimienta rosa 3D), superando holgadamente los estándares exigidos.
- Estado: **COMPLETO_VERIFICADO**.
