# Luife · Ajuste del cuello

Se respaldaron las cuatro hojas junto a sus originales con el sufijo `_v3_cuello_largo.png`. Se verificó la igualdad byte a byte antes de sustituir los candidatos. Camilo se usó solo como referencia. Sin integración ni ejecución de Unity.

| Hoja y comparativa 2× | Cuello v3 (px) | Cuello ajustado (px) | Bajada de cabeza (px) |
|---|---:|---:|---:|
| [Normal](QA/luife_cuello/rnormal_2x.png) | 0–8 | 0–2 | 1–6 |
| [Chef negro](QA/luife_cuello/rnchef_2x.png) | 1–8 | 0–3 | 1–6 |
| [Chef blanco](QA/luife_cuello/rbchef_2x.png) | 1–8 | 0–3 | 1–6 |
| [Extended](QA/luife_cuello/extended_2x.png) | 3–9 | 2 | 1–7 |

[Mediciones por celda](QA/luife_cuello/medidas.csv) · [Resumen visual](QA/luife_cuello/resumen.png)

Se estimó la altura visible por la distancia vertical inclusiva entre los extremos de los tres tonos de piel del cuello en su zona local. La mano y el cabello pueden ocultar parte de la piel. En las vistas principales de frente pasó de 4 a 2 px, de espalda de 3 a 2 y de perfil de 7–8 a 2. Se desplazó la cabeza en píxeles enteros sin escalar. En poses con manos elevadas la altura de la silueta puede depender de los brazos.

Las tiras comparan v3, ajuste y Camilo en 0, 4, 8, 12, 16, 20, 24 y 28. La línea roja indica el piso. Se revisaron las vistas principales y detalles de las acciones. Los PNG de diagnóstico intermedio en la carpeta de QA no sustituyen las tiras finales.

Se verificaron las 256 celdas de 128 × 128 en cuatro hojas RGBA de 512 × 2048. Todas cambiaron, conservan su límite inferior y coinciden con v3 desde 8 px bajo el extremo inferior del cuello hasta la base. Las celdas 16–31 de las tres hojas principales mantienen 6 px de margen. En Extended se conservó el salto original con márgenes de 6, 16 y 28 px.
