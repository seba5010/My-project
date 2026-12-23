# Propuestas Logo v2 — Villa del Chef

Generado con `Reports/Logo/v2/generar_logos_v2.py` (Python + Pillow) en pixel art puro sobre lienzos pequeños (`128x128` para sellos y `256x128` para portadas) escalados x4 con `NEAREST` sin suavizado.

## Decisiones de diseño aplicadas
- **Centro**: Gorro de chef grande **sin cara**, con cuchara de palo y sartén cruzadas detrás, contornos oscuros (`#241428`) y sombreado de 4–5 tonos por material con luz desde arriba a la izquierda.
- **Entorno de villa**: Casitas con techos de tejas y ventanas + faroles reales del juego (`street_lamp_vicuna_lit.png` en solo lectura).
- **Comida real del juego** (solo lectura, escalada con `NEAREST` y contorno de 1 px): `rec_completo_italiano.png`, `rec_empanada_pino.png`, `rec_pastel_choclo.png` y `rec_cazuela.png`.
- **Texto limpio**: Solo "VILLA DEL CHEF", sin menciones a Vicuña, Elqui ni valle.

## Archivos generados en `Reports/Logo/v2/`
- `sello_A1.png` (512×512): Sello redondo con borde de madera y oro, cinta roja/dorada, paleta Día Soleado.
- `sello_A2.png` (512×512): Sello redondo con borde de madera y oro, cinta verde bosque/dorada, paleta Atardecer/Noche con faroles y ventanas encendidas.
- `portada_B1.png` (1024×512): Portada sin círculo con título "VILLA DEL CHEF" en letras pixel con relieve 3D y borde oscuro, paleta Día Soleado.
- `portada_B2.png` (1024×512): Portada sin círculo con título "VILLA DEL CHEF" en letras pixel con relieve 3D y borde oscuro, paleta Atardecer/Noche.
- `icono_sello_A1.png`, `icono_sello_A2.png`, `icono_portada_B1.png`, `icono_portada_B2.png` (48×48): Íconos de app optimizados para lectura inmediata a 48 px.
- `hoja_v2.png`: Hoja comparativa con todas las propuestas e íconos (1x y zoom 2x).
