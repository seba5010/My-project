# Economia chilena CLP 2026 — Villa del Chef

## Estado de la implementación
Rama: `feature/economia-chile-clp-2026`. Sistema de moneda preexistente: `EconomyManager`. No se crea una segunda divisa.

**Precios en pesos chilenos nominales, sin centavos**. Referencias alimentarias de Chile: ODEPA, datos de 2026 y boletín regional de la semana del 19 al 23 de octubre de 2026, en https://www.odepa.gob.cl/precios/mejores-alimentos-de-temporada (Región de Coquimbo). Ejemplos por kilogramo publicados para el canal tradicional de Coquimbo: frutilla $2.500, manzana Fuji $1.679 y palta Hass $3.578. El catálogo convierte compras al tamaño de **porción jugable**. Los precios del **plato servido, mueble, local y servicio** son precios referenciales de diseño para una simulación, NO afirmaciones de que una empresa en Vicuña vende exactamente a esos valores. La variación de cada establecimiento, temporada y cantidad es importante.

## Principio fundamental
La unidad `IngredientSO` representa **una porción de preparación**: 1 huevo ~ $300; 1 porción de carne vacuno ~ $2.600; 1 porción de pollo ~ $1.300; 1 porción de harina ~ $200. **No representar una unidad del juego como 1 kg** en todas las recetas. Si se desea comprar por kg, deberá agregarse conversión peso / cantidad y rendimiento real.

## Cambios
- Capital inicial **$250.000** CLP, restaurante base ya instalado, no presupuesto para construir un restaurante nuevo desde cero.
- Se centraliza la tabla de ingredientes, precios de todos los platos finales, furniture y expansiones en `ChileEconomyPrices.cs`, aplicada ANTES de cargar la escena.
- Para ingredientes transformados con compra bloqueada (`buyPrice <= 0`) se mantiene el bloqueo.
- Venta de comidas debe superar costo directo de ingredientes (factor 1,7 + $400) y referencia de carta, redondeada a $100.
- Compra/venta de furniture: reventa 50%; ingredientes comprables: reventa 1/3; evita comprar/vender para ganar dinero sin producir.
- Cultivos: precio semilla proporcional a cosecha, tipo de cultivo y precio de porción.
- NPCs comerciantes consultan mismo precio que mercado para el mismo ítem; equipamiento enlaza al costo de muebles.
- Misiones con `rewardCoins` muy bajos reciben escala CLP; objetivo de ganar dinero se ajusta de 500 a 25.000.
- Tienda móvil: paquete $1.500 fijo **por pedido, aunque el carrito tenga varias líneas**, entrega inmediata +25% del subtotal; aceleración $1.200. La vista previa y el cobro utilizan el mismo criterio.
- Propina habitual sugerida del 10% para clientes satisfechos (no obligatoria; bonus especiales del juego se mantienen).
- Formato en HUD y compras: `$1.500`, `$250.000`, sin abreviaturas ambiguas.
- Partidas guardadas con `economyPriceVersion=0` obtienen **UNA SOLA VEZ** un saldo mínimo de $250.000, conservando ganancias anteriores si exceden ese valor. No se tocan experiencia, misiones ni inventario.
- Bloquea el desbordamiento positivo de entero en `EconomyManager.AddCoins`.

## Precios ilustrativos, catálogo 2026
| Concepto | Precio juego | Interpretación |
| --- | ---: | --- |
| Huevo | $300 | 1 unidad |
| Harina | $200 | 1 porción para receta |
| Tomate | $280 | 1 porción |
| Carne de vacuno | $2.600 | 1 porción |
| Pollo | $1.300 | 1 porción |
| Hamburguesa | desde $6.900 | 1 plato servido |
| Completo italiano | desde $3.300 | 1 plato servido |
| Cazuela de vacuno | desde $8.900 | 1 plato servido |
| Silla de madera | $29.000 | 1 silla |
| Mesa de madera | $79.000 | 1 mesa |
| Horno industrial | $1.600.000 | 1 unidad |
| Ampliación cocina | $650.000 | inversión de progresión |

Se trata de aproximaciones para entretenimiento. La fuente ODEPA es la referencia para alimentos básicos, no para costos de recetas o bienes de capital. Los valores de equipamiento consideran formatos pequeños/mixtos y no la inversión completa de un restaurante industrial.

## Instrucciones Unity
1. Abrir el proyecto en Unity y permitir compilación.
2. En Play Mode se aplica la tabla automáticamente, incluso sin ejecutar menú.
3. Opcional pero recomendado: antes de generar el APK, usar `Villa del Chef > Economia > Guardar precios Chile 2026 en assets` (fuera de Play Mode); esto guarda cambios del Inspector y crea diffs YAML revisables.
4. Correr EditMode Test Runner `ChileEconomy2026EditModeTests`, `PhoneShopTests`, `PhoneCheckoutTransactionEditModeTests`, `EconomyBalanceSimulationTests`.
5. Probar partida nueva y una partida preexistente. Hacer copia de seguridad del JSON antes de probar migración.
6. Revisar con una partida real 30-60 minutos si el número de servicios requerido para la primera ampliación se siente correcto.

## Pendientes / límites
- Los sueldos mensuales, IVA, arriendo, servicios y costo de mermas no estaban modelados como flujo completo: **no se agregan cargos automáticos ficticios**. `WorkerSO.hireCost` ($45.000) es cargo de contratación y no sueldo.
- La tienda telefónica admite ingredientes, no toda la tienda física; el catalogador respeta esta arquitectura.
- Se recomienda validar en Unity y en APK Android antes de fusionar a main; no se ejecutó Unity Test Runner desde este entorno.
- Rebalancear narrativas con recompensas monetarias codificadas directamente en C# fuera de `QuestSO` es una segunda fase. Precios comerciales pueden variar según temporada, categoría de calidad y establecimiento.
