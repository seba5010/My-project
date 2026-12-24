# Luife V3 · Candidato sin integrar

Partí de las cuatro hojas reconstruidas de Camilo. Mantuve el orden de poses y usé los cuerpos originales para el repintado. Generé vistas de cabeza con el retrato de Luife y el molde como referencias. Reutilicé esas vistas con ajustes por celda, perfil reflejado, expresión de celebración y variantes al comer y hablar. La dirección de la mirada y la inclinación de cabeza varían menos que en Camilo. Los bolsillos cargo son pequeños a esta escala.

Revisé las 256 celdas a 2× y repetí el ajuste de contornos, cuello, manos, utensilios y platos. Las máscaras de repintado cambian algunos bordes de mangas y manos. No certifico coincidencia píxel a píxel de esas zonas. En la celda 23 de ambos uniformes extendí la suela un píxel para cumplir el margen sin desplazar la pose.

Las cuatro hojas RGBA miden 512 × 2048, con 4 × 16 celdas de 128. Medí el último píxel con alfa positivo. Las 192 poses principales dejan seis filas libres. Extended conserva los saltos con márgenes de 16 y 28 px y seis en las demás poses.

## Tiras QA

Cada tira presenta ocho celdas por fila en orden de lectura. La guía roja marca Y 122.

[Calle](../../../Temp/QA_V2/luife/qa_strip_luife_v3_0.png) · [Chef negro](../../../Temp/QA_V2/luife/qa_strip_luife_v3_1.png) · [Chef blanco](../../../Temp/QA_V2/luife/qa_strip_luife_v3_2.png) · [Extended](../../../Temp/QA_V2/luife/qa_strip_luife_v3_3.png)

Guardé las hojas en Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/luife y en _Drop_Archive/personajes nuevos/luife/generado. Verifiqué por SHA-256 los ocho respaldos _chibi_v2 antes de sustituir los PNG y la igualdad de las cuatro copias finales. Sin integración, cambios de código ni ejecución de Unity. Pendiente de revisión del dueño.
