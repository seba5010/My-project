# CHEF_CINCO · 23 de diciembre de 2026

[Lámina para revisión](lamina_chef_cinco.png)

Los cinco tenían selectableAsHelper en 0. Las diez hojas activas mostraban recoloreados parciales de ropa de calle. Se prepararon dos hojas nuevas por personaje. Las ilustraciones de Friends sí mostraban uniformes completos.

| Candidatos | Evidencia en las hojas anteriores | Referencias de chef | QA a 128 px |
|---|---|---|---|
| [Nico](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/chef_nico/) | Camiseta en V sin delantal | Negra y blanca existentes | [Tira](../../../Temp/QA_V2/chef_nico/qa_strip_chef_nico.png) · [Marcha](../../../Temp/QA_V2/chef_nico/caminata_128.png) |
| [Nikol](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/chef_nikol/) | Chaqueta abierta y shorts | Negra y blanca existentes | [Tira](../../../Temp/QA_V2/chef_nikol/qa_strip_chef_nikol.png) · [Marcha](../../../Temp/QA_V2/chef_nikol/caminata_128.png) |
| [Rafa](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/chef_rafa/) | Camiseta con estampado Levi’s | Negra y blanca existentes | [Tira](../../../Temp/QA_V2/chef_rafa/qa_strip_chef_rafa.png) · [Marcha](../../../Temp/QA_V2/chef_rafa/caminata_128.png) |
| [Tori](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/chef_tori/) | Sobrecamisa de cuadros y pantalón beige | Blanca existente, negra generada desde la blanca | [Tira](../../../Temp/QA_V2/chef_tori/qa_strip_chef_tori.png) · [Marcha](../../../Temp/QA_V2/chef_tori/caminata_128.png) |
| [Millaray](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/chef_millaray/) | Camiseta y calzas grises | Negra y blanca existentes | [Tira](../../../Temp/QA_V2/chef_millaray/qa_strip_chef_millaray.png) · [Marcha](../../../Temp/QA_V2/chef_millaray/caminata_128.png) |

Cada carpeta contiene seis PNG RGBA. Los sufijos rnchef y rbchef corresponden a negro y blanco. Las referencias de cuerpo completo conservan las dimensiones de origen y se separaron del fondo. Los retratos de 1024 × 1536 tienen 60 px de margen vertical por lado. Tori usa frente.png como referencia de calle. Se compararon los uniformes de Mario, Conny y Reinaldo.

Las hojas movimientos de 512 × 2048 combinan cabezas de rnormal por dirección con cuerpos de Jerry para Nico y Tori y de Gabriel para Nikol, Rafa y Millaray. Se ajustaron escala, pelo, cuello, puños y botones. Los estampados del torso quedan bajo la chaqueta. Nikol conserva el sombrero con emblema y los lentes en juego. Sus referencias de chef originales la muestran sin sombrero. Las cinco Extended corresponden a acciones de calle y se mantienen sin variante, como en CHEF_TRES.

## Control visual y límites

Se verificaron 64 celdas distintas por hoja en cuatro columnas y dieciséis filas. En las 640 coinciden los extremos verticales con la celda normal correspondiente para alfa mayor que 50. La línea roja marca Y 121 desde arriba. Se conservaron las variaciones de apoyo originales.

Se revisaron las tiras y las dos direcciones de marcha a 128 px en imágenes estáticas. Se reutiliza una expresión por dirección. Los gestos, utensilios, calzado y fases de brazos pueden diferir de rnormal y entre colores. Conviene revisar en movimiento el pelo largo, los puños al celebrar y la transición de la caja antes de integrar. No se ejecutó Unity ni se modificaron los recursos activos.
