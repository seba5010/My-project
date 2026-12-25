# Auditoría visual de menús (Claude, 2026-12-25)
Base: capturas del juego compilado a 1920x1080 (`Reports/QA_Capturas/tour11`) y lectura del código. Solo auditoría: no se cambió nada.
Láminas: `menus_detalle.png` y `menus_tel.png` en esta carpeta.

## Causa común
1. El juego ya tiene marcos con arte (`Resources/UI/Panels`: madera y pergamino; `Resources/UI/Buttons`: 4 botones). Varias ventanas no los usan y se dibujan con rectángulos de color.
2. La tarjeta del teléfono (`ui_phone_card_9slice.png`, 64x64, 32 píxeles por unidad) se muestra sin ajustar `pixelsPerUnitMultiplier`, así que cada píxel se agranda unas 3 veces y las esquinas quedan en escalera. Otros paneles (HUD, Personal, objetivo) sí lo ajustan. Se corrige por código, sin dibujo nuevo.
3. Hay tres estilos a la vez: azul oscuro plano, madera y pergamino, y teléfono blanco.

## Prioridad 1: sin diseño
| Menú | Qué se ve | Mejora | Archivo |
|---|---|---|---|
| Inventario | Fondo azul semitransparente (se ve la cocina detrás), franjas crema planas, sin marco ni repisas | Marco de madera, interior pergamino, fichas con borde, cantidad en una etiqueta, título "Despensa" | `UI/InventoryUI.cs` |
| Maestría | Caja negra plana, botón X cuadrado, estrellas de texto, "[Sin Estrellas]", barras casi invisibles | Mismo marco, estrellas doradas dibujadas, barra de avance visible | `UI/RecipeMasteryUI.cs` |
| Construir | Barra inferior negra con pestañas planas, "ROTAR" y "LISTO" en otra letra y muy pixelados | Barra de madera, pestañas como letreros, botones del juego | `UI/BuildUI.cs` |
| Personal (elegir ayudante) | Marco correcto, pero interior azul, personajes diminutos sobre recuadros grises, segunda fila cortada, "Blanco" ilegible | Interior pergamino, retrato grande sin recuadro, texto "Uniforme negro / blanco" con contraste | `UI/StaffMenuUI.cs`, `UI/CharacterCardUI.cs` |

## Prioridad 2: teléfono
| Dónde | Qué se ve | Mejora |
|---|---|---|
| Todas las tarjetas | Esquinas en escalera; el texto toca o pisa el borde | Ajustar la escala de la tarjeta y dejar margen interior de 16 px |
| Inicio | 20 íconos chicos dentro de óvalos pixelados; "Multijugador" y "Radio Elqui" pisan el borde | Quitar el óvalo, ícono más grande, nombre debajo |
| Misiones | Bloques grises grandes que parecen imágenes sin cargar (son barras de avance vacías) | Barra delgada con borde |
| Tienda | Un producto por fila, angosto, con mucho espacio vacío | Dos por fila |
| Encabezado | "<" y "X" como letras en cuadros pegados al borde | Íconos con el botón del juego |
| Mi día, Banco, Boletas | Media pantalla vacía | Ícono y frase cuando no hay datos |

## Prioridad 3: pantalla de juego
| Elemento | Qué se ve | Mejora |
|---|---|---|
| Reloj de cocción | Círculo azul liso; no se entiende que es un reloj | Aguja o relleno que avance |
| Enfoque Total | Rectángulo amarillo plano, distinto a todo | Botón redondo de madera con el ícono |
| SIN PEDIDOS y comandas | Franja café plana sobre las flores | Papel de comanda con clip; ocultar si no hay pedidos |
| Avisos ("¡Ya aceptas tarjeta!") | Rectángulo beige sin borde | Pergamino pequeño |
| Globo del cliente | Letra gris delgada, distinta al resto | Letra del juego, café oscuro |
| Próximo objetivo | Descripción cortada con "..." y botón pegado a la esquina | Dos líneas y botón con marco |
| Pestaña TELÉFONO | La última letra pisa el adorno | Letra algo menor |

## Prioridad 4: cocina
La mejor lograda. Faltan: reloj azul vacío, plato blanco que tapa el "1" en "1 · Inventario de insumos", dibujo de la receta sobrepuesto a la estación, y "Faltan ingredientes" en verde (parece que se puede tocar): debería verse apagado.

## No revisado en captura
Pausa, pizarra de comandas, resumen del día, subida de nivel, álbum, chat, carta, perfil, ajustes, elegir cultivo y taller. La pizarra de comandas (`UI/OrderBoardInitializer.cs`) usa la misma tarjeta del teléfono, así que puede tener las mismas esquinas en escalera.
Portada: el letrero bajo "Toca para comenzar" aparece tapado por el marco en la única captura; puede ser la animación de entrada.
