### 1. Tabla de estaciones por pared

**Pared Norte (y = -6.5)**

| Nombre | x | Ancho | Cálculo rango (x - w/2 .. x + w/2) | Rango ocupado | ¿Se solapa? |
| :--- | :--- | :--- | :--- | :--- | :--- |
| Station_Fregadero Doble | -6.0 | 2 | -6.0 - 1.0 = **-7.0** ; -6.0 + 1.0 = **-5.0** | **[-7.0, -5.0]** | No |
| CraftingStation_Procesador Culinario | -4.5 | 1 | -4.5 - 0.5 = **-5.0** ; -4.5 + 0.5 = **-4.0** | **[-5.0, -4.0]** | No (borde -5.0 compartido) |
| CraftingStation_Mesa de Amasado | -1.0 | 2 | -1.0 - 1.0 = **-2.0** ; -1.0 + 1.0 = **0.0** | **[-2.0, 0.0]** | No |
| Station_Mesa de Preparacion | 1.0 | 2 | 1.0 - 1.0 = **0.0** ; 1.0 + 1.0 = **2.0** | **[0.0, 2.0]** | No (borde 0.0 compartido) |
| Station_Arcón Congelador | 2.5 | 1 | 2.5 - 0.5 = **2.0** ; 2.5 + 0.5 = **3.0** | **[2.0, 3.0]** | No (borde 2.0 compartido) |
| Station_Refrigerador Alto | 4.0 | 2 | 4.0 - 1.0 = **3.0** ; 4.0 + 1.0 = **5.0** | **[3.0, 5.0]** | No (borde 3.0 compartido) |
| CraftingStation_Molino de Grano | 5.5 | 1 | 5.5 - 0.5 = **5.0** ; 5.5 + 0.5 = **6.0** | **[5.0, 6.0]** | No (borde 5.0 compartido) |
| Station_Microondas Gourmet | 6.5 | 1 | 6.5 - 0.5 = **6.0** ; 6.5 + 0.5 = **7.0** | **[6.0, 7.0]** | No (borde 6.0 compartido) |
| Prop_Plant_Wash | -7.5 | 1 | -7.5 - 0.5 = **-8.0** ; -7.5 + 0.5 = **-7.0** | **[-8.0, -7.0]** | No (borde -7.0 compartido) |
| Prop_Plant_Storage | 7.5 | 1 | 7.5 - 0.5 = **7.0** ; 7.5 + 0.5 = **8.0** | **[7.0, 8.0]** | No (borde 7.0 compartido) |

**Pared Sur (y = -10.5)**

| Nombre | x | Ancho | Cálculo rango (x - w/2 .. x + w/2) | Rango ocupado | ¿Se solapa? |
| :--- | :--- | :--- | :--- | :--- | :--- |
| Station_Cocina a Gas | -6.0 | 2 | -6.0 - 1.0 = **-7.0** ; -6.0 + 1.0 = **-5.0** | **[-7.0, -5.0]** | No |
| Station_Freidora Profesional | -4.5 | 1 | -4.5 - 0.5 = **-5.0** ; -4.5 + 0.5 = **-4.0** | **[-5.0, -4.0]** | No (borde -5.0 compartido) |
| Station_Parrilla de Hierro | -3.0 | 2 | -3.0 - 1.0 = **-4.0** ; -3.0 + 1.0 = **-2.0** | **[-4.0, -2.0]** | No (borde -4.0 compartido) |
| Station_Horno Industrial | 0.0 | 2 | 0.0 - 1.0 = **-1.0** ; 0.0 + 1.0 = **1.0** | **[-1.0, 1.0]** | No |
| Station_Horno a la Piedra | 2.0 | 2 | 2.0 - 1.0 = **1.0** ; 2.0 + 1.0 = **3.0** | **[1.0, 3.0]** | No (borde 1.0 compartido) |
| Prop_DishCounterBase | 3.5 | 1 | 3.5 - 0.5 = **3.0** ; 3.5 + 0.5 = **4.0** | **[3.0, 4.0]** | No (borde 3.0 compartido) |
| DeliveryCounter / ServingVisuals | 5.0 | 1 | 5.0 - 0.5 = **4.5** ; 5.0 + 0.5 = **5.5** | **[4.5, 5.5]** | No |
| Prop_CartService | 6.5 | 1 | 6.5 - 0.5 = **6.0** ; 6.5 + 0.5 = **7.0** | **[6.0, 7.0]** | No |
| Prop_SpiceShelf_Low | -7.45 | 1 | -7.45 - 0.5 = **-7.95** ; -7.45 + 0.5 = **-6.95** | **[-7.95, -6.95]** | **SÍ** (Solapa con Cocina a Gas [-7.0, -5.0] en [-7.0, -6.95]) |

---

### 2. Tabla de utensilios (Props/Sockets sobre cubierta)

*Regla: x dentro de rango de estación de su pared AND |y - y_pared| < 0.5.*

| Nombre | x, y | Pared candidata | Estación debajo (rango x) | Δy (|y - y_pared|) | ¿Válido? | Observación |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| Prop_Plant_Wash | -7.5, -6.35 | Norte (-6.5) | Planta Wash [-8.0, -7.0] | 0.15 | **SÍ** | Prop sobre su propia base |
| Prop_Plant_Storage | 7.5, -6.35 | Norte (-6.5) | Planta Storage [7.0, 8.0] | 0.15 | **SÍ** | Prop sobre su propia base |
| Prop_WasteBin | -3.5, -6.50 | Norte (-6.5) | **Ninguna** (hueco [-4.0, -2.0]) | 0.00 | **FLOTA** | x=-3.5 no cubierto por ninguna estación norte |
| Socket_batidora / Prop_Prep_StandMixer | 1.45, -6.12 | Norte (-6.5) | Mesa Preparacion [0.0, 2.0] | 0.38 | **SÍ** | |
| Socket_tabla / Prop_Prep_CuttingBoard | -1.42, -6.15 | Norte (-6.5) | Mesa Amasado [-2.0, 0.0] | 0.35 | **SÍ** | |
| Socket_cuchillo / Prop_Prep_ChefKnife | -0.62, -6.15 | Norte (-6.5) | Mesa Amasado [-2.0, 0.0] | 0.35 | **SÍ** | |
| Socket_frascos / Prop_Prep_IngredientContainers | 0.58, -6.15 | Norte (-6.5) | Mesa Preparacion [0.0, 2.0] | 0.35 | **SÍ** | |
| Socket_plato | 1.0, -6.18 | Norte (-6.5) | Mesa Preparacion [0.0, 2.0] | 0.32 | **SÍ** | |
| Socket_cubierta_1 (x=-4.5) | -4.5, -6.24 | Norte (-6.5) | Procesador [-5.0, -4.0] | 0.26 | **SÍ** | |
| Socket_cubierta_1 (x=2.5) | 2.5, -6.24 | Norte (-6.5) | Arcón Congelador [2.0, 3.0] | 0.26 | **SÍ** | |
| Socket_cubierta_1 (x=5.5) | 5.5, -6.24 | Norte (-6.5) | Molino [5.0, 6.0] | 0.26 | **SÍ** | |
| Socket_cubierta_1 (x=6.5) | 6.5, -6.24 | Norte (-6.5) | Microondas [6.0, 7.0] | 0.26 | **SÍ** | |
| Socket_cubierta_izq / der | -6.42/-5.58, -6.26 | Norte (-6.5) | Fregadero [-7.0, -5.0] | 0.24 | **SÍ** | |
| Socket_repisa_sup (x=4.0) | 4.0, -6.16 | Norte (-6.5) | Refrigerador [3.0, 5.0] | 0.34 | **SÍ** | |
| Prop_CookingPot | -6.28, -10.16 | Sur (-10.5) | Cocina a Gas [-7.0, -5.0] | 0.34 | **SÍ** | |
| Socket_hornilla_izq/der | -6.28/-5.72, -10.16 | Sur (-10.5) | Cocina a Gas [-7.0, -5.0] | 0.34 | **SÍ** | |
| Socket_hornilla_1 (x=-4.5) | -4.5, -10.20 | Sur (-10.5) | Freidora [-5.0, -4.0] | 0.30 | **SÍ** | |
| Socket_hornilla_1 (x=-3.0) | -3.0, -10.20 | Sur (-10.5) | Parrilla [-4.0, -2.0] | 0.30 | **SÍ** | |
| Socket_hornilla_1 (x=0.0) | 0.0, -10.20 | Sur (-10.5) | Horno Industrial [-1.0, 1.0] | 0.30 | **SÍ** | |
| Socket_hornilla_1 (x=2.0) | 2.0, -10.20 | Sur (-10.5) | Horno Piedra [1.0, 3.0] | 0.30 | **SÍ** | |
| Prop_DishRack / Socket_escurridor | 3.5, -10.22 | Sur (-10.5) | DishCounterBase [3.0, 4.0] | 0.28 | **SÍ** | |
| Socket_repisa_sup/inf | -7.45, -10.32/-10.60 | Sur (-10.5) | SpiceShelf [-7.95, -6.95] | 0.18/0.10 | **SÍ** | |
| Socket_bandeja_1 | 4.56, -10.36 | Sur (-10.5) | DeliveryCounter [4.5, 5.5] | 0.14 | **SÍ** | |
| Socket_bandeja_2/3 / BandejaDespacho | 5.0/5.44, -10.36 | Sur (-10.5) | DeliveryCounter [4.5, 5.5] | 0.14 | **SÍ** | |
| Socket_Cubierta_Auto (y=-5.72) | -4.5, 4.0, 5.5, 6.5 | Norte (-6.5) | Procesador, Refrig, Molino, Micro | 0.78 | **FLOTA** | Δy=0.78 > 0.5 (están en y=-5.72, pared -6.5) |
| Socket_Cubierta_Auto (y=-5.97) | -4.5, -5.97 | Norte (-6.5) | Fregadero/Procesador | 0.53 | **FLOTA** | Δy=0.53 > 0.5 |

---

### 3. Ocupación de corredor central y paso de puerta

*   **Corredor central (y ∈ (-9.5, -7.5)):**
    *   `PlayerAvatar_Chef` en **(-2.5, -8.0)** → **OCUPA** (Personaje permitido).
    *   `Worker_Tomas` en **(1.5, -8.0)** → **OCUPA** (NPC **NO permitido** en cocina).
    *   `Floor_Kitchen` en (0.0, -8.0) → Suelo, válido.
    *   *No hay muebles/utensilios en este rango de y.*

*   **Paso bajo puerta (x = -2.5, y = -6.5):**
    *   Pared Norte: `Mesa de Amasado` ocupa **[-2.0, 0.0]**. El punto x=-2.5 está **fuera** (límite -2.0). **LIBRE**.
    *   Pared Sur: `Horno Industrial` ocupa **[-1.0, 1.0]**. **LIBRE**.
    *   No hay objetos en (-2.5, -6.5). **PASO LIBRE**.

---

### 4. NPCs no permitidos

*   **`Worker_Tomas`** en **(1.5, -8.0)** (Línea 38).
*   Regla: "No debe existir ningún trabajador NPC en la cocina salvo un ayudante contratado del elenco; Worker_Tomas es un NPC reservado que no debe aparecer".
*   **VIOLACIÓN GRAVE.**

---

### Lista de problemas ordenada por gravedad

1.  **CRÍTICO:** `Worker_Tomas` (NPC reservado) presente dentro de la cocina en (1.5, -8.0), dentro del corredor central.
2.  **ALTO:** `Prop_SpiceShelf_Low` (x=-7.45, rango [-7.95, -6.95]) se solapa con `Station_Cocina a Gas` (rango [-7.0, -5.0]) en el intervalo [-7.0, -6.95].
3.  **ALTO:** `Prop_WasteBin` (Papelera) en (-3.5, -6.5) **flota**: su x no cae dentro del rango de ninguna estación de la pared norte (hueco entre Procesador [-5.0,-4.0] y Mesa Amasado [-2.0,0.0]).
4.  **MEDIO:** 5 `Socket_Cubierta_Auto` (líneas 4-8, 23-24) a y=-5.72 y -5.97 **flotan** (Δy > 0.5 respecto a pared norte y=-6.5). No están "sobre la cubierta".
5.  **MENOR:** `Prop_CartService` (Escala 0.18) y `Prop_SpiceShelf_Low` (Escala 0.75/0.95) tienen escalas no estándar (1.0), pero no rompen reglas de posición.

---

**VEREDICTO ERROR**

---
nvidia/nemotron-3-ultra-550b-a55b · 112 s · uso {'prompt_tokens': 3996, 'completion_tokens': 3936, 'total_tokens': 7932, 'prompt_tokens_details': {'cached_tokens': 0}, 'completion_tokens_details': {'reasoning_tokens': 0}}