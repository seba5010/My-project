# María · candidata chibi 02

[Lámina de revisión](lamina_chibi_maria.png) · [320 mediciones](CHIBI_MARIA_medidas.csv)

Rehice las cuatro hojas a partir de los dibujos de María con sufijo _realista. Separé las columnas de las tres hojas de 682 px según sus límites proporcionales. Extended ya tenía 512 px de ancho. Conservé el orden de acciones de María y la distribución por dirección de Conny. Los gestos y objetos de las acciones finales siguen siendo propios de María.

## Proporciones

Medí las 64 celdas normales de Conny, Millaray, Nikol, Dafne y Andrea. Las cinco miden 102 px en la celda 0. Normalicé las medidas lineales a esa altura porque las otras poses varían. Las medias usadas como guía fueron 42,60 % de cabeza, 56,35 px de ancho visible a la altura de los hombros y ojos a 28,76 px de la coronilla.

El script estima la línea ocular por contraste cerca de la piel con una altura inicial por personaje y vista. Estima el mentón desde esa línea mediante distancias calibradas visualmente. En espalda usa una proporción por personaje y omite los ojos. El ancho es la mediana de seis filas bajo el mentón e incluye pelo, ropa y accesorios. Son aproximaciones visuales. No acreditan una coincidencia anatómica exacta en cada pose.

Ajusté la escala de forma continua entre coronilla, ojos, mentón, hombros, cintura y suelas para mantener unidos pelo y cuello. En los perfiles ajusté el eje por fase y ensanché las piernas durante la zancada. La ampliación conserva cierta suavidad en lentes y estampado.

## Verificación

- Cuatro PNG RGBA de 512 × 2048, con 4 × 16 celdas de 128 px. En calle y cada uniforme, 56 figuras miden 102 px y 8 miden 101 px con alfa superior a 50. Todas terminan en Y 121 desde arriba.
- En 16–31 de las tres hojas principales comprobé 6 px inferiores y menos de 32 píxeles con alfa superior a 80 en la primera fila visible. Extended mantiene las poses sentadas y los saltos con los pies en el aire. La prueba de menú consulta la hoja normal.
- [Tiras con suelo rojo](../../../Temp/QA_V2/maria/qa_strip_maria.png) en orden calle, negro, blanco y Extended. Comparativas 2× de [poses](../../../Temp/QA_V2/maria/comparativa_2x_poses.png) y [ambos perfiles](../../../Temp/QA_V2/maria/comparativa_2x_perfil.png) en orden Conny, Millaray, Nikol y María.
- Respaldos _chibi_v1 verificados antes de escribir. Copias idénticas byte a byte en Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/maria/ y _Drop_Archive/personajes nuevos/maria/generado/. Retratos y hojas integradas intactos. Revisión estática sin ejecutar Unity.
