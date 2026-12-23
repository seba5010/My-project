# Análisis de paciencia: 3 clientes simultáneos
**Fecha:** 2026-12-20 · **Solo análisis**, no se modificó código · Niveles 1-3

## Datos reales usados
- **Paciencia** = máx(base del cliente, tiempo de receta + 18 s) (`CustomerController.cs:72-77` y `:1396-1400`).
- **Base por cliente** (`Resources/Customers`): normal 60 s, apurado 30 s, gourmet 50 s, generoso 75 s, turista 65 s.
- **Tiempo de receta** (`RecipePreparationTime.cs`): cocción final 5-22 s + cadena de insumos (lavar 3 s, descongelar 8 s, elaboraciones 4-8 s). Ej. Completo Italiano: 10+8+5+4+6 ≈ **33 s** → apurado **51 s**, normal **60 s**.
- **Cocción en estación**: el tiempo de la receta, con maestría hasta −15 % (`CookingRules.cs:17-18`). Corre sola tras iniciarla, sin el chef.
- **Desgaste**: ×1,15 al mediodía, ×1,10 de noche y ×0,90 a las 16 h (`DayPhaseSchedule.cs`).
- **Velocidad**: chef 4,2 casillas/s (`PlayerController.cs:21`); ayudante 3,2 (`WorkerController.cs:68`).
- **Distancias**: puerta de cocina (13,6), mesón (17,3)/(20,1), mesas (11,9),(19,9),(11,12),(19,12) (`DiningLayoutPlan.cs`). Viaje cocina↔mesa ida y vuelta ≈ 6-12 s; por cliente hay 2 (tomar orden y servir).
- El chef lleva **1 plato a la vez** (`KitchenActor.CarriedDish`); al inicio **no hay ayudante** (`helperContracted=false`).
- La orden se auto-confirma a los 25 s si nadie la toma (`CustomerController.cs:1377`); la paciencia del 3º empieza temprano igual.
- **Cálculo a mano con esos datos** (no se ejecutó Unity).

## 1. Tiempo de servir a 3 en secuencia
Presupuesto por cliente sin ayudante: tomar orden 8-11 s + buscar/preparar insumos 10-20 s + retirar y servir 8-12 s ≈ **30-45 s** (la cocción de 5-22 s se solapa). La primera receta con cadena de insumos suma +20-40 s.

| Cliente | Servido aprox. | Espera desde su orden | Paciencia típica |
| :--- | :--- | :--- | :--- |
| 1º | 40-60 s | 25-40 s | 30-75 s |
| 2º | 70-95 s | 50-70 s | 30-75 s |
| 3º | **90-140 s** | **60-100 s** | **30-75 s** |

- **Sin ayudante (inicio): el 3º SE VA CASI SIEMPRE.** El apurado siempre; el normal casi siempre (solo sobrevive con receta larga y juego muy eficiente).
- **Con ayudante contratado** (toma órdenes y sirve desde el mesón): el 3º baja a ~60-80 s → **A VECES se va** (apurado sí; normal al filo).
- La causa no es la cocción: es el chef caminando y sirviendo de a un plato.

## 2. Tres opciones concretas (NO aplicadas)
1. **Subir el margen de servicio 18 → 30 s** · `CustomerController.cs:65` (`serviceBufferSeconds`).
   Efecto: apurado con Completo 51 → 63 s (+24 %); el normal sigue en 60 s. Cambio mínimo, sin tocar recetas.
2. **Paciencia más lenta mientras su plato se cocina** · `CustomerController.cs`, `AdvancePatience` (~1822-1838).
   Efecto: si `orderedDish` está en una `CookingStation` en estado `Cooking`, desgaste ×0,6. Equivale a +20-30 s reales en el caso actual.
3. **Limitar a 2 clientes simultáneos en niveles 1-2** · `CustomerManager.cs:33` (`maxSimultaneousCustomers = 5`).
   Efecto: nunca hay 3 esperando a la vez al inicio; menos abandonos. Complemento gratis: parpadear la barra al 25 % (el degradado verde-amarillo-rojo ya existe, `CustomerController.cs:371-376`).

## Conclusión para el dueño
En nivel 1-3, con la configuración actual, **el tercer cliente casi siempre se va**: su paciencia (30-75 s) es menor que los 60-100 s que tarda en ser servido. Las opciones 1 y 3 juntas lo vuelven justo; la 2 es la más elegante si se quiere mantener 3 clientes simultáneos. Subir solo el margen no alcanza: se necesita reducir la carga simultánea o dar más tiempo efectivo.
