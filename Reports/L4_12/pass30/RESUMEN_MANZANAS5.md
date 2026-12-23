# MANZANAS5 · Ronda 2 · 17 de diciembre de 2026

## Patios y cubiertas

La segunda ronda sustituye los huertos compartidos por patios privados. Tomé como referencias las dos vistas Esri de la pasada 30, los análisis NV_SATELITE_MANZANAS.md y NV_SATELITE_SECTORES.md y la observación del dueño sobre las divisiones entre casas.

En PlazaCompositionBuilder.VicunaCity2026.cs cada fachada proyecta su lote hacia el interior hasta encontrarse con otro fondo o con una reserva. El patio ocupa el ancho disponible de ese lote. Las pircas laterales y de fondo usan los sprites existentes y tres colisionadores. La casa cierra el frente. En esquinas que dejan una casilla de fondo o menos, la última fila de la casa genérica se destina a un patio compacto con parrón. Se conserva su alineación con la calle. En lotes grandes del sector colonial y edificios anchos con fondo suficiente, dos alas y un techo posterior cierran el claustro arbolado.

Las copas usan el pimiento existente. Los espacios estrechos llevan parrón y el suelo privado usa maicillo. Hay variación determinista de profundidad y color por casa, con tejado_manzana_arcilla y tejado_manzana_ocre originales. Se retiró el tinte de la primera ronda. Sin azoteas, escaleras, piscinas ni arte nuevo.

| Sector de referencia | Techo | Árboles | Tierra | Probabilidad de ocre |
|---|---:|---:|---:|---:|
| Norte | 55 % | 25 % | 20 % | 60 % |
| Sur | 50 % | 30 % | 20 % | 60 % |
| Oeste colonial junto a la plaza | 40 % | 45 % | 15 % | 30 % |
| Este | 70 % | 15 % | 15 % | 55 % |

Son objetivos aproximados para los fondos. El generador prioriza el oeste colonial entre X −65 y 26 e Y −6 y 60, luego el este de X 90 y finalmente distingue sur y norte por Y 0. La cuadra del terminal suma diez puntos de vegetación en los solares para compensar sus accesos reservados. La geometría de las esquinas, los parrones y el redondeo por casillas afectan el resultado.

## Plazoletas públicas

Se busca un sitio de 9 × 9 por grupo de cinco manzanas cerradas antes del relleno de fachadas. Se excluye la cuadra del Pueblito. La plazoleta tiene salida directa a una vereda norte o sur, adoquín peatonal, dos pimientos, una banca, un farol y sombras de contacto. Se reserva el conjunto y queda libre el paso central. El Pueblito conserva el zaguán, los cinco mostradores y sus pasillos.

## Verificación

- Roslyn externo del SDK 8.0.318, referencias Bee 1900b0aE.dag. Assembly-CSharp y Assembly-CSharp-Editor terminaron con código 0 y cero errores. Salidas en Temp/Manzanas5. git diff --check sin errores de espacios en ambos C#.
- En VicunaCity2026EditModeTests.cs se mantienen los umbrales de cobertura de la ronda 1. Manzanas5_CuatroPatiosConPircasPorCuadra exige al menos cuatro patios distintos por interior, con suelo, tres colisionadores sólidos y sus pircas visibles. Manzanas5_PlazoletasAccesiblesDesdeSuVereda comprueba un mínimo de tres, adoquines en toda la superficie y BFS desde una casilla libre de vereda al centro.
- Simulación externa orientativa en Temp/Manzanas5/check.py con las vías guardadas y huellas aproximadas de puntos de interés. En 35 interiores estimó al menos 12 patios divididos por manzana, cobertura mínima de 54,1 %, tierra descubierta máxima de 16,4 % y siete plazoletas con BFS local favorable. Estimó hasta ocho componentes de techo por cuadra y un mínimo de 80,9 % en los cuatro mayores. El margen de conectividad es estrecho. La comprobación aislada del Pueblito conectó 336 casillas libres y los cinco mostradores.
- Unity quedó cerrado por instrucción del dueño. Faltan la regeneración, la inspección visual de las fachadas estrechas y los claustros, y la ejecución de EditMode, incluidos los recorridos completos, los restos del huerto viejo y la conectividad real de techos. No se modificaron escenas, arte ni metadatos.

## FIX · MANZANAS5_FIX · 17 de diciembre de 2026

El XML de la pasada 30 registró dos fallos de acceso. Reconstruí las cajas sólidas del horneado y reproduje ambos bloqueos con radio 0,35. Para el recorrido urbano excluí los límites antiguos del restaurante.

- **Hospital.** La reserva de llegada quedaba aislada. Las casas Manzana_68_189 y Manzana_71_189 y sus fondos cortaban el camino a Independencia. El plan reserva antes de calcular los frentes un paso de cinco casillas de ancho, X 68..72 e Y 178..189. El adoquín llega a la vereda sin cubrir la red vial.
- **Pueblito.** El patio X 36..65 e Y 64..85 ya se reservaba antes del relleno. Las cajas de los dos faroles de entrada cerraban la fila 67 en combinación con el mobiliario lateral. Trasladé esos faroles a las esquinas sur y amplié la reserva pavimentada detrás de la puerta a X 50..52. La abertura física original conserva el eje X 51.
- **Techos.** Conté 1.000 módulos ocre y 738 de arcilla en la escena anterior. Los RGB medios originales son (135, 53, 38) y (164, 65, 40). Ambos se ven rojos. Apliqué al Tile ocre un multiplicador RGB (0,72, 1, 0,42) para reducir rojo y azul sin editar arte. Los fondos, Baquedano y las prolongaciones usan la misma selección determinista. Las probabilidades actualizadas son 55 % al norte y sur, 50 % al este y 30 % en el oeste colonial. Son probabilidades por selección, no cuotas por superficie. Las fachadas mantienen su arte original.

Roslyn externo del SDK 10.0.401 con referencias Bee 1900b0aE.dag compiló Assembly-CSharp y Assembly-CSharp-Editor con código 0 y cero errores. Hay advertencias. En la simulación externa sobre las cajas anteriores, al desplazar los dos faroles y excluir el relleno del nuevo paso, la BFS de paso 2 alcanzó (70, 180) desde (56, −6). La de paso 1 desde (51, 56) alcanzó los cinco mostradores y todo el eje X 51 entre Y 57 y 64. La simulación no regenera los solares vecinos. Quedan pendientes el nuevo horneado, EditMode y la comparación visual del tono y reparto finales. No ejecuté Unity ni modifiqué pruebas, escenas, arte o metadatos.
