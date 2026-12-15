# VDC-L4-05 · Auditoría de frames · 15 diciembre 2026

## Lectura para la revisión

Se revisaron 503 PNG y sus importadores. Las alertas son indicios por rectángulo, no reproducciones de fallos en Unity. Una celda puede figurar en varias columnas. El grupo R tiene prioridad porque coincide por GUID y fileID con listas de Resources/Characters o Resources/CharacterExtendedAnimations. No se verificó qué ruta se ejecuta al aparecer.

|Grupo|Celdas|019 borde o vacío|024 cuerpo|025 halo|027 distancia o cambio|
|---|---:|---:|---:|---:|---:|
|R · referenciadas|4160|0|151|2272|4160|
|G · otras generadas|6108|16|1563|4628|6092|
|F · Friends múltiples|3886|2801|3337|1998|1306|

- **019.** Ningún frame R vacío o en contacto. Revisar el primer sprite asignado, la máscara y el orden de render al aparecer. Mario tiene 16 celdas vacías en las dos hojas chef normalizadas G. Verificar si se usan antes de reasignarlas. En F el contacto puede deberse al ajuste de los rectángulos automáticos. Comparar cada límite con los valles de alfa por columna y conservar las piernas de reposo en acciones de torso.
- **024.** Alex y Nico concentran 108 de las 151 alertas R. Ninguna alcanza 20 % de interior con alfa inferior a 230. Comparar sobre fondos claro y oscuro con el color y material del renderer al aparecer. Si el cuerpo pierde opacidad en origen, restaurar solo el interior y preservar el suavizado exterior.
- **025.** Verificar los máximos sobre fondo oscuro y a escala nativa. Si se confirma una franja continua, descontaminar el RGB del margen con el color vecino interior y conservar el alfa. El blanco de la ropa también puede activar el detector.
- **027.** En R hay 3928 celdas con margen exacto de 6 px (0,375 unidades antes de escala) y 232 excepciones de Jump. El último alfa se mantiene estable fuera del salto. Hay 49 alertas P1 de apoyo sólido en índices 0–31. Verificar la suela contra el origen del objeto, sombras y compensación del transform. Si falta compensación, ajustar el desplazamiento visual común y revisar solo las poses desviadas. Respetar BottomCenter de Extended y la trayectoria de salto.

## Inspección visual de muestras

- [Diego Serena](qa_strips/diego_serena.png), G rbchef_reconstructed #50, P2. Corte horizontal entre chaqueta negra y blanca. Revisar procedencia del torso y recomponer con la misma variante antes de utilizarla. Es una discontinuidad interna que el contacto de borde no detecta.
- [Diego Vallenar](qa_strips/diego_vallenar.png), F rbchef #31, P2. El rectángulo mezcla piernas y cabeza de filas distintas. Separar por columna en el valle de alfa. La tira también muestra que algunos rectángulos de la fuente normal contienen columnas enteras. Ninguna de estas dos muestras pertenece a R.

## Alcance y criterios

[CSV completo](frames.csv) con índice desde 0 en orden del .meta, nombre, ID, PPU, rect Unity desde abajo, alineación, pivot crudo y efectivo, caja PNG y bbox local desde arriba con extremos finales exclusivos. Las coordenadas del rect se redondean al píxel. Ningún rect fuera de imagen. R usa 16 PPU. En F hay 297 rects a 28,736841 PPU en Alex rbchef/rnchef y Amaro rbchef. Revisar escala antes de reutilizar.

Se midieron aparte 109 Single (S, incluidos retratos y movimiento_rnormal de Belial) y 225 entradas de Plantilla (T), sin atribuirles defectos de animación. Sin sprites declarados en Friends/mario/movimientos_rnormal (2).png y Friends/zack/movimientos_rbchef.png y movimientos_rnchef.png. Validar segmentación individual antes de uso. No se inventaron celdas ni se reconstruyeron poses. Los índices F pueden representar fragmentos.

- 019 usa alfa positivo en T/B/L/R (arriba/abajo/izquierda/derecha) o bbox vacía. Evidencia en píxeles sólidos máximos de un lado.
- 024 mide el porcentaje con alfa 1–254 en interior (vecindad 3×3 sin ceros). Para evitar marcar alfa 252 como transparencia perceptible se alerta desde 10 % con alfa 1–229. Evidencia en porcentaje débil.
- 025 cuenta píxeles de borde con alfa 1–127 y cada canal RGB ≥230. Alerta desde 3. No exige continuidad.
- 027 mide distancia firmada en px desde pivot al borde inferior del último píxel visible, positiva hacia arriba. Apoyo repite con alfa ≥128. Delta compara apoyo con la celda anterior, incluso entre acciones. Se marca |apoyo| o |delta| >2. El margen común cuenta como comprobación P2. La evidencia indica el rango de apoyo. Sombras y accesorios pueden alterar esta aproximación.
- P0 para R vacío o fuera de hoja (ninguno). P1 para R con ≥3 píxeles sólidos en un lado, interior débil ≥20 %, halo ≥12 o apoyo a más de 2 px del margen 6 en locomoción normal 0–31. P2 para las demás comprobaciones. Las prioridades son de inspección.

## Evidencia por personaje

Cada enlace abre una muestra por grupo y defecto, con inicio normal y máximos. Rojo marca el pivot vertical efectivo y amarillo marca +6 px en R. Las celdas grandes se reducen proporcionalmente. La propuesta del apartado correspondiente al código se aplica a cada fila. Para reproducir en una copia limpia ejecutar con Python 3.10+, Pillow y NumPy primero tools/audit.py y luego tools/report.py.

|Personaje y QA|Grupo y hoja|UAT|Prioridad|Frames|Evidencia|
|---|---|---|---|---|---|
|[alex](qa_strips/alex.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[alex](qa_strips/alex.png)|R movimientos_rnormal_reconstructed|024|P2|0–4, 6–8, 11–12, 14, 16–32, 35–52, 55, 57–63|máx 18.337 %|
|[alex](qa_strips/alex.png)|R movimientos_rnormal_reconstructed|025|P2|3–4, 16, 20, 22, 26, 36, 38–43, 46–47, 53, 57–58|máx 6 px|
|[alex](qa_strips/alex.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 8 px|
|[alex](qa_strips/alex.png)|G movimientos_rbchef_reconstructed|024|P2|3, 5, 11, 13–16, 18–21, 24–25, 27–31, 36–47, 50, 55, 57–63|máx 13.861 %|
|[alex](qa_strips/alex.png)|G movimientos_rbchef_reconstructed|025|P2|1–2, 4–9, 11–13, 16–20, 24–25, 28–30, 33–34, 39–42, 45, 48, 50, 52–53, 57–59, 62|máx 12 px|
|[alex](qa_strips/alex.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[alex](qa_strips/alex.png)|G movimientos_rnchef_reconstructed|024|P2|3, 9, 15, 24–31, 36–47, 50–53, 55, 57–63|máx 16.183 %|
|[alex](qa_strips/alex.png)|G movimientos_rnchef_reconstructed|025|P2|12, 32, 35–36, 40, 47, 57, 59|máx 9 px|
|[alex](qa_strips/alex.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 7 px|
|[alex](qa_strips/alex.png)|G movimientos_rnormal_normalized|024|P2|0–51|máx 21.375 %|
|[alex](qa_strips/alex.png)|G movimientos_rnormal_normalized|027|P2|0–51|8 a 9 px|
|[alex](qa_strips/alex.png)|F movimientos_rbchef|019|P2|93, 95, 97|máx 9 px|
|[alex](qa_strips/alex.png)|F movimientos_rbchef|024|P2|0–64, 66–99|máx 100 %|
|[alex](qa_strips/alex.png)|F movimientos_rbchef|027|P2|0–99|-135.5 a -17.5 px|
|[alex](qa_strips/alex.png)|F movimientos_rnchef|019|P2|83–84, 94, 96|máx 29 px|
|[alex](qa_strips/alex.png)|F movimientos_rnchef|024|P2|0–98|máx 100 %|
|[alex](qa_strips/alex.png)|F movimientos_rnchef|027|P2|0–98|-135.5 a -14.5 px|
|[alex](qa_strips/alex.png)|F movimientos_rnormal|019|P2|92–93, 96, 98, 100|máx 12 px|
|[alex](qa_strips/alex.png)|F movimientos_rnormal|024|P2|0–100|máx 100 %|
|[alex](qa_strips/alex.png)|F movimientos_rnormal|027|P2|0–100|-75 a -8.5 px|
|[amaro](qa_strips/amaro.png)|R movimientos_extended_reconstructed|025|P1|6, 9, 14, 16–17, 25–26, 29–31, 38, 44, 46, 54, 57–58, 60, 62|máx 20 px|
|[amaro](qa_strips/amaro.png)|R movimientos_extended_reconstructed|025|P2|0–5, 7–8, 10, 12–13, 15, 18–24, 28, 32–37, 39–43, 45, 47–53, 55–56, 59, 61, 63|máx 11 px|
|[amaro](qa_strips/amaro.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[amaro](qa_strips/amaro.png)|R movimientos_rnormal_reconstructed|025|P1|0–63|máx 58 px|
|[amaro](qa_strips/amaro.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[amaro](qa_strips/amaro.png)|G movimientos_rbchef_reconstructed|024|P2|12, 16–31, 37–41, 43–47, 50, 52, 56–60, 62|máx 13.685 %|
|[amaro](qa_strips/amaro.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 17 px|
|[amaro](qa_strips/amaro.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[amaro](qa_strips/amaro.png)|G movimientos_rnchef_reconstructed|024|P2|9, 16–20, 22–30, 38–40, 43–44, 47–48, 50–52, 54–61|máx 13.45 %|
|[amaro](qa_strips/amaro.png)|G movimientos_rnchef_reconstructed|025|P2|0–4, 6–12, 16–23, 25–26, 28–29, 32–40, 43–44, 47, 49–50, 52–55, 57–59, 62–63|máx 10 px|
|[amaro](qa_strips/amaro.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 8 px|
|[amaro](qa_strips/amaro.png)|G movimientos_rnormal_normalized|024|P2|0–50, 52–63|máx 26.061 %|
|[amaro](qa_strips/amaro.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 69 px|
|[amaro](qa_strips/amaro.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[amaro](qa_strips/amaro.png)|F movimientos_rbchef|019|P2|86–87|máx 0 px|
|[amaro](qa_strips/amaro.png)|F movimientos_rbchef|024|P2|0–97|máx 100 %|
|[amaro](qa_strips/amaro.png)|F movimientos_rbchef|027|P2|0–97|-135.5 a -3 px|
|[amaro](qa_strips/amaro.png)|F movimientos_rnchef|024|P2|1, 4, 8, 10–15, 33, 36, 42–45, 47, 52–58, 64–76, 78–79, 82–83|máx 37.838 %|
|[amaro](qa_strips/amaro.png)|F movimientos_rnchef|027|P2|0–88|-75 a -7.5 px|
|[amaro](qa_strips/amaro.png)|F movimientos_rnormal|024|P2|3–5, 8, 13, 20, 22, 36–37, 39, 45, 48, 56, 62, 70, 73–75, 78–79|máx 12.173 %|
|[amaro](qa_strips/amaro.png)|F movimientos_rnormal|027|P2|0–79|-75 a -71.5 px|
|[amelia](qa_strips/amelia.png)|R movimientos_rnormal_reconstructed|025|P2|1, 4–5, 7–9, 12–15, 17–26, 28, 30–31, 33, 36–41, 44–45, 47–50, 52, 54, 56–57, 59–63|máx 9 px|
|[amelia](qa_strips/amelia.png)|R movimientos_rnormal_reconstructed|027|P1|16, 22, 24–27|9 a 14 px|
|[amelia](qa_strips/amelia.png)|R movimientos_rnormal_reconstructed|027|P2|0–15, 17–21, 23, 28–63|6 a 8 px|
|[amelia](qa_strips/amelia.png)|G movimientos_amelia_rnormal_reconstructed|025|P2|1, 4–5, 7–9, 12–15, 17–26, 28, 30–31, 33, 36–41, 44–45, 47–50, 52, 54, 56–57, 59–63|máx 9 px|
|[amelia](qa_strips/amelia.png)|G movimientos_amelia_rnormal_reconstructed|027|P2|0–63|6 a 14 px|
|[andrea](qa_strips/andrea.png)|R movimientos_extended_reconstructed|025|P2|5, 17, 21, 25, 29–30, 34, 40, 44, 58, 61, 63|máx 5 px|
|[andrea](qa_strips/andrea.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[andrea](qa_strips/andrea.png)|R movimientos_rnormal_reconstructed|025|P1|0, 2, 5, 13–14, 17, 20, 24, 26, 28, 30–31, 36, 40–43, 45–46, 49, 51, 56, 58–63|máx 26 px|
|[andrea](qa_strips/andrea.png)|R movimientos_rnormal_reconstructed|025|P2|1, 3–4, 6–12, 15–16, 18–19, 21–23, 25, 27, 29, 32–35, 37–39, 44, 47–48, 50, 52–53, 55, 57|máx 11 px|
|[andrea](qa_strips/andrea.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[andrea](qa_strips/andrea.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 30 px|
|[andrea](qa_strips/andrea.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 9 px|
|[andrea](qa_strips/andrea.png)|G movimientos_rnchef_reconstructed|025|P2|0–3, 5–14, 17–18, 20–26, 28–38, 40–59, 61–63|máx 19 px|
|[andrea](qa_strips/andrea.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 9 px|
|[andrea](qa_strips/andrea.png)|G movimientos_rnormal_normalized|024|P2|0, 3, 5, 13–17, 19–38, 40, 44–52, 54–63|máx 18.472 %|
|[andrea](qa_strips/andrea.png)|G movimientos_rnormal_normalized|025|P2|0–36, 38–63|máx 19 px|
|[andrea](qa_strips/andrea.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[andrea](qa_strips/andrea.png)|F movimientos_rbchef|019|P2|0–63|máx 88 px|
|[andrea](qa_strips/andrea.png)|F movimientos_rbchef|024|P2|0–63|máx 29.099 %|
|[andrea](qa_strips/andrea.png)|F movimientos_rbchef|027|P2|60–63|8 a 8 px|
|[andrea](qa_strips/andrea.png)|F movimientos_rnchef|019|P2|0–63|máx 74 px|
|[andrea](qa_strips/andrea.png)|F movimientos_rnchef|024|P2|0–63|máx 24.007 %|
|[andrea](qa_strips/andrea.png)|F movimientos_rnchef|025|P2|0–6, 8–10, 12–13, 15–16, 19–23, 25, 27, 29, 31, 33–44, 46–63|máx 13 px|
|[andrea](qa_strips/andrea.png)|F movimientos_rnchef|027|P2|60–63|6 a 6 px|
|[andrea](qa_strips/andrea.png)|F movimientos_rnormal|019|P2|0–2|máx 0 px|
|[andrea](qa_strips/andrea.png)|F movimientos_rnormal|024|P2|0–2|máx 19.191 %|
|[andrea](qa_strips/andrea.png)|F movimientos_rnormal|027|P2|0–2|-726.5 a -724.5 px|
|[andres_arica](qa_strips/andres_arica.png)|R movimientos_extended_reconstructed|025|P2|0–5, 8, 12, 14, 16–22, 25–26, 29–30, 33–34, 39, 42, 44, 47–49, 51–55, 58–60, 62|máx 8 px|
|[andres_arica](qa_strips/andres_arica.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 28 px|
|[andres_arica](qa_strips/andres_arica.png)|R movimientos_rnormal_reconstructed|025|P1|8–11, 14, 16–23, 29, 34, 38–39, 51–52, 56, 58, 61–63|máx 26 px|
|[andres_arica](qa_strips/andres_arica.png)|R movimientos_rnormal_reconstructed|025|P2|0–7, 12–13, 15, 24–28, 30–33, 35–37, 48–50, 53–55, 57, 59–60|máx 11 px|
|[andres_arica](qa_strips/andres_arica.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 8 px|
|[andres_arica](qa_strips/andres_arica.png)|G movimientos_rbchef_reconstructed|025|P2|0–35, 39–63|máx 23 px|
|[andres_arica](qa_strips/andres_arica.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[andres_arica](qa_strips/andres_arica.png)|G movimientos_rnchef_reconstructed|025|P2|0–10, 12–35, 39–54, 56–63|máx 12 px|
|[andres_arica](qa_strips/andres_arica.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 8 px|
|[andres_arica](qa_strips/andres_arica.png)|G movimientos_rnormal_normalized|024|P2|0–39|máx 37.913 %|
|[andres_arica](qa_strips/andres_arica.png)|G movimientos_rnormal_normalized|027|P2|0–39|8 a 9 px|
|[andres_arica](qa_strips/andres_arica.png)|F movimientos_rbchef|019|P2|0–63|máx 93 px|
|[andres_arica](qa_strips/andres_arica.png)|F movimientos_rbchef|024|P2|0–63|máx 30.019 %|
|[andres_arica](qa_strips/andres_arica.png)|F movimientos_rbchef|027|P2|60–63|9 a 12 px|
|[andres_arica](qa_strips/andres_arica.png)|F movimientos_rnchef|019|P2|0–63|máx 89 px|
|[andres_arica](qa_strips/andres_arica.png)|F movimientos_rnchef|024|P2|0–63|máx 34.069 %|
|[andres_arica](qa_strips/andres_arica.png)|F movimientos_rnchef|027|P2|60–63|4 a 6 px|
|[andres_arica](qa_strips/andres_arica.png)|F movimientos_rnormal|019|P2|0–63|máx 100 px|
|[andres_arica](qa_strips/andres_arica.png)|F movimientos_rnormal|024|P2|0–63|máx 48.546 %|
|[andres_arica](qa_strips/andres_arica.png)|F movimientos_rnormal|027|P2|8–12, 20–24, 46–47, 60–63|0 a 51 px|
|[bastian](qa_strips/bastian.png)|R movimientos_extended_reconstructed|025|P2|40|máx 3 px|
|[bastian](qa_strips/bastian.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[bastian](qa_strips/bastian.png)|R movimientos_rnormal_reconstructed|025|P1|1, 6, 8, 20, 22, 28, 32, 45–47, 61, 63|máx 17 px|
|[bastian](qa_strips/bastian.png)|R movimientos_rnormal_reconstructed|025|P2|0, 2–5, 7, 10–19, 21, 23–27, 29–31, 33–44, 48–60, 62|máx 11 px|
|[bastian](qa_strips/bastian.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[bastian](qa_strips/bastian.png)|G movimientos_rbchef_reconstructed|025|P2|0–41, 43–63|máx 25 px|
|[bastian](qa_strips/bastian.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 8 px|
|[bastian](qa_strips/bastian.png)|G movimientos_rnchef_reconstructed|025|P2|0–8, 10–35, 37–38, 40–41, 43–57, 59–63|máx 15 px|
|[bastian](qa_strips/bastian.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 8 px|
|[bastian](qa_strips/bastian.png)|G movimientos_rnormal_normalized|024|P2|3–7, 10–11, 13–15, 17–47, 52, 54–55, 57, 59–63|máx 18.472 %|
|[bastian](qa_strips/bastian.png)|G movimientos_rnormal_normalized|025|P2|0–2, 5–7, 9–12, 14–16, 19–31, 33–42, 44–52, 54–63|máx 14 px|
|[bastian](qa_strips/bastian.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[bastian](qa_strips/bastian.png)|F movimientos_rbchef|019|P2|0–63|máx 92 px|
|[bastian](qa_strips/bastian.png)|F movimientos_rbchef|024|P2|0–63|máx 28.662 %|
|[bastian](qa_strips/bastian.png)|F movimientos_rbchef|027|P2|60–63|6 a 6 px|
|[bastian](qa_strips/bastian.png)|F movimientos_rnchef|019|P2|0–63|máx 138 px|
|[bastian](qa_strips/bastian.png)|F movimientos_rnchef|024|P2|0–2, 4–63|máx 30.861 %|
|[bastian](qa_strips/bastian.png)|F movimientos_rnchef|027|P2|61|3 a 3 px|
|[bastian](qa_strips/bastian.png)|F movimientos_rnormal|019|P2|0–63|máx 96 px|
|[bastian](qa_strips/bastian.png)|F movimientos_rnormal|024|P2|0–11, 13–63|máx 27.165 %|
|[bastian](qa_strips/bastian.png)|F movimientos_rnormal|025|P2|0–3, 5–10, 12–13, 15–63|máx 17 px|
|[bastian](qa_strips/bastian.png)|F movimientos_rnormal|027|P2|49–50, 60–63|0 a 36 px|
|[belial](qa_strips/belial.png)|R movimientos_extended_reconstructed|025|P2|0–1, 3–9, 14, 16–22, 24–26, 30–31, 33–35, 37–39, 48–58, 60–61, 63|máx 11 px|
|[belial](qa_strips/belial.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[belial](qa_strips/belial.png)|R movimientos_rnormal_reconstructed|025|P1|0–36, 38–52, 55–63|máx 51 px|
|[belial](qa_strips/belial.png)|R movimientos_rnormal_reconstructed|025|P2|37, 53–54|máx 11 px|
|[belial](qa_strips/belial.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[belial](qa_strips/belial.png)|G movimientos_rbchef_reconstructed|024|P2|4–8, 10, 12–15, 17, 19–27, 29–48, 52–53, 57–60, 62–63|máx 16.829 %|
|[belial](qa_strips/belial.png)|G movimientos_rbchef_reconstructed|025|P2|0–21, 23, 25–33, 35–37, 41–47, 51–52, 54–63|máx 13 px|
|[belial](qa_strips/belial.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 15 px|
|[belial](qa_strips/belial.png)|G movimientos_rnchef_normalized|024|P2|4–8, 13–15, 17, 20–23, 25–26, 29, 31–32, 36–42, 44–47, 52–53, 57–59, 63|máx 16.698 %|
|[belial](qa_strips/belial.png)|G movimientos_rnchef_normalized|027|P2|0–63|-56 a -46 px|
|[belial](qa_strips/belial.png)|G movimientos_rnchef_reconstructed|024|P2|5–6, 16–31, 33, 36–45, 47–48, 51, 58–59, 63|máx 14.415 %|
|[belial](qa_strips/belial.png)|G movimientos_rnchef_reconstructed|025|P2|12–15, 21, 29, 42–43, 46–47, 58–59|máx 13 px|
|[belial](qa_strips/belial.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 9 px|
|[belial](qa_strips/belial.png)|G movimientos_rnormal_normalized|024|P2|1–4, 6–8, 11–19, 21–26, 28–33, 35–52, 54–61, 63|máx 16.821 %|
|[belial](qa_strips/belial.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 40 px|
|[belial](qa_strips/belial.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[belial](qa_strips/belial.png)|F movimientos_rbchef|024|P2|4–8, 13–15, 17, 20–23, 25–26, 29, 31–32, 36–42, 44–47, 52–53, 57–59, 63|máx 16.698 %|
|[belial](qa_strips/belial.png)|F movimientos_rbchef|027|P2|0–63|-56 a -46 px|
|[belial](qa_strips/belial.png)|F movimientos_rnchef|024|P2|5–6, 13, 20, 28–33, 35|máx 15.377 %|
|[belial](qa_strips/belial.png)|F movimientos_rnchef|027|P2|0–51|-56 a -53 px|
|[belial](qa_strips/belial.png)|F movimientos_rnormal|019|P2|0–63|máx 68 px|
|[belial](qa_strips/belial.png)|F movimientos_rnormal|024|P2|0–52, 54–63|máx 23.753 %|
|[belial](qa_strips/belial.png)|F movimientos_rnormal|025|P2|0–63|máx 46 px|
|[belial](qa_strips/belial.png)|F movimientos_rnormal|027|P2|60–63|11 a 11 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|R movimientos_rnormal_reconstructed|025|P1|17, 23, 31, 44–47, 50–51, 57, 61, 63|máx 20 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|R movimientos_rnormal_reconstructed|025|P2|0–1, 3–7, 9–16, 18–22, 24–30, 32–43, 48–49, 52–56, 58–60, 62|máx 11 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|G movimientos_rbchef_reconstructed|024|P2|51|máx 10.362 %|
|[benja_bacaba](qa_strips/benja_bacaba.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 26 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 9 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|G movimientos_rnchef_reconstructed|025|P2|0–2, 4–6, 10–14, 16–28, 30, 32–47, 49–63|máx 14 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 8 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|G movimientos_rnormal_normalized|024|P2|13–15, 20–24, 28–31, 36–47, 51, 53, 56, 60, 63|máx 14.137 %|
|[benja_bacaba](qa_strips/benja_bacaba.png)|G movimientos_rnormal_normalized|025|P2|0–12, 15–31, 33–35, 37–63|máx 16 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|F movimientos_rbchef|019|P2|0–1|máx 0 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|F movimientos_rbchef|024|P2|0–1|máx 25.104 %|
|[benja_bacaba](qa_strips/benja_bacaba.png)|F movimientos_rbchef|027|P2|0–1|-734.5 a -734.5 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|F movimientos_rnchef|019|P2|0–2|máx 20 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|F movimientos_rnchef|024|P2|0–3|máx 100 %|
|[benja_bacaba](qa_strips/benja_bacaba.png)|F movimientos_rnchef|027|P2|0–2|-753.5 a -752.5 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|F movimientos_rnormal|019|P2|1–2|máx 10 px|
|[benja_bacaba](qa_strips/benja_bacaba.png)|F movimientos_rnormal|024|P2|0–2|máx 18.606 %|
|[benja_bacaba](qa_strips/benja_bacaba.png)|F movimientos_rnormal|027|P2|0–2|-753 a -752.5 px|
|[bruno](qa_strips/bruno.png)|R movimientos_rnormal_reconstructed|025|P2|0, 3–7, 9, 12, 14, 18, 20–21, 23, 26, 28, 30–35, 42–44, 47, 49–50, 55–57, 59–61, 63|máx 10 px|
|[bruno](qa_strips/bruno.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 8 px|
|[bruno](qa_strips/bruno.png)|G movimientos_bruno_rnormal_reconstructed|025|P2|0, 3–7, 9, 12, 14, 18, 20–21, 23, 26, 28, 30–35, 42–44, 47, 49–50, 55–57, 59–61, 63|máx 10 px|
|[bruno](qa_strips/bruno.png)|G movimientos_bruno_rnormal_reconstructed|027|P2|0–63|6 a 8 px|
|[camilo](qa_strips/camilo.png)|R movimientos_extended_reconstructed|025|P2|12, 22, 26, 29–30, 37, 43, 47, 49, 52, 55|máx 5 px|
|[camilo](qa_strips/camilo.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[camilo](qa_strips/camilo.png)|R movimientos_rnormal_reconstructed|025|P1|1, 3–5, 42–43|máx 16 px|
|[camilo](qa_strips/camilo.png)|R movimientos_rnormal_reconstructed|025|P2|0, 6–7, 13, 40–41, 52, 54|máx 11 px|
|[camilo](qa_strips/camilo.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[camilo](qa_strips/camilo.png)|G movimientos_rbchef_reconstructed|025|P2|0–1, 3–7, 13, 40–43, 52, 54|máx 16 px|
|[camilo](qa_strips/camilo.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[camilo](qa_strips/camilo.png)|G movimientos_rnchef_reconstructed|025|P2|0–1, 3–7, 13, 40–43, 52, 54|máx 16 px|
|[camilo](qa_strips/camilo.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 7 px|
|[camilo](qa_strips/camilo.png)|G movimientos_rnormal_normalized|025|P2|0–49, 55–63|máx 28 px|
|[camilo](qa_strips/camilo.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[carlos](qa_strips/carlos.png)|R movimientos_extended_reconstructed|025|P2|3, 6, 8, 11, 15–16, 22, 36, 40–41, 43–45, 49, 57–58, 60, 62|máx 5 px|
|[carlos](qa_strips/carlos.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[carlos](qa_strips/carlos.png)|R movimientos_rnormal_reconstructed|024|P2|10, 18, 21, 24, 27, 29, 37, 39, 42, 45, 58, 63|máx 10.907 %|
|[carlos](qa_strips/carlos.png)|R movimientos_rnormal_reconstructed|025|P1|4, 9–12, 14–15, 17–18, 20–21, 23–24, 28, 34, 39, 43, 51–52, 54–55, 58–59, 61, 63|máx 26 px|
|[carlos](qa_strips/carlos.png)|R movimientos_rnormal_reconstructed|025|P2|0–3, 5–8, 13, 19, 22, 25–27, 29–33, 35–38, 40–42, 44–45, 47–50, 53, 56–57, 60, 62|máx 11 px|
|[carlos](qa_strips/carlos.png)|R movimientos_rnormal_reconstructed|027|P1|1–2, 9–11, 16–19, 24, 26–27|9 a 10 px|
|[carlos](qa_strips/carlos.png)|R movimientos_rnormal_reconstructed|027|P2|0, 3–8, 12–15, 20–23, 25, 28–63|6 a 10 px|
|[carlos](qa_strips/carlos.png)|G movimientos_rbchef_reconstructed|025|P2|0–45, 48–58, 60–63|máx 44 px|
|[carlos](qa_strips/carlos.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 10 px|
|[carlos](qa_strips/carlos.png)|G movimientos_rnchef_reconstructed|025|P2|0–45, 48, 50–51, 53–54, 56–63|máx 20 px|
|[carlos](qa_strips/carlos.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 10 px|
|[carlos](qa_strips/carlos.png)|G movimientos_rnormal_normalized|024|P2|0–59|máx 25.997 %|
|[carlos](qa_strips/carlos.png)|G movimientos_rnormal_normalized|025|P2|0–4, 6, 8–59|máx 21 px|
|[carlos](qa_strips/carlos.png)|G movimientos_rnormal_normalized|027|P2|0–59|8 a 9 px|
|[carlos](qa_strips/carlos.png)|F movimientos_rbchef|019|P2|0–63|máx 128 px|
|[carlos](qa_strips/carlos.png)|F movimientos_rbchef|024|P2|0–63|máx 54.553 %|
|[carlos](qa_strips/carlos.png)|F movimientos_rbchef|027|P2|60–63|20 a 70 px|
|[carlos](qa_strips/carlos.png)|F movimientos_rnchef|019|P2|0–10, 12–14, 17–22, 24–34, 36–46, 48–58, 60–63|vacío|
|[carlos](qa_strips/carlos.png)|F movimientos_rnchef|024|P2|1–2, 5–6, 9–10, 13–14, 17–18, 21–22, 25–26, 29–30, 33–34, 37–38, 41–42, 45–46, 49–50, 53–54, 56–58, 61–62|máx 100 %|
|[carlos](qa_strips/carlos.png)|F movimientos_rnchef|027|P2|56–57, 61–62|0 a 36 px|
|[carlos](qa_strips/carlos.png)|F movimientos_rnormal|019|P2|0–63|máx 64 px|
|[carlos](qa_strips/carlos.png)|F movimientos_rnormal|024|P2|0–63|máx 32.679 %|
|[carlos](qa_strips/carlos.png)|F movimientos_rnormal|025|P2|0–4, 6, 8–15, 17–63|máx 22 px|
|[carlos](qa_strips/carlos.png)|F movimientos_rnormal|027|P2|0–2, 4–8, 21–23, 45–48, 60–63|0 a 56 px|
|[conny](qa_strips/conny.png)|R movimientos_extended_reconstructed|025|P2|46|máx 3 px|
|[conny](qa_strips/conny.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[conny](qa_strips/conny.png)|R movimientos_rnormal_reconstructed|025|P1|1, 4, 20–21, 25–26, 30–31, 35, 43–47, 49–52, 57–60, 62–63|máx 28 px|
|[conny](qa_strips/conny.png)|R movimientos_rnormal_reconstructed|025|P2|0, 2–3, 5–19, 22–24, 27–29, 32–34, 36–42, 48, 53–56, 61|máx 11 px|
|[conny](qa_strips/conny.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[conny](qa_strips/conny.png)|G movimientos_rbchef_reconstructed|024|P2|60|máx 10.306 %|
|[conny](qa_strips/conny.png)|G movimientos_rbchef_reconstructed|025|P2|4, 6–7, 10, 12, 14–16, 19–21, 23, 25–26, 28–31, 34, 37–39, 41, 43–44, 46–48, 52, 56–57, 59, 62|máx 9 px|
|[conny](qa_strips/conny.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 8 px|
|[conny](qa_strips/conny.png)|G movimientos_rnchef_reconstructed|024|P2|8, 12–15, 23, 37, 39–40, 42–43, 45–47, 60–63|máx 12.275 %|
|[conny](qa_strips/conny.png)|G movimientos_rnchef_reconstructed|025|P2|4, 7, 10, 12, 26, 31, 39, 46, 54, 60, 62|máx 6 px|
|[conny](qa_strips/conny.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 7 px|
|[conny](qa_strips/conny.png)|G movimientos_rnormal_normalized|024|P2|3, 5, 8, 11–31, 34–47, 49, 51–63|máx 19.764 %|
|[conny](qa_strips/conny.png)|G movimientos_rnormal_normalized|025|P2|0–7, 9–50, 52–63|máx 20 px|
|[conny](qa_strips/conny.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[conny](qa_strips/conny.png)|F movimientos_rbchef|027|P2|0–63|-56 a -54 px|
|[conny](qa_strips/conny.png)|F movimientos_rnchef|024|P2|12–15, 23, 39–40, 42–43, 45–46, 61–63|máx 11.914 %|
|[conny](qa_strips/conny.png)|F movimientos_rnchef|027|P2|0–63|-56 a -54 px|
|[conny](qa_strips/conny.png)|F movimientos_rnormal|024|P2|14, 20–23, 27, 29, 31, 40–42, 44–46|máx 15.713 %|
|[conny](qa_strips/conny.png)|F movimientos_rnormal|027|P2|0–63|-56 a -47.5 px|
|[dafne](qa_strips/dafne.png)|R movimientos_extended_reconstructed|025|P2|18, 20–21, 26, 30–31, 38, 45–46, 57–58, 62–63|máx 7 px|
|[dafne](qa_strips/dafne.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[dafne](qa_strips/dafne.png)|R movimientos_rnormal_reconstructed|025|P1|2–3, 5, 7, 22, 29–31, 33–34, 37, 41–42, 44–48, 51, 56–58, 60–63|máx 21 px|
|[dafne](qa_strips/dafne.png)|R movimientos_rnormal_reconstructed|025|P2|0–1, 4, 6, 8–21, 23–28, 32, 35–36, 38–40, 43, 49–50, 52–55, 59|máx 11 px|
|[dafne](qa_strips/dafne.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[dafne](qa_strips/dafne.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 28 px|
|[dafne](qa_strips/dafne.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[dafne](qa_strips/dafne.png)|G movimientos_rnchef_reconstructed|025|P2|0–11, 13–23, 25–29, 31–35, 37–42, 44–54, 56–61, 63|máx 15 px|
|[dafne](qa_strips/dafne.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 9 px|
|[dafne](qa_strips/dafne.png)|G movimientos_rnormal_normalized|024|P2|0, 3–4, 6, 8, 11, 21–22, 25–26, 28–31, 36–39, 41–48, 51, 55–63|máx 16.194 %|
|[dafne](qa_strips/dafne.png)|G movimientos_rnormal_normalized|025|P2|0–30, 32–63|máx 19 px|
|[dafne](qa_strips/dafne.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[dafne](qa_strips/dafne.png)|F movimientos_rbchef|019|P2|0–63|máx 87 px|
|[dafne](qa_strips/dafne.png)|F movimientos_rbchef|024|P2|0–6, 8–47, 50, 52, 54–63|máx 25.22 %|
|[dafne](qa_strips/dafne.png)|F movimientos_rbchef|025|P2|0–63|máx 26 px|
|[dafne](qa_strips/dafne.png)|F movimientos_rbchef|027|P2|60–63|6 a 6 px|
|[dafne](qa_strips/dafne.png)|F movimientos_rnchef|019|P2|0–63|máx 74 px|
|[dafne](qa_strips/dafne.png)|F movimientos_rnchef|024|P2|1–3, 5, 7, 9–35, 37–47, 49–63|máx 22.688 %|
|[dafne](qa_strips/dafne.png)|F movimientos_rnchef|025|P2|0–63|máx 24 px|
|[dafne](qa_strips/dafne.png)|F movimientos_rnchef|027|P2|58–63|3 a 12 px|
|[dafne](qa_strips/dafne.png)|F movimientos_rnormal|019|P2|0–63|máx 73 px|
|[dafne](qa_strips/dafne.png)|F movimientos_rnormal|024|P2|0–7, 9–63|máx 23.086 %|
|[dafne](qa_strips/dafne.png)|F movimientos_rnormal|025|P2|0–63|máx 23 px|
|[dafne](qa_strips/dafne.png)|F movimientos_rnormal|027|P2|49–50, 60–63|0 a 26 px|
|[dana](qa_strips/dana.png)|R movimientos_extended_reconstructed|025|P2|12, 60–61|máx 3 px|
|[dana](qa_strips/dana.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[dana](qa_strips/dana.png)|R movimientos_rnormal_reconstructed|025|P1|4, 6–8, 12–13, 18, 21, 26, 29, 32, 34, 38, 41–42, 44, 46–47, 50–51, 56–63|máx 27 px|
|[dana](qa_strips/dana.png)|R movimientos_rnormal_reconstructed|025|P2|0–3, 5, 9–11, 14–17, 19–20, 22–25, 27–28, 30–31, 33, 35–37, 39–40, 43, 45, 48–49, 52–55|máx 11 px|
|[dana](qa_strips/dana.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[dana](qa_strips/dana.png)|G movimientos_rbchef_reconstructed|024|P2|8, 10, 12–15|máx 16.349 %|
|[dana](qa_strips/dana.png)|G movimientos_rbchef_reconstructed|025|P2|1, 33, 36–39, 42, 45–46, 50, 52, 61|máx 13 px|
|[dana](qa_strips/dana.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[dana](qa_strips/dana.png)|G movimientos_rnchef_reconstructed|024|P2|0, 4–5, 12–31, 42–44, 46–47, 58, 60, 62–63|máx 16.382 %|
|[dana](qa_strips/dana.png)|G movimientos_rnchef_reconstructed|025|P2|36–39|máx 13 px|
|[dana](qa_strips/dana.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 7 px|
|[dana](qa_strips/dana.png)|G movimientos_rnormal_normalized|024|P2|4–7, 10–11, 14–16, 18–19, 22–23, 25–26, 28–31, 37–47, 56, 60, 62|máx 15.057 %|
|[dana](qa_strips/dana.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 21 px|
|[dana](qa_strips/dana.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[dana](qa_strips/dana.png)|F movimientos_rbchef|024|P2|8|máx 10.312 %|
|[dana](qa_strips/dana.png)|F movimientos_rbchef|027|P2|0–47|-56 a -54 px|
|[dana](qa_strips/dana.png)|F movimientos_rnchef|024|P2|0, 4, 13–15, 17–23, 30–31, 42, 46–47|máx 14.728 %|
|[dana](qa_strips/dana.png)|F movimientos_rnchef|027|P2|0–47|-56 a -54 px|
|[dana](qa_strips/dana.png)|F movimientos_rnormal|024|P2|4, 6, 9–15, 21–23, 31, 40–41, 43–45, 47|máx 13.559 %|
|[dana](qa_strips/dana.png)|F movimientos_rnormal|027|P2|0–63|-56 a -52 px|
|[diego_serena](qa_strips/diego_serena.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[diego_serena](qa_strips/diego_serena.png)|R movimientos_rnormal_reconstructed|024|P2|20–23, 54|máx 11.049 %|
|[diego_serena](qa_strips/diego_serena.png)|R movimientos_rnormal_reconstructed|025|P2|2–3, 5, 7–14, 18–23, 28, 54|máx 7 px|
|[diego_serena](qa_strips/diego_serena.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[diego_serena](qa_strips/diego_serena.png)|G movimientos_rbchef_reconstructed|025|P2|0–6, 8–50, 52–63|máx 23 px|
|[diego_serena](qa_strips/diego_serena.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 9 px|
|[diego_serena](qa_strips/diego_serena.png)|G movimientos_rnchef_reconstructed|025|P2|0–6, 8–50, 52–63|máx 23 px|
|[diego_serena](qa_strips/diego_serena.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 9 px|
|[diego_serena](qa_strips/diego_serena.png)|G movimientos_rnormal_normalized|024|P2|0–63|máx 30.537 %|
|[diego_serena](qa_strips/diego_serena.png)|G movimientos_rnormal_normalized|025|P2|4, 9, 16–18, 20–21, 23, 26, 28, 36, 40, 42–47, 51, 58, 60–61, 63|máx 9 px|
|[diego_serena](qa_strips/diego_serena.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 10 px|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rbchef|019|P2|0–63|máx 70 px|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rbchef|024|P2|0–63|máx 29.223 %|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rbchef|025|P2|0–63|máx 143 px|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rnchef|019|P2|0–63|máx 79 px|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rnchef|024|P2|0–63|máx 28.28 %|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rnchef|025|P2|0–49, 51–63|máx 14 px|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rnchef|027|P2|49–50, 60–63|0 a 22 px|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rnormal|019|P2|0–2, 4, 7|máx 23 px|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rnormal|024|P2|0–2, 4|máx 25.244 %|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rnormal|025|P2|0–2, 4|máx 22 px|
|[diego_serena](qa_strips/diego_serena.png)|F movimientos_rnormal|027|P2|0–2, 4|-486 a -486 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|R movimientos_extended_reconstructed|025|P2|4, 9, 28, 47, 60|máx 4 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|R movimientos_rnormal_reconstructed|025|P1|1, 3–4, 16, 18, 20, 25, 30–32, 41–43, 45–47, 54, 56–58, 62–63|máx 25 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|R movimientos_rnormal_reconstructed|025|P2|0, 2, 5–15, 17, 19, 21–24, 26–29, 33–40, 44, 48–52, 55, 59–61|máx 11 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 49 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|G movimientos_rnchef_reconstructed|024|P2|61|máx 10.518 %|
|[diego_vallenar](qa_strips/diego_vallenar.png)|G movimientos_rnchef_reconstructed|025|P2|0–63|máx 23 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 9 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|G movimientos_rnormal_normalized|024|P2|0–25, 27–48, 50–63|máx 25.789 %|
|[diego_vallenar](qa_strips/diego_vallenar.png)|G movimientos_rnormal_normalized|025|P2|0–11, 13–32, 34–52, 54–63|máx 19 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rbchef|019|P2|0–63|máx 85 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rbchef|024|P2|0–63|máx 32.152 %|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rbchef|025|P2|0–63|máx 37 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rbchef|027|P2|49–51, 59–60, 62–63|0 a 19 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rnchef|019|P2|0–63|máx 71 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rnchef|024|P2|0–63|máx 29.864 %|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rnchef|025|P2|0–2, 4–14, 16–18, 20–63|máx 18 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rnormal|019|P2|0–3, 5|máx 0 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rnormal|024|P2|0–5|máx 21.64 %|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rnormal|025|P2|0–5|máx 101 px|
|[diego_vallenar](qa_strips/diego_vallenar.png)|F movimientos_rnormal|027|P2|0–5|-526.5 a -57.5 px|
|[duvan](qa_strips/duvan.png)|R movimientos_extended_reconstructed|025|P2|1–2, 6, 8–9, 12–13, 17–18, 20–22, 24, 26–28, 30–47, 49, 51, 53–63|máx 10 px|
|[duvan](qa_strips/duvan.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[duvan](qa_strips/duvan.png)|R movimientos_rnormal_reconstructed|024|P2|16|máx 10.059 %|
|[duvan](qa_strips/duvan.png)|R movimientos_rnormal_reconstructed|025|P1|0–16, 19, 23–53, 55–63|máx 53 px|
|[duvan](qa_strips/duvan.png)|R movimientos_rnormal_reconstructed|025|P2|54|máx 7 px|
|[duvan](qa_strips/duvan.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[duvan](qa_strips/duvan.png)|G movimientos_rbchef_reconstructed|024|P2|16, 19, 24, 27, 55, 61–63|máx 14.429 %|
|[duvan](qa_strips/duvan.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 47 px|
|[duvan](qa_strips/duvan.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 14 px|
|[duvan](qa_strips/duvan.png)|G movimientos_rnchef_reconstructed|025|P2|0–63|máx 18 px|
|[duvan](qa_strips/duvan.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 8 px|
|[duvan](qa_strips/duvan.png)|G movimientos_rnormal_normalized|024|P2|0–63|máx 32.254 %|
|[duvan](qa_strips/duvan.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 45 px|
|[duvan](qa_strips/duvan.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[duvan](qa_strips/duvan.png)|F movimientos_rbchef|019|P2|0–63|máx 74 px|
|[duvan](qa_strips/duvan.png)|F movimientos_rbchef|024|P2|0–63|máx 39.601 %|
|[duvan](qa_strips/duvan.png)|F movimientos_rbchef|025|P2|0–63|máx 48 px|
|[duvan](qa_strips/duvan.png)|F movimientos_rnchef|019|P2|0–63|máx 75 px|
|[duvan](qa_strips/duvan.png)|F movimientos_rnchef|024|P2|0–63|máx 32.639 %|
|[duvan](qa_strips/duvan.png)|F movimientos_rnchef|025|P2|0–40, 42–63|máx 13 px|
|[duvan](qa_strips/duvan.png)|F movimientos_rnchef|027|P2|49–50, 60–63|0 a 22 px|
|[duvan](qa_strips/duvan.png)|F movimientos_rnormal|019|P2|0–63|máx 60 px|
|[duvan](qa_strips/duvan.png)|F movimientos_rnormal|024|P2|0–63|máx 33.393 %|
|[duvan](qa_strips/duvan.png)|F movimientos_rnormal|025|P2|0–63|máx 49 px|
|[duvan](qa_strips/duvan.png)|F movimientos_rnormal|027|P2|49–51|0 a 20 px|
|[elena](qa_strips/elena.png)|R movimientos_rnormal_reconstructed|024|P2|38|máx 11.179 %|
|[elena](qa_strips/elena.png)|R movimientos_rnormal_reconstructed|025|P2|23, 28, 44, 58|máx 4 px|
|[elena](qa_strips/elena.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[elena](qa_strips/elena.png)|G movimientos_elena_rnormal_reconstructed|024|P2|38|máx 11.179 %|
|[elena](qa_strips/elena.png)|G movimientos_elena_rnormal_reconstructed|025|P2|23, 28, 44, 58|máx 4 px|
|[elena](qa_strips/elena.png)|G movimientos_elena_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[erin](qa_strips/erin.png)|R movimientos_extended_reconstructed|025|P2|1, 19, 22, 28, 31, 39–40, 52, 62–63|máx 6 px|
|[erin](qa_strips/erin.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[erin](qa_strips/erin.png)|R movimientos_rnormal_reconstructed|025|P1|2–3, 23, 26, 28, 31, 35, 40–41, 45–47, 50, 52, 56, 59–63|máx 22 px|
|[erin](qa_strips/erin.png)|R movimientos_rnormal_reconstructed|025|P2|0–1, 4–22, 24–25, 27, 29–30, 32–34, 36–39, 42–44, 48–49, 51, 53–55, 57–58|máx 11 px|
|[erin](qa_strips/erin.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[erin](qa_strips/erin.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 23 px|
|[erin](qa_strips/erin.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[erin](qa_strips/erin.png)|G movimientos_rnchef_reconstructed|025|P2|0–35, 52, 54, 56–59|máx 21 px|
|[erin](qa_strips/erin.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 10 px|
|[erin](qa_strips/erin.png)|G movimientos_rnormal_normalized|024|P2|0–53, 55–59, 61–63|máx 21.674 %|
|[erin](qa_strips/erin.png)|G movimientos_rnormal_normalized|025|P2|0–1, 4–8, 12, 14–17, 19–34, 36–49, 51–52, 54–61, 63|máx 14 px|
|[erin](qa_strips/erin.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[erin](qa_strips/erin.png)|F movimientos_rbchef|019|P2|0–4, 7|máx 1 px|
|[erin](qa_strips/erin.png)|F movimientos_rbchef|024|P2|0–1, 3–4, 7|máx 100 %|
|[erin](qa_strips/erin.png)|F movimientos_rbchef|025|P2|0–1, 3–4|máx 131 px|
|[erin](qa_strips/erin.png)|F movimientos_rbchef|027|P2|0–1, 3–4|-504.5 a -504.5 px|
|[erin](qa_strips/erin.png)|F movimientos_rnchef|019|P2|0–63|máx 60 px|
|[erin](qa_strips/erin.png)|F movimientos_rnchef|024|P2|0–63|máx 36.69 %|
|[erin](qa_strips/erin.png)|F movimientos_rnchef|025|P2|0, 3–17, 19, 21–39, 41, 43–45, 47–63|máx 24 px|
|[erin](qa_strips/erin.png)|F movimientos_rnchef|027|P2|62–63|1 a 4 px|
|[erin](qa_strips/erin.png)|F movimientos_rnormal|019|P2|0–63|máx 82 px|
|[erin](qa_strips/erin.png)|F movimientos_rnormal|024|P2|0–63|máx 27.813 %|
|[erin](qa_strips/erin.png)|F movimientos_rnormal|025|P2|0–4, 8, 10–12, 15, 17, 19–30, 32, 36–49, 51–63|máx 12 px|
|[erin](qa_strips/erin.png)|F movimientos_rnormal|027|P2|49–50, 60–63|0 a 25 px|
|[jorge](qa_strips/jorge.png)|R movimientos_extended_reconstructed|025|P2|8, 12–13, 15, 17, 21–22, 26, 28, 30, 34, 41, 46, 49, 53, 63|máx 9 px|
|[jorge](qa_strips/jorge.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[jorge](qa_strips/jorge.png)|R movimientos_rnormal_reconstructed|025|P1|0–1, 5–6, 9, 14–15, 17–20, 29–31, 33–35, 42–43, 45–48, 53–54, 56–58, 61–63|máx 21 px|
|[jorge](qa_strips/jorge.png)|R movimientos_rnormal_reconstructed|025|P2|2–4, 7–8, 10–13, 16, 21–28, 32, 36–41, 44, 49–52, 55, 59–60|máx 11 px|
|[jorge](qa_strips/jorge.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[jorge](qa_strips/jorge.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 60 px|
|[jorge](qa_strips/jorge.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[jorge](qa_strips/jorge.png)|G movimientos_rnchef_reconstructed|024|P2|60|máx 10.284 %|
|[jorge](qa_strips/jorge.png)|G movimientos_rnchef_reconstructed|025|P2|0–1, 4–7, 11–35, 37–38, 40–59, 61–63|máx 10 px|
|[jorge](qa_strips/jorge.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 8 px|
|[jorge](qa_strips/jorge.png)|G movimientos_rnormal_normalized|024|P2|0–63|máx 25.791 %|
|[jorge](qa_strips/jorge.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 24 px|
|[jorge](qa_strips/jorge.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[jorge](qa_strips/jorge.png)|F movimientos_rbchef|019|P2|0–63|máx 101 px|
|[jorge](qa_strips/jorge.png)|F movimientos_rbchef|024|P2|1–2, 4–50, 52–63|máx 20.625 %|
|[jorge](qa_strips/jorge.png)|F movimientos_rbchef|025|P2|0–63|máx 183 px|
|[jorge](qa_strips/jorge.png)|F movimientos_rbchef|027|P2|62–63|0 a 8 px|
|[jorge](qa_strips/jorge.png)|F movimientos_rnchef|019|P2|0–63|máx 91 px|
|[jorge](qa_strips/jorge.png)|F movimientos_rnchef|024|P2|0–63|máx 28.134 %|
|[jorge](qa_strips/jorge.png)|F movimientos_rnchef|025|P2|1–7, 9–15, 17, 19–23, 25, 28–32, 34, 36–42, 45–47, 49–63|máx 11 px|
|[jorge](qa_strips/jorge.png)|F movimientos_rnchef|027|P2|60–63|5 a 9 px|
|[jorge](qa_strips/jorge.png)|F movimientos_rnormal|019|P2|35, 44–46|máx 47 px|
|[jorge](qa_strips/jorge.png)|F movimientos_rnormal|024|P2|0–15, 17–46|máx 26.21 %|
|[jorge](qa_strips/jorge.png)|F movimientos_rnormal|025|P2|35, 39–42, 44|máx 24 px|
|[jorge](qa_strips/jorge.png)|F movimientos_rnormal|027|P2|0–46|-379 a -47.5 px|
|[juan](qa_strips/juan.png)|R movimientos_extended_reconstructed|025|P1|0, 28, 41|máx 15 px|
|[juan](qa_strips/juan.png)|R movimientos_extended_reconstructed|025|P2|1, 3–4, 6–10, 14, 17–18, 21–22, 25–26, 31, 38, 40, 42, 48–54, 56–58, 60–63|máx 11 px|
|[juan](qa_strips/juan.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 28 px|
|[juan](qa_strips/juan.png)|R movimientos_rnormal_reconstructed|024|P2|17, 25|máx 10.245 %|
|[juan](qa_strips/juan.png)|R movimientos_rnormal_reconstructed|025|P1|3–6, 8, 10–14, 16, 18, 20–21, 28–31, 35, 38, 41–42, 52–53, 55|máx 22 px|
|[juan](qa_strips/juan.png)|R movimientos_rnormal_reconstructed|025|P2|0–2, 7, 9, 15, 17, 19, 22–23, 25–26, 32–34, 36–37, 39–40, 43, 51, 54|máx 11 px|
|[juan](qa_strips/juan.png)|R movimientos_rnormal_reconstructed|027|P1|16, 21, 23|9 a 9 px|
|[juan](qa_strips/juan.png)|R movimientos_rnormal_reconstructed|027|P2|0–15, 17–20, 22, 24–63|6 a 10 px|
|[juan](qa_strips/juan.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 96 px|
|[juan](qa_strips/juan.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 8 px|
|[juan](qa_strips/juan.png)|G movimientos_rnchef_reconstructed|025|P2|0–9, 11–37, 39–59|máx 18 px|
|[juan](qa_strips/juan.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 9 px|
|[juan](qa_strips/juan.png)|G movimientos_rnormal_normalized|024|P2|17–18, 21–22, 25, 28, 39, 42, 45–46, 49, 57–58, 60, 63|máx 11.199 %|
|[juan](qa_strips/juan.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 42 px|
|[juan](qa_strips/juan.png)|G movimientos_rnormal_normalized|027|P2|0–63|9 a 13 px|
|[juan](qa_strips/juan.png)|F movimientos|019|P2|0–63|máx 71 px|
|[juan](qa_strips/juan.png)|F movimientos|024|P2|0–63|máx 32.617 %|
|[juan](qa_strips/juan.png)|F movimientos|025|P2|0–63|máx 44 px|
|[juan](qa_strips/juan.png)|F movimientos_rbchef|019|P2|0–63|máx 107 px|
|[juan](qa_strips/juan.png)|F movimientos_rbchef|024|P2|0–63|máx 30.503 %|
|[juan](qa_strips/juan.png)|F movimientos_rbchef|025|P2|0–63|máx 337 px|
|[juan](qa_strips/juan.png)|F movimientos_rbchef|027|P2|60–63|15 a 23 px|
|[juan](qa_strips/juan.png)|F movimientos_rnchef|019|P2|0–63|máx 75 px|
|[juan](qa_strips/juan.png)|F movimientos_rnchef|024|P2|0–63|máx 26.638 %|
|[juan](qa_strips/juan.png)|F movimientos_rnchef|025|P2|0–3, 5–8, 10–15, 19–23, 25–26, 28–31, 33–36, 40–47, 49–56, 58–63|máx 17 px|
|[lucas](qa_strips/lucas.png)|R movimientos_rnormal_reconstructed|025|P2|33, 42, 58|máx 7 px|
|[lucas](qa_strips/lucas.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 12 px|
|[lucas](qa_strips/lucas.png)|G movimientos_lucas_rnormal_reconstructed|025|P2|33, 42, 58|máx 7 px|
|[lucas](qa_strips/lucas.png)|G movimientos_lucas_rnormal_reconstructed|027|P2|0–63|6 a 12 px|
|[marina](qa_strips/marina.png)|R movimientos_rnormal_reconstructed|025|P2|2, 4, 8, 16, 19–20, 28, 34, 40, 44, 46, 48, 51, 53, 58, 60–61|máx 6 px|
|[marina](qa_strips/marina.png)|R movimientos_rnormal_reconstructed|027|P1|11, 13|14 a 15 px|
|[marina](qa_strips/marina.png)|R movimientos_rnormal_reconstructed|027|P2|0–10, 12, 14–63|6 a 14 px|
|[marina](qa_strips/marina.png)|G movimientos_marina_rnormal_reconstructed|025|P2|2, 4, 8, 16, 19–20, 28, 34, 40, 44, 46, 48, 51, 53, 58, 60–61|máx 6 px|
|[marina](qa_strips/marina.png)|G movimientos_marina_rnormal_reconstructed|027|P2|0–63|6 a 15 px|
|[mario](qa_strips/mario.png)|R movimientos_extended_reconstructed|025|P2|2–3, 38, 40–42, 44–46, 49–51, 55, 57, 60, 62|máx 7 px|
|[mario](qa_strips/mario.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 28 px|
|[mario](qa_strips/mario.png)|R movimientos_rnormal_reconstructed|024|P2|23, 32–43|máx 18.909 %|
|[mario](qa_strips/mario.png)|R movimientos_rnormal_reconstructed|025|P1|0–1, 3–7, 16–17, 19–20, 22, 24, 28, 31, 51–53|máx 25 px|
|[mario](qa_strips/mario.png)|R movimientos_rnormal_reconstructed|025|P2|2, 8–15, 18, 21, 23, 25–27, 29–30, 32–43, 49, 54|máx 11 px|
|[mario](qa_strips/mario.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[mario](qa_strips/mario.png)|G movimientos_rbchef_normalized|019|P2|0, 4, 8, 12, 16, 20, 24, 28|vacío|
|[mario](qa_strips/mario.png)|G movimientos_rbchef_normalized|024|P2|5–7, 9–11, 13–15, 17–19, 21–23, 25–27, 29–31|máx 16.848 %|
|[mario](qa_strips/mario.png)|G movimientos_rbchef_normalized|027|P2|1–3, 5–7, 9–11, 13–15, 17–19, 21–23, 25–27, 29–31|10 a 10 px|
|[mario](qa_strips/mario.png)|G movimientos_rbchef_reconstructed|024|P2|23, 32–43|máx 18.909 %|
|[mario](qa_strips/mario.png)|G movimientos_rbchef_reconstructed|025|P2|0–43, 49, 51–54|máx 25 px|
|[mario](qa_strips/mario.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[mario](qa_strips/mario.png)|G movimientos_rnchef_normalized|019|P2|0, 4, 8, 12, 16, 20, 24, 28|vacío|
|[mario](qa_strips/mario.png)|G movimientos_rnchef_normalized|024|P2|7, 9–10, 13–15, 17–19, 21–23, 26, 29–31|máx 13.19 %|
|[mario](qa_strips/mario.png)|G movimientos_rnchef_normalized|027|P2|1–3, 5–7, 9–11, 13–15, 17–19, 21–23, 25–27, 29–31|10 a 10 px|
|[mario](qa_strips/mario.png)|G movimientos_rnchef_reconstructed|024|P2|23, 32–43|máx 18.909 %|
|[mario](qa_strips/mario.png)|G movimientos_rnchef_reconstructed|025|P2|0–43, 49, 51–54|máx 25 px|
|[mario](qa_strips/mario.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 7 px|
|[mario](qa_strips/mario.png)|G movimientos_rnormal_normalized|024|P2|0–63|máx 27.509 %|
|[mario](qa_strips/mario.png)|G movimientos_rnormal_normalized|025|P2|0, 2–31, 44–51, 53–55, 60–63|máx 12 px|
|[mario](qa_strips/mario.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[mario](qa_strips/mario.png)|F movimientos_rbchef|019|P2|0–63|máx 77 px|
|[mario](qa_strips/mario.png)|F movimientos_rbchef|024|P2|0–63|máx 29.018 %|
|[mario](qa_strips/mario.png)|F movimientos_rbchef|025|P2|0–2, 4–63|máx 29 px|
|[mario](qa_strips/mario.png)|F movimientos_rnchef|019|P2|0–63|máx 80 px|
|[mario](qa_strips/mario.png)|F movimientos_rnchef|024|P2|0–63|máx 23.401 %|
|[mario](qa_strips/mario.png)|F movimientos_rnchef|025|P2|1, 4–5, 7, 9–10, 12–13, 16–18, 21–22, 26–27, 29, 32–34, 37–49, 51, 53–59, 61–63|máx 15 px|
|[mario](qa_strips/mario.png)|F movimientos_rnchef|027|P2|60–61, 63|3 a 4 px|
|[mario](qa_strips/mario.png)|F movimientos_rnormal|019|P2|0–63|máx 70 px|
|[mario](qa_strips/mario.png)|F movimientos_rnormal|024|P2|0–63|máx 35.063 %|
|[mario](qa_strips/mario.png)|F movimientos_rnormal|025|P2|0, 2–63|máx 17 px|
|[mario](qa_strips/mario.png)|F movimientos_rnormal|027|P2|60–63|5 a 5 px|
|[maty_hermano](qa_strips/maty_hermano.png)|R movimientos_extended_reconstructed|025|P2|14, 17, 19–20, 23, 25, 27–29, 54, 57|máx 10 px|
|[maty_hermano](qa_strips/maty_hermano.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[maty_hermano](qa_strips/maty_hermano.png)|R movimientos_rnormal_reconstructed|025|P1|0–1, 3, 6–7, 15–17, 20–23, 30, 32, 34–36, 40, 43|máx 20 px|
|[maty_hermano](qa_strips/maty_hermano.png)|R movimientos_rnormal_reconstructed|025|P2|2, 4–5, 8–14, 18–19, 28–29, 31, 33, 37–39, 41–42, 51–52, 54–55|máx 11 px|
|[maty_hermano](qa_strips/maty_hermano.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[maty_hermano](qa_strips/maty_hermano.png)|G movimientos_rbchef_reconstructed|025|P2|0–23, 28–43, 51–52, 54–55|máx 20 px|
|[maty_hermano](qa_strips/maty_hermano.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[maty_hermano](qa_strips/maty_hermano.png)|G movimientos_rnchef_reconstructed|025|P2|0–23, 28–43, 51–52, 54–55|máx 20 px|
|[maty_hermano](qa_strips/maty_hermano.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 7 px|
|[maty_hermano](qa_strips/maty_hermano.png)|G movimientos_rnormal_normalized|024|P2|1, 3–63|máx 27.94 %|
|[maty_hermano](qa_strips/maty_hermano.png)|G movimientos_rnormal_normalized|025|P2|0–35, 37–63|máx 21 px|
|[maty_hermano](qa_strips/maty_hermano.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[maty_hermano](qa_strips/maty_hermano.png)|F movimientos_rbchef|019|P2|0–63|máx 111 px|
|[maty_hermano](qa_strips/maty_hermano.png)|F movimientos_rbchef|024|P2|0–2, 4–6, 8–10, 13–14, 16–18, 20–22, 24–34, 36–38, 40–42, 45–50, 52–54, 56–63|máx 27.235 %|
|[maty_hermano](qa_strips/maty_hermano.png)|F movimientos_rbchef|025|P2|0–63|máx 55 px|
|[maty_hermano](qa_strips/maty_hermano.png)|F movimientos_rnchef|019|P2|0–63|máx 111 px|
|[maty_hermano](qa_strips/maty_hermano.png)|F movimientos_rnchef|024|P2|0–18, 20–38, 40–42, 44–50, 52–54, 56–63|máx 29.291 %|
|[maty_hermano](qa_strips/maty_hermano.png)|F movimientos_rnchef|025|P2|0–2, 5–10, 12–15, 17–18, 21–35, 38–39, 41–42, 44–56, 58–61, 63|máx 14 px|
|[maty_hermano](qa_strips/maty_hermano.png)|F movimientos_rnormal|019|P2|0–63|máx 110 px|
|[maty_hermano](qa_strips/maty_hermano.png)|F movimientos_rnormal|024|P2|0–63|máx 32.546 %|
|[maty_hermano](qa_strips/maty_hermano.png)|F movimientos_rnormal|025|P2|0–15, 17–19, 21–35, 37–62|máx 35 px|
|[maty_hermano](qa_strips/maty_hermano.png)|F movimientos_rnormal|027|P2|57|3 a 3 px|
|[mauricio](qa_strips/mauricio.png)|R movimientos_extended_reconstructed|025|P1|8, 49, 56, 59, 63|máx 20 px|
|[mauricio](qa_strips/mauricio.png)|R movimientos_extended_reconstructed|025|P2|5–6, 9–18, 21–22, 25–26, 35, 40–43, 48, 50–55, 57–58, 60|máx 10 px|
|[mauricio](qa_strips/mauricio.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 28 px|
|[mauricio](qa_strips/mauricio.png)|R movimientos_rnormal_reconstructed|025|P1|0–4, 8–15, 17–63|máx 43 px|
|[mauricio](qa_strips/mauricio.png)|R movimientos_rnormal_reconstructed|025|P2|5–7, 16|máx 11 px|
|[mauricio](qa_strips/mauricio.png)|R movimientos_rnormal_reconstructed|027|P1|13, 23, 28, 30–31|9 a 14 px|
|[mauricio](qa_strips/mauricio.png)|R movimientos_rnormal_reconstructed|027|P2|0–12, 14–22, 24–27, 29, 32–63|6 a 11 px|
|[mauricio](qa_strips/mauricio.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 64 px|
|[mauricio](qa_strips/mauricio.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 10 px|
|[mauricio](qa_strips/mauricio.png)|G movimientos_rnchef_reconstructed|025|P2|2, 4–7, 12–50, 52–53, 55–56, 58, 60–63|máx 15 px|
|[mauricio](qa_strips/mauricio.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 8 px|
|[mauricio](qa_strips/mauricio.png)|G movimientos_rnormal_normalized|025|P2|21, 30, 45, 60, 63|máx 5 px|
|[mauricio](qa_strips/mauricio.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 11 px|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rbchef|019|P2|0–1, 3–6|máx 0 px|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rbchef|024|P2|0–1, 3–6|máx 21.555 %|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rbchef|025|P2|0–1, 3–6|máx 434 px|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rbchef|027|P2|0–1, 3–6|-1078 a -194 px|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rnchef|019|P2|0–3, 8, 10|máx 0 px|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rnchef|024|P2|0–4, 9–10|máx 100 %|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rnchef|025|P2|0–3, 10|máx 72 px|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rnchef|027|P2|0–3, 10|-885 a -167.5 px|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rnormal|019|P2|0–63|máx 91 px|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rnormal|024|P2|0–23, 25–63|máx 27.435 %|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rnormal|025|P2|0–63|máx 59 px|
|[mauricio](qa_strips/mauricio.png)|F movimientos_rnormal|027|P2|12–16, 49–50, 60–63|0 a 22 px|
|[millaray](qa_strips/millaray.png)|R movimientos_extended_reconstructed|025|P1|29–30, 54–55, 59, 63|máx 23 px|
|[millaray](qa_strips/millaray.png)|R movimientos_extended_reconstructed|025|P2|0, 4–5, 7–9, 11–14, 17–18, 20–22, 25–28, 31, 33, 36–38, 40–47, 49, 51–53, 56–58, 60–62|máx 9 px|
|[millaray](qa_strips/millaray.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[millaray](qa_strips/millaray.png)|R movimientos_rnormal_reconstructed|024|P2|33, 37, 41, 45|máx 16.628 %|
|[millaray](qa_strips/millaray.png)|R movimientos_rnormal_reconstructed|025|P1|0–7, 9, 12–13, 15, 23|máx 25 px|
|[millaray](qa_strips/millaray.png)|R movimientos_rnormal_reconstructed|025|P2|8, 11, 14, 53–54|máx 11 px|
|[millaray](qa_strips/millaray.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 7 px|
|[millaray](qa_strips/millaray.png)|G movimientos_rbchef_reconstructed|024|P2|33, 37, 41, 45|máx 16.628 %|
|[millaray](qa_strips/millaray.png)|G movimientos_rbchef_reconstructed|025|P2|0–9, 11–16, 20, 23, 28–29, 31, 39, 45, 47, 49, 53–54, 56–57, 59–62|máx 27 px|
|[millaray](qa_strips/millaray.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 7 px|
|[millaray](qa_strips/millaray.png)|G movimientos_rnchef_reconstructed|024|P2|33, 37, 41, 45|máx 16.628 %|
|[millaray](qa_strips/millaray.png)|G movimientos_rnchef_reconstructed|025|P2|0–9, 11–15, 23, 53–54|máx 25 px|
|[millaray](qa_strips/millaray.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 7 px|
|[millaray](qa_strips/millaray.png)|G movimientos_rnormal_normalized|024|P2|33, 37, 41, 45|máx 20.888 %|
|[millaray](qa_strips/millaray.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 31 px|
|[millaray](qa_strips/millaray.png)|G movimientos_rnormal_normalized|027|P2|0–63|8 a 9 px|
|[nico](qa_strips/nico.png)|R movimientos_extended_reconstructed|025|P2|12–13, 28, 44, 47, 53, 57, 60|máx 3 px|
|[nico](qa_strips/nico.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[nico](qa_strips/nico.png)|R movimientos_rnormal_reconstructed|024|P2|5–6, 8–13, 15–51, 53, 55–61, 63|máx 15.575 %|
|[nico](qa_strips/nico.png)|R movimientos_rnormal_reconstructed|025|P1|2, 6, 16, 34–35, 58, 62|máx 20 px|
|[nico](qa_strips/nico.png)|R movimientos_rnormal_reconstructed|025|P2|0, 3–5, 7–15, 18–28, 30–33, 36–49, 51–55, 57, 60–61, 63|máx 11 px|
|[nico](qa_strips/nico.png)|R movimientos_rnormal_reconstructed|027|P1|1, 3, 8, 10–11, 24–27|9 a 10 px|
|[nico](qa_strips/nico.png)|R movimientos_rnormal_reconstructed|027|P2|0, 2, 4–7, 9, 12–23, 28–63|6 a 10 px|
|[nico](qa_strips/nico.png)|G movimientos_rbchef_reconstructed|024|P2|5–6, 8–13, 15–51, 53, 55–61, 63|máx 15.575 %|
|[nico](qa_strips/nico.png)|G movimientos_rbchef_reconstructed|025|P2|0, 2–16, 18–28, 30–49, 51–55, 57–58, 60–63|máx 20 px|
|[nico](qa_strips/nico.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 10 px|
|[nico](qa_strips/nico.png)|G movimientos_rnchef_reconstructed|024|P2|5–6, 8–13, 15–51, 53, 55–61, 63|máx 15.575 %|
|[nico](qa_strips/nico.png)|G movimientos_rnchef_reconstructed|025|P2|0, 2–16, 18–28, 30–49, 51–55, 57–58, 60–63|máx 20 px|
|[nico](qa_strips/nico.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 10 px|
|[nico](qa_strips/nico.png)|G movimientos_rnormal_normalized|024|P2|0, 4–55, 57, 59, 61, 63|máx 15.874 %|
|[nico](qa_strips/nico.png)|G movimientos_rnormal_normalized|025|P2|0–11, 13–22, 24–34, 36–48, 50–63|máx 28 px|
|[nico](qa_strips/nico.png)|G movimientos_rnormal_normalized|027|P2|0–63|9 a 13 px|
|[nico](qa_strips/nico.png)|F movimientos_rnormal|019|P2|0–63|máx 114 px|
|[nico](qa_strips/nico.png)|F movimientos_rnormal|024|P2|0–63|máx 79.964 %|
|[nico](qa_strips/nico.png)|F movimientos_rnormal|027|P2|60–63|9 a 12 px|
|[nikol](qa_strips/nikol.png)|R movimientos_extended_reconstructed|025|P2|33, 44, 46|máx 5 px|
|[nikol](qa_strips/nikol.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 28 px|
|[nikol](qa_strips/nikol.png)|R movimientos_rnormal_reconstructed|025|P1|2–5, 17, 21, 32, 35, 37, 42|máx 19 px|
|[nikol](qa_strips/nikol.png)|R movimientos_rnormal_reconstructed|025|P2|0–1, 6–7, 10–16, 18–20, 22–23, 25–26, 29–31, 33–34, 36, 38–41, 43, 51–55|máx 11 px|
|[nikol](qa_strips/nikol.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 8 px|
|[nikol](qa_strips/nikol.png)|G movimientos_rbchef_reconstructed|025|P2|0–7, 10–23, 25–26, 29–43, 51–55|máx 19 px|
|[nikol](qa_strips/nikol.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 8 px|
|[nikol](qa_strips/nikol.png)|G movimientos_rnchef_reconstructed|025|P2|0–7, 10–23, 25–26, 29–43, 51–55|máx 19 px|
|[nikol](qa_strips/nikol.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 8 px|
|[nikol](qa_strips/nikol.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 22 px|
|[nikol](qa_strips/nikol.png)|G movimientos_rnormal_normalized|027|P2|0–63|9 a 11 px|
|[nikol](qa_strips/nikol.png)|F movimientos_rnormal|019|P2|0–63|máx 159 px|
|[nikol](qa_strips/nikol.png)|F movimientos_rnormal|024|P2|0–42, 44–63|máx 23.182 %|
|[nikol](qa_strips/nikol.png)|F movimientos_rnormal|025|P2|2, 5–8, 10, 13–14, 18, 20–23, 29–31, 38, 40–42, 46–47, 49, 51, 56–59|máx 19 px|
|[nikol](qa_strips/nikol.png)|F movimientos_rnormal|027|P2|60–63|27 a 27 px|
|[rafa](qa_strips/rafa.png)|R movimientos_extended_reconstructed|025|P2|0–1, 9, 11, 13, 21–22, 24, 28, 33, 42, 47, 50, 52, 55–56, 58–59, 61–63|máx 8 px|
|[rafa](qa_strips/rafa.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 28 px|
|[rafa](qa_strips/rafa.png)|R movimientos_rnormal_reconstructed|025|P1|1–3, 6–7, 14, 17–20, 23, 26, 28–36, 38, 40–43, 55|máx 27 px|
|[rafa](qa_strips/rafa.png)|R movimientos_rnormal_reconstructed|025|P2|0, 4–5, 8–13, 15–16, 21–22, 25, 37, 39, 51–54|máx 11 px|
|[rafa](qa_strips/rafa.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 8 px|
|[rafa](qa_strips/rafa.png)|G movimientos_rbchef_reconstructed|025|P2|0–23, 25–26, 28–43, 51–55|máx 27 px|
|[rafa](qa_strips/rafa.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 8 px|
|[rafa](qa_strips/rafa.png)|G movimientos_rnchef_reconstructed|025|P2|0–23, 25–26, 28–43, 51–55|máx 27 px|
|[rafa](qa_strips/rafa.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 8 px|
|[rafa](qa_strips/rafa.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 36 px|
|[rafa](qa_strips/rafa.png)|G movimientos_rnormal_normalized|027|P2|0–63|9 a 11 px|
|[rafa](qa_strips/rafa.png)|F movimientos_rnormal|019|P2|0–63|máx 51 px|
|[rafa](qa_strips/rafa.png)|F movimientos_rnormal|024|P2|0–63|máx 30.867 %|
|[rafa](qa_strips/rafa.png)|F movimientos_rnormal|025|P2|0–63|máx 25 px|
|[rafa](qa_strips/rafa.png)|F movimientos_rnormal|027|P2|49–50, 60–63|0 a 7 px|
|[seba](qa_strips/seba.png)|R movimientos_extended_reconstructed|025|P2|25, 29, 32, 40–41, 43–44, 48–49, 57–59|máx 7 px|
|[seba](qa_strips/seba.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 28 px|
|[seba](qa_strips/seba.png)|R movimientos_rnormal_reconstructed|025|P1|18, 20–21, 26, 28–29, 34, 43|máx 20 px|
|[seba](qa_strips/seba.png)|R movimientos_rnormal_reconstructed|025|P2|0–15, 19, 22–23, 25, 30–33, 35–42, 51–55|máx 11 px|
|[seba](qa_strips/seba.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|7 a 7 px|
|[seba](qa_strips/seba.png)|G movimientos_rbchef_reconstructed|025|P2|0–15, 18–23, 25–26, 28–43, 51–55|máx 20 px|
|[seba](qa_strips/seba.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|7 a 7 px|
|[seba](qa_strips/seba.png)|G movimientos_rnchef_reconstructed|025|P2|0–15, 18–23, 25–26, 28–43, 51–55|máx 20 px|
|[seba](qa_strips/seba.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|7 a 7 px|
|[seba](qa_strips/seba.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 32 px|
|[seba](qa_strips/seba.png)|G movimientos_rnormal_normalized|027|P2|0–63|10 a 10 px|
|[seba](qa_strips/seba.png)|F movimientos_rnormal|019|P2|0–63|máx 51 px|
|[seba](qa_strips/seba.png)|F movimientos_rnormal|024|P2|0–63|máx 24.419 %|
|[seba](qa_strips/seba.png)|F movimientos_rnormal|025|P2|0–13, 16–28, 30–63|máx 19 px|
|[seba](qa_strips/seba.png)|F movimientos_rnormal|027|P2|0–4, 49–50, 60–63|0 a 11 px|
|[sebas](qa_strips/sebas.png)|R movimientos_extended_reconstructed|025|P2|8, 10, 13, 17, 27, 30, 35, 44–45, 48–49, 55, 58, 60–63|máx 11 px|
|[sebas](qa_strips/sebas.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 29 px|
|[sebas](qa_strips/sebas.png)|R movimientos_rnormal_reconstructed|025|P1|1, 3, 9, 12, 16, 23, 25, 29–32, 35, 40, 42, 51–52, 55|máx 18 px|
|[sebas](qa_strips/sebas.png)|R movimientos_rnormal_reconstructed|025|P2|0, 2, 4–8, 10–11, 13–15, 17–22, 26, 28, 33–34, 36–39, 41, 43, 53–54|máx 11 px|
|[sebas](qa_strips/sebas.png)|R movimientos_rnormal_reconstructed|027|P1|26|9 a 9 px|
|[sebas](qa_strips/sebas.png)|R movimientos_rnormal_reconstructed|027|P2|0–25, 27–63|6 a 8 px|
|[sebas](qa_strips/sebas.png)|G movimientos_rbchef_reconstructed|025|P2|0–23, 25–26, 28–43, 51–55, 61, 63|máx 18 px|
|[sebas](qa_strips/sebas.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 9 px|
|[sebas](qa_strips/sebas.png)|G movimientos_rnchef_reconstructed|025|P2|0–23, 25–26, 28–43, 51–55|máx 18 px|
|[sebas](qa_strips/sebas.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 9 px|
|[sebas](qa_strips/sebas.png)|G movimientos_rnormal_normalized|024|P2|46|máx 10.458 %|
|[sebas](qa_strips/sebas.png)|G movimientos_rnormal_normalized|025|P2|0–63|máx 42 px|
|[sebas](qa_strips/sebas.png)|G movimientos_rnormal_normalized|027|P2|0–63|9 a 13 px|
|[sebas](qa_strips/sebas.png)|F movimientos|019|P2|0–63|máx 88 px|
|[sebas](qa_strips/sebas.png)|F movimientos|024|P2|0–63|máx 26.806 %|
|[sebas](qa_strips/sebas.png)|F movimientos|025|P2|0–63|máx 24 px|
|[sebas](qa_strips/sebas.png)|F movimientos|027|P2|49–50, 60–63|0 a 17 px|
|[sofia](qa_strips/sofia.png)|R movimientos_rnormal_reconstructed|024|P2|37, 45|máx 10.822 %|
|[sofia](qa_strips/sofia.png)|R movimientos_rnormal_reconstructed|025|P1|22, 42, 58–59, 61, 63|máx 21 px|
|[sofia](qa_strips/sofia.png)|R movimientos_rnormal_reconstructed|025|P2|0–8, 10–21, 23–30, 33–41, 43–52, 55–57, 60, 62|máx 11 px|
|[sofia](qa_strips/sofia.png)|R movimientos_rnormal_reconstructed|027|P1|1, 8, 17–19|9 a 10 px|
|[sofia](qa_strips/sofia.png)|R movimientos_rnormal_reconstructed|027|P2|0, 2–7, 9–16, 20–63|6 a 8 px|
|[sofia](qa_strips/sofia.png)|G movimientos_sofia_rnormal_reconstructed|024|P2|37, 45|máx 10.822 %|
|[sofia](qa_strips/sofia.png)|G movimientos_sofia_rnormal_reconstructed|025|P2|0–8, 10–30, 33–52, 55–63|máx 21 px|
|[sofia](qa_strips/sofia.png)|G movimientos_sofia_rnormal_reconstructed|027|P2|0–63|6 a 10 px|
|[tomas](qa_strips/tomas.png)|R movimientos_rnormal_reconstructed|025|P1|0–11, 13–14, 16–17, 19–26, 28–30, 32–54, 56–63|máx 34 px|
|[tomas](qa_strips/tomas.png)|R movimientos_rnormal_reconstructed|025|P2|12, 15, 18, 27, 31, 55|máx 11 px|
|[tomas](qa_strips/tomas.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 11 px|
|[tomas](qa_strips/tomas.png)|G movimientos_tomas_rnormal_reconstructed|025|P2|0–63|máx 34 px|
|[tomas](qa_strips/tomas.png)|G movimientos_tomas_rnormal_reconstructed|027|P2|0–63|6 a 11 px|
|[tori](qa_strips/tori.png)|R movimientos_extended_reconstructed|025|P2|3, 5, 8–10, 12–17, 21, 26–27, 30–31, 35, 40–47, 49–50, 52–54, 56–59, 61–63|máx 10 px|
|[tori](qa_strips/tori.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 28 px|
|[tori](qa_strips/tori.png)|R movimientos_rnormal_reconstructed|024|P2|40, 47|máx 11.136 %|
|[tori](qa_strips/tori.png)|R movimientos_rnormal_reconstructed|025|P1|0, 6, 8–9, 11, 13–14, 16–17, 20–25, 27–32, 34, 38–41, 43, 48, 51–53, 56, 58, 60–63|máx 29 px|
|[tori](qa_strips/tori.png)|R movimientos_rnormal_reconstructed|025|P2|1–5, 7, 10, 12, 15, 18–19, 26, 33, 35–37, 42, 44–47, 49–50, 54–55, 57, 59|máx 11 px|
|[tori](qa_strips/tori.png)|R movimientos_rnormal_reconstructed|027|P2|0–63|6 a 9 px|
|[tori](qa_strips/tori.png)|G movimientos_rbchef_reconstructed|024|P2|40, 47|máx 11.136 %|
|[tori](qa_strips/tori.png)|G movimientos_rbchef_reconstructed|025|P2|0–63|máx 31 px|
|[tori](qa_strips/tori.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 9 px|
|[tori](qa_strips/tori.png)|G movimientos_rnchef_reconstructed|024|P2|40, 47|máx 11.136 %|
|[tori](qa_strips/tori.png)|G movimientos_rnchef_reconstructed|025|P2|0–63|máx 29 px|
|[tori](qa_strips/tori.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 9 px|
|[tori](qa_strips/tori.png)|G movimientos_rnormal_normalized|024|P2|37, 39–41|máx 11.668 %|
|[tori](qa_strips/tori.png)|G movimientos_rnormal_normalized|025|P2|0–59|máx 41 px|
|[tori](qa_strips/tori.png)|G movimientos_rnormal_normalized|027|P2|0–59|9 a 12 px|
|[tori](qa_strips/tori.png)|F movimientos|019|P2|0–63|máx 99 px|
|[tori](qa_strips/tori.png)|F movimientos|024|P2|0–63|máx 32.739 %|
|[tori](qa_strips/tori.png)|F movimientos|025|P2|0–63|máx 25 px|
|[tori](qa_strips/tori.png)|F movimientos|027|P2|60–63|29 a 50 px|
|[zack](qa_strips/zack.png)|R movimientos_extended_reconstructed|025|P2|2, 34, 52, 56–63|máx 9 px|
|[zack](qa_strips/zack.png)|R movimientos_extended_reconstructed|027|P2|0–63|6 a 28 px|
|[zack](qa_strips/zack.png)|R movimientos_rnormal_reconstructed|024|P2|57|máx 10.588 %|
|[zack](qa_strips/zack.png)|R movimientos_rnormal_reconstructed|025|P1|14, 30–31, 58, 62|máx 13 px|
|[zack](qa_strips/zack.png)|R movimientos_rnormal_reconstructed|025|P2|0–6, 8–9, 12–13, 15–16, 18–29, 32–45, 47–49, 51–57, 59–61, 63|máx 11 px|
|[zack](qa_strips/zack.png)|R movimientos_rnormal_reconstructed|027|P1|24, 27–31|9 a 9 px|
|[zack](qa_strips/zack.png)|R movimientos_rnormal_reconstructed|027|P2|0–23, 25–26, 32–63|6 a 10 px|
|[zack](qa_strips/zack.png)|G movimientos_rbchef_reconstructed|024|P2|48–49, 57–58, 63|máx 11.051 %|
|[zack](qa_strips/zack.png)|G movimientos_rbchef_reconstructed|025|P2|0–44, 47–49, 51–63|máx 23 px|
|[zack](qa_strips/zack.png)|G movimientos_rbchef_reconstructed|027|P2|0–63|6 a 10 px|
|[zack](qa_strips/zack.png)|G movimientos_rnchef_reconstructed|024|P2|57–58, 63|máx 10.66 %|
|[zack](qa_strips/zack.png)|G movimientos_rnchef_reconstructed|025|P2|0, 2, 4–11, 13–15, 17–25, 28–29, 32–37, 39–43, 46–49, 51–55, 57–58, 60–63|máx 13 px|
|[zack](qa_strips/zack.png)|G movimientos_rnchef_reconstructed|027|P2|0–63|6 a 10 px|
|[zack](qa_strips/zack.png)|G movimientos_rnormal_normalized|025|P2|0–51, 53–54, 56–69, 71|máx 23 px|
|[zack](qa_strips/zack.png)|G movimientos_rnormal_normalized|027|P2|0–71|9 a 12 px|
|[zack](qa_strips/zack.png)|F movimientos_rnormal|019|P2|0–63|máx 140 px|
|[zack](qa_strips/zack.png)|F movimientos_rnormal|024|P2|0–63|máx 34.578 %|
|[zack](qa_strips/zack.png)|F movimientos_rnormal|027|P2|60–63|4 a 4 px|
