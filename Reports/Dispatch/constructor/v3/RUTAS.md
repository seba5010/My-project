# Rutas — Hoja de Modelo: Maestro Constructor (v3)

> **Nota técnica importante**: La herramienta `generate_image` guarda automáticamente las imágenes en la carpeta de artefactos de la sesión en formato `.jpg` y no permite elegir una ruta destino personalizada ni exportar directamente como `.png`. Como en este modo **no está permitido usar consola/scripts**, los archivos no fueron copiados ni convertidos a `Reports/Dispatch/constructor/v3/modelo_*.png`. Abajo están las rutas absolutas exactas de cada variante aprobada.
>
> **Referencia de estilo utilizada**: `D:\escritorio\juego creado\My project\Reports\Dispatch\constructor\v3\ref\estilo_del_dueno.png`

---

## Mapeo de variantes aprobadas

| Nombre lógico | Archivo generado (ruta absoluta completa) | Estado QA | Resumen |
| :--- | :--- | :--- | :--- |
| `modelo_a.png` (Variante A) | `C:\Users\seba5\.gemini\antigravity-cli\brain\e71d692b-cdb8-4910-9546-8f9b2024d4a4\modelo_a_1798212444622.jpg` | **APROBADA** (2.ª opción) | 4 vistas correctas (frente, espaldas sin doble frente, perfil izq., perfil der.), misma escala y línea de piso, estilo fiel a la referencia. Chaleco abierto, franela azul a cuadros vibrante. Observación menor: la huincha de medir amarilla se ve bien de espaldas pero no de frente, y el martillo no se distingue en el perfil derecho. |
| `modelo_b.png` (Variante B) | `C:\Users\seba5\.gemini\antigravity-cli\brain\e71d692b-cdb8-4910-9546-8f9b2024d4a4\modelo_b_1798212441117.jpg` | **APROBADA CON OBSERVACIÓN** (3.ª opción) | 4 vistas correctas, sin doble frente, sin extremidades extra, misma escala y línea de piso, chaleco cerrado con franjas plateadas en H y casco con rayones bien marcados. Observación: falta la huincha de medir amarilla visible en el cinturón y el martillo no se ve en el perfil derecho. |
| `modelo_c.png` (Variante C) | `C:\Users\seba5\.gemini\antigravity-cli\brain\e71d692b-cdb8-4910-9546-8f9b2024d4a4\modelo_c_1798212443652.jpg` | **APROBADA — RECOMENDADA** (1.ª opción) | Mejor coherencia 3D de todas: martillo en la cadera derecha (frente, espaldas y perfil derecho) y huincha de medir amarilla en la cadera izquierda (frente y perfil izquierdo). 4 vistas limpias, misma escala y línea de piso, cero doble frente, sin extremidades extra, estilo pixel art chibi muy fiel a la referencia. |

---

## Checklist de QA aplicado (contra `estilo_del_dueno.png`)

- **4 figuras completas en una sola fila, separadas**: Sí en A, B y C.
- **Orden y direcciones (frente / espaldas / perfil izq. / perfil der.)**: Sí en A, B y C.
- **Sin doble frente ni rasgos faciales en la espalda**: Sí en A, B y C.
- **Misma escala y misma línea de piso**: Sí en A, B y C (diferencia natural mínima arriba por perspectiva de la nervadura del casco; ojos, cinturón, rodillas y suelas alineados).
- **Sin extremidades de más ni poses erróneas**: Sí en A, B y C (quietos, brazos relajados, ambos pies en el suelo).
- **Fidelidad de estilo y originalidad**: Pixel art chibi con cabeza grande (~40%), cuello casi invisible, cuerpo macizo, contorno oscuro, luz desde arriba a la izquierda, ojos expresivos con cejas marcadas; rostro original (~55 años, piel tostada, bigote y patillas canosas, mentón afeitado, sin copiar ninguno de los 6 personajes de la referencia).
- **Vestimenta solicitada**: Casco amarillo gastado con nervadura y rayones, franela azul arremangada, chaleco reflectante naranjo con franjas plateadas, cinturón de cuero con herramientas, jeans gastados con rodilleras cosidas, bototos café con cordones.
- **Fondo limpio**: Magenta liso, sin sombras en el piso, sin texto, sin logos ni bordes. *(Nota: al guardarse en `.jpg`, conviene aplicar tolerancia leve al recortar el chroma magenta en el paso posterior).*
- **Restricciones respetadas**: No se usó consola, no se tocó `Assets/`, no se usó git, no se borraron archivos, no se instalaron programas ni se abrió Unity.
