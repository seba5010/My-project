# Sectores de Vicuña · V1

16 de diciembre de 2026 · Propuesta para revisión visual del dueño según [Diseño de sectores](DISENO_SECTORES_V1.md).

[Plano de colocación](PLANO_SECTORES_V1.csv) · [Piezas y fases](../Candidatos/Sectores_V1/) · [Vista completa](V2/maqueta_mapa_completo_V1.png)

![Mapa diurno de Vicuña](V2/maqueta_mapa_completo_V1.png)

## Lectura del mapa

El lienzo de 1680 × 1328 cubre X −14.5..90.5 e Y −22.5..60.5 a 16 px por unidad, con el norte arriba. La esquina superior izquierda corresponde a (−14.5, 60.5). Para pasar del mundo a píxeles se usa u = 16(x + 14.5), v = 16(60.5 − y).

La maqueta combina el CSV con el contexto existente. Conserva los recortes de plaza, restaurante y carteles de Reports/QA_Capturas/08_mapa_general.png, proyectados desde la cámara (38,19) de semialtura 44. Esos recortes tienen menos resolución que los candidatos. Se reconstruyó la referencia de suelo y calles con los mosaicos del proyecto. Se mantiene la torre v4 en (17,46), escala (1.35,1.2), y el memorial de la captura en (49,21). No instanciar copias. El gris conserva su función de vereda y cruce. San Martín ocupa X 20..24, Prat X 73..77, Gabriela Mistral Y 41..45, Chacabuco Y −5..−1 e Infante Y −20..−16. Conservar los límites físicos del mundo y la exclusión del restaurante de R18.

## Recorrido y decisiones

- **Bulevar.** Las siete tiendas se alinean en Y 21, con X −12, −8, −4, 2, 6, 10 y 16. Dos módulos de 2 × 5 cierran las juntas. El diseño de manzana continua y el límite oeste actual obligan a sustituir la serie histórica de R21 que comenzaba en −18. Se conserva el sólido de 4 × 5, con offset (0,2.5). Queda libre Y 19..21. Seis puestos de 4 × 3.5 miran al paseo. Las bancas y jardineras dejan la entrada central abierta.
- **Alameda.** Reemplazar la distribución preliminar de cinco árboles y bancas de Plaza V2 fuera del parque. Dos filas de ocho pimientos flanquean el maicillo Y 31..34, con soleras, pircas, bancas y faroles. El corredor oriental conecta con el cruce de la torre. Conservar por completo el parque X 26..72, Y 2..40.
- **Chacabuco.** Entre X 26 y 74 se alinean cuatro casonas, Café Elqui, Casa de la Cultura y Emporio, con portón y zaguán. La vereda ocupa Y −7..−5. La franja interior Y −15..−12 intercala arcilla y patios.
- **Arturo Prat.** Vereda X 77..79 con árboles jóvenes y buganvilias. De sur a norte se encuentran La Casona 234, La Bilbaína, Terral, BancoEstado, Cruz Verde, Chivato Negro, El Cobre y Café Zamora. Unimarc queda al sur de Chacabuco. El acceso de cada local se plantea desde el costado oeste. Se conserva la vista frontal de los sprites existentes para mantener los rótulos derechos. Las láminas de dos plantas de 96 × 144 se ajustan al módulo visual de 6 × 5. Esta reducción vertical es una decisión de maqueta. Los tres últimos comercios comparten la imagen comercial asignada en escena y BancoEstado conserva la casona blanca. Sus nombres en el CSV identifican las instancias. No se inventaron rótulos ni direcciones.
- **Norte.** Teatro y Municipalidad preceden a la Torre Bauer sobre el pequeño atrio de adoquín. Al otro lado de San Martín quedan iglesia, museo, Pueblito de Artesanos y patios. Cerros al norte, parronales al norte, este y sur. El telón queda detrás de las calles y carece de colisión.
- **Huerto.** El límite oeste excluye parte de las coordenadas antiguas de R20. Se giró la cuadrícula a dos columnas por tres filas y se numeraron las seis parcelas de sur a norte. La portería queda al norte entre X −11 y −9.5, con maicillo hasta el tonel. El galpón se ajusta a 3 × 3. El cerco lateral y las pircas dejan libre el cartel al sur.

## Contrato de montaje

Las 259 filas tienen las nueve columnas de Plaza V2. Las rutas parten de Assets/_Projet. El plano describe la distribución final del exterior. Reasignar objetos ya presentes por identidad y sustituir la distribución exterior anterior para evitar duplicados. No sumar una segunda fila de puestos a las tiendas. El trazado vial, la base de cemento, el restaurante, los carteles y los hitos fijos son contexto ajeno al CSV.

| Capa | Pivote y tamaño |
|---|---|
| fondo, suelo, interior | Centro. Repetir a 16 PPU desde arriba a la izquierda y recortar la última repetición. Solo interior lleva caja sólida centrada del tamaño total. |
| tienda, frente, cerco | Centro inferior. Ajustar el contenido visible sin márgenes transparentes a size_x × size_y. Caja completa con offset vertical de media altura. |
| feria, huerto | Centro inferior. Ajustar el lienzo completo a la caja indicada. |
| paseo | Centro inferior. El tamaño del CSV describe solo la base sólida. Dimensiones gráficas en la tabla siguiente. |

| Gráfico de paseo | Ancho × alto |
|---|---|
| Pimiento normal | 3 × 3.75 |
| Pimiento en Y −6.95 | 1.5 × 1.875 |
| Pimiento en X 78.125 | 1.625 × 2.25 |
| Banca | 2.25 × 1.5 |
| Farol | 1.25 × 2.5 |
| Jardinera | 1.5 × 1.5 |

Orden ascendente por sortingOrder y de norte a sur en empate. Mantener las cajas sólidas independientes de la escala gráfica. Para los comercios de Prat, el punto de interacción debe quedar en la vereda, fuera de la caja.

## Arte y fases

Python y Pillow autorizados por el dueño. Dibujo a 4×, reducción Lanczos y salida RGBA. Importación prevista como Sprite Single, 16 PPU, Point y sin compresión. No se generaron .meta ni copias de producción.

| Familia | Tamaño nativo en píxeles |
|---|---|
| Portón y zaguán, reja y balcón | 48 × 80 y 32 × 80 |
| Tejados de arcilla y ocre | 96 × 48 repetibles |
| Patio y parronal | 96 × 64 |
| Feria verde, azul, carmesí y azafrán | 64 × 56 |
| Pirca recta, esquina y vertical | 64 × 16, 32 × 32 y 32 × 32 |
| Cerros de Elqui | 512 × 96 en repetición horizontal |
| Galpón y tonel | 64 × 64 y 32 × 40 |

La pirca extiende el lenguaje de piedra irregular de decor_pirca_elqui. Se dibujaron puestos nuevos con franjas de lona, cajones y fruta para la escala de la feria. Los cuatro estados comparten geometría. Gradación RGB estimada por canal a partir de jardin_grande de Plaza V2, truncando y saturando a 0..255 tras multiplicar y sumar.

| Sufijo | Multiplicador RGB | Suma RGB |
|---|---|---|
| _dawn | 0.983, 0.90, 0.82 | 8, 9, 24 |
| _sunset | 1.07, 0.78, 0.58 | 16, 6, 6 |
| _night | 0.35, 0.44, 0.64 | 6, 10, 23 |

El cemento preexistente se mantiene neutro. Si se aplica la gradación ambiental al pavimento, mezclar solo un 5 % de la variante con 95 % de la base. Las fases de los candidatos no añaden postigos ni parches. Conservar el ciclo comercial propio de las tiendas existentes.

## Revisión

Se revisaron las piezas y tres composiciones generales. Se redujo la repetición de estrías de los cerros, se separó el tonel de los cultivos y el cerco, se despejaron las bancas y se añadieron jardines en los remates de Prat.

- 18 originales y 54 variantes con alfa idéntico a la base. Todas las rutas existen y los nombres de fila son únicos. El mapa final es opaco en toda su extensión.
- 241 cajas propuestas sin intersecciones de área positiva. Los suelos, el telón y las superposiciones decorativas no son cajas.
- Prueba de conectividad desde (0,6.5) en malla de 0.25 con margen de 0.32 por lado. Se bloquearon las cajas, el restaurante, la torre y el interior de la plaza para probar el acceso exterior. Se alcanzaron los 28 destinos previstos, incluidos los cuatro bordes del parque, las siete tiendas, los seis toldos, ocho frentes de Prat, la alameda y dos puntos del huerto.
- La revisión es de plano. Quedan para la integración aprobada la prueba en Unity de navegación, interacción lateral y lectura de las fachadas comprimidas. No se modificaron escenas, código, Art ni Resources.
