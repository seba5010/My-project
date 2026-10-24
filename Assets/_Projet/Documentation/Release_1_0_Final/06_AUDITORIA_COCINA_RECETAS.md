# 06 — Auditoría de Cocina, Recetas y Estaciones
**Proyecto**: Villa del Chef 1.0 (Windows PC)  
**Fecha**: 24 de Octubre de 2026  
**Área**: Sistema Culinario, Despensa y Mobiliario Modular  

---

## 1. Zonificación Canónica de Cocina 16×6 (Regla R15)

La cocina en `02_Restaurant.unity` y `KitchenLayoutPlan.cs` respeta estrictamente la cuadrícula modular de 16×6 casillas (`x: 8..23`, `y: 1..6`), manteniendo el corredor central 100% transitable para la IA del Chef y sus ayudantes:

| Zona | Casillas (Grid X, Y) | Equipamiento Canónico | Función en Gameplay |
|---|---|---|---|
| **Zona de Cocción (Sur)** | `x: 8..17, y: 1` | • Especiero bajo en (8,1)<br>• Cocina a gas (`stove_01`) [2x1] en (9,1)<br>• Freidora industrial (`station_freidora`) [1x1] en (11,1)<br>• Parrilla de hierro (`grill_01`) [2x1] en (12,1)<br>• Horno industrial (`station_horno_industrial`) [2x1] en (15,1)<br>• Horno a la piedra/leña (`station_horno`) [2x1] en (17,1) | Cocción térmica, frituras, horneado y asado. Cuenta con micro-animación de calor y fuego vivo en fondo. |
| **Zona de Emplatado / Despacho** | `x: 18..23, y: 1` | • Mesa con vajilla apilada en (19,1)<br>• Mostrador de entrega (`DeliveryCounter`) [3x1] en (20,1)<br>• Carro móvil rodante (`cart_service_wood_front`) en (22,1)<br>• Maceta decorativa en (23,1) | Recepción de platos terminados, armado de bandejas y punto de recolección para mozos y servicio. |
| **Corredor Central Libre** | `y: 2, 3, 4` | Damero azul y blanco (`floor_checker_blue`). **Prohibición estricta de obstáculos**. | Pasillo de 3 casillas despejado para pathfinding fluido del personal de cocina. |
| **Zona de Lavado (Norte)** | `x: 8..12, y: 5` | • Buganvilia en (8,5)<br>• Fregadero doble inox (`station_fregadero`) [2x1] en (9,5)<br>• Procesador culinario (`station_procesador`) [1x1] en (11,5)<br>• Papelera de residuos (`waste_bin`) [1x1] en (12,5) | Lavado de vegetales, sanitización, procesamiento y descarte de residuos. |
| **Puerta Vaivén** | `x: 13, y: 6` | Puerta batiente centrada en `(-2.5, -5.0, 0)` con pasillo despejado en `(13,5)`. | Conexión bidireccional entre la cocina y el salón del restaurante. |
| **Zona de Preparación (Norte)** | `x: 14..18, y: 5` | • Mesa de amasado y picado (`station_mesaamasado`) [2x1] en (14,5)<br>• Mesón continuo de trabajo (`kitchen_worktop`) [2x1] en (16,5) con mise-en-place y batidora | Corte de ingredientes, amasado de masas tradicionales y preparación previa. |
| **Zona de Almacenamiento (Norte)** | `x: 19..23, y: 5` | • Arcón congelador (`station_congelador`) [1x1] en (18,5)<br>• Refrigerador alto doble puerta (`station_refrigerador`) [2x1] en (19,5)<br>• Molino de grano (`station_molino`) [1x1] en (21,5)<br>• Microondas gourmet (`station_microondas`) [1x1] en (22,5)<br>• Planta en (23,5) | Conservación en frío de perecibles, descongelamiento rápido y molienda de harinas. |

---

## 2. Familias de Estados de Ingredientes

El sistema soporta cadenas de transformación culinaria completas respetando los estados de conservación y procesamiento:

1. **Familia de la Papa**: `ing_papa_entera` → `ing_papa_lavada` → `ing_papa_pelada` → `ing_papa_cortada` → `ing_papa_cocida` / `ing_papa_frita` / `ing_papa_asada` / `ing_papa_congelada`.
2. **Familia del Tomate**: `ing_tomate_entero` → `ing_tomate_lavado` → `ing_tomate_picado` → `ing_salsa_tomate`.
3. **Familia de la Palta**: `ing_palta_entera` → `ing_palta_lavada` → `ing_palta_cortada` → `ing_palta_molida` / `ing_palta_congelada`.
4. **Familia de la Cebolla**: `ing_cebolla` → `ing_cebolla_lavada` → `ing_cebolla_picada` → `ing_cebolla_frita` / `ing_cebolla_asada`.
5. **Familia del Choclo**: `ing_choclo_entero` → `ing_choclo_lavado` → `ing_choclo_desgranado` → `ing_choclo_cocido`.
6. **Familia de Carnes y Proteínas**: `ing_vacuno_asado`, `ing_pollo_desmenuzado`, `ing_vienesa`, `ing_huevo_frito`.

---

## 3. Maestría Culinaria (3 Estrellas por Receta)

Cada receta cuenta con tres estrellas de maestría progresiva administradas por `RecipeMasteryManager`:
- **1 Estrella (★☆☆)**: Desbloqueada al preparar el plato exitosamente por primera vez. Otorga +5% velocidad de cocción.
- **2 Estrellas (★★☆)**: Alcanzada tras servir 10 platos a comensales. Otorga +10% de monedas en el cobro y +10% de ganancia de XP.
- **3 Estrellas (★★★)**: Nivel maestro (25 servicios perfectos). Otorga +10% de propina adicional si la satisfacción supera el 50%, y +1 reputación por cada entrega.

---

## 4. Protección Patrimonial de Arte Culinario (Lotes 01 a 08)
- Todos los sprites culinarios aprobados (`Villa_del_Chef_Comida_LOTES_01_a_08_COMPLETO.zip`) se conservan intactos en sus rutas canónicas:
  - Sprites 64x64 Isométrico 3D (estándar canónico "Completo Italiano").
  - Presentación en paila de greda para guisos/cazuelas, canastillo de papel mantequilla para frituras/completos, y tablas de madera noble para cortes.
- Estado: **COMPLETO_VERIFICADO**.
