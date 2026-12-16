# Diseño de los sectores alrededor de la plaza (V1)

**Fecha:** 2026-12-16
**Origen:** el dueño aprobó la plaza ("está hermosa") y pidió mejorar los demás sectores del mapa.
**Referencia:** captura `Reports/QA_Capturas/08_mapa_general.png`.

## Diagnóstico

Fuera de la plaza, el mapa es un mar de cemento gris con objetos sueltos:

- **Bulevar norte:** 7 tiendas muy pequeñas en fila, sobre un piso enorme y vacío.
- **Alameda oeste:** 5 árboles aislados, sin bordes ni jardineras.
- **Manzana sur:** solo 4 casas sueltas a lo largo de la Calle Chacabuco.
- **Este y norte:** faltan la calle Arturo Prat, sus fachadas y los hitos (Torre Bauer, Municipalidad, Teatro). Esto ya está encargado en la tarea PV3.
- **Huerto:** cuadros magenta y un cerco sin terminar. También está en PV3.

## Principio

Vicuña es una ciudad de **manzanas llenas**: fachadas continuas, de una o dos plantas, pegadas una a la otra, frente a una vereda angosta con árboles. **No hay explanadas de cemento vacías.**

Por eso, todo el gris sobrante se convierte en uno de estos tres elementos:

1. **Frentes de manzana:** fachadas pegadas en fila continua a lo largo de cada calle, con su vereda de 2 casillas.
2. **Interiores de manzana:** patios, huertos o techos de teja vistos desde arriba. Se ven como relleno de la manzana, pero no se puede caminar por ellos.
3. **Paseos con verde:** jardineras, pimientos y faroles a lo largo de las veredas anchas.

## Sector por sector

### A. Bulevar norte (tiendas de los comerciantes)

- **Tiendas:** las 7 tiendas forman una fila continua, una pegada a la otra. Entre ellas van "rellenos" de fachada colonial: muros con portón, zaguán o ventana enrejada, para que la cuadra no tenga huecos.
- **Vereda:** frente a las tiendas, de 2 casillas, con un pimiento o jardinera cada 6 casillas y faroles.
- **Espacio entre las tiendas y el restaurante:**
  - una **feria libre** con 4 a 6 toldos de feria, que es el lugar natural para el comercio de verduras;
  - un **paseo** con bancas y jardineras de buganvilia.

### B. Alameda oeste

- Es una **alameda de pimientos** en doble hilera, con el sendero de maicillo al centro y bancas y faroles alternados.
- Remata frente a la Torre Bauer, para que se vea al fondo.
- Tiene borde de solera y pircas bajas de piedra elquina, para que no parezca flotar en el cemento.

### C. Manzana sur (Calle Chacabuco)

- **Fachada continua** a lo largo de la calle: casonas coloniales, Casa de la Cultura y comercio, todas pegadas.
- **Interior de la manzana:** tejados de teja y patios con parrón (huerto de parras), vistos desde arriba.

### D. Este (Calle Arturo Prat)

- Frente de fachadas reales que miran a la plaza (R22), pegadas entre sí: Café Zamora, Fuente de Soda El Cobre, Chivato Negro, Farmacia Cruz Verde, BancoEstado, Hotel Terral, Bilbaína.
- Interior de la manzana con tejados.

### E. Norte (Calle Gabriela Mistral, hitos)

- La Torre Bauer, la Municipalidad y el Teatro forman un **frente cívico** con una pequeña explanada de adoquín delante. Es el único lugar, además de la plaza, donde se permite una explanada.

### F. Huerto y entorno del restaurante

- El huerto lleva cerco rústico completo, camino de maicillo, un pequeño galpón y un tonel de riego.
- Su borde con el cemento se cierra con pirca baja.

### G. Bordes del mundo

- El borde exterior se cierra con **cerros del valle de Elqui** al fondo, pintados como telón y sin colisión.
- Al este y al norte, con **parronales de uva pisquera**.
- Nunca debe verse un vacío celeste ni negro (R23 y R25).

## Arte que se necesita (Codex)

| Pieza | Uso |
|---|---|
| `relleno_fachada_colonial_*` | Muros con portón, zaguán o ventana enrejada; 4 variantes de 2×5 o 3×5 casillas. |
| `tejado_manzana_*` | Tejados de teja vistos desde arriba, en mosaico, para el interior de las manzanas. |
| `patio_parron` | Patio con parras para el interior de las manzanas. |
| `toldo_feria_*` | Toldos de feria libre en 4 colores (ya existen candidatos de stall; reutilizarlos si sirven). |
| `pirca_baja_*` | Pirca baja elquina en tramos recto y esquina (ya existe `decor_pirca_elqui`; ampliarla). |
| `telon_cerros_elqui` | Telón de cerros con mosaico horizontal sin cortes visibles. |
| `parronal_borde` | Parronal de uva pisquera para el borde del mundo, en mosaico. |
| `galpon_huerto`, `tonel_riego` | Galpón y tonel de riego para el huerto. |

Todas las piezas se entregan con sus variantes de mañana, tarde y noche (R33) y en calidad premium (reglas 6 y 8).

**Proceso:**
1. Codex entrega una maqueta del mapa completo y las piezas como candidatos.
2. El dueño aprueba.
3. Antigravity solo coloca las piezas aprobadas; no dibuja nada.
