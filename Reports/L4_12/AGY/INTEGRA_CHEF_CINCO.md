# Integración de cinco chefs · 23 de diciembre de 2026

[Lámina final](lamina_chef_cinco_integrados.png)

Los cinco tienen habilitados jugador, ayudante y cliente. Cada ficha usa las referencias de cuerpo entero de Friends para blackChefPreview y whiteChefPreview. También se copiaron retratos y hojas de movimiento. Se conservaron la ropa de calle y Extended.

## Apoyo y revisión

| Tira QA | Reposo izquierdo en px | Reposo derecho en px |
|---|---:|---:|
| [nico](../../../Temp/QA_V2/nico/qa_strip_nico.png) | 6 | 3 |
| [nikol](../../../Temp/QA_V2/nikol/qa_strip_nikol.png) | 6 | 4 |
| [rafa](../../../Temp/QA_V2/rafa/qa_strip_rafa.png) | 6 | 6 |
| [tori](../../../Temp/QA_V2/tori/qa_strip_tori.png) | 4 | 4 |
| [millaray](../../../Temp/QA_V2/millaray/qa_strip_millaray.png) | 6 | 6 |

La guía roja está en Y 122 desde arriba. En las celdas 16–19 y 24–27 se respetó menuIdleSolePixels. En 20–23 y 28–31 el margen inferior es 6. Se ajustó el borde semitransparente de las suelas a la primera fila con alfa positivo de la hoja normal sin desplazar el cuerpo. Las 640 poses coinciden con su apoyo normal con alfa > 0 y con alfa > 50. Cada hoja contiene 64 celdas distintas de 128 × 128, con pivote inferior central.

## Nikol

Revisión individual a 128 px del [uniforme negro](../../../Temp/QA_V2/nikol/rnchef.png) y [blanco](../../../Temp/QA_V2/nikol/rbchef.png). Se integró el pelo por dirección conservando lentes y rostro originales, con ajustes en la marcha y las manos al celebrar. Se reutiliza la base de pelo por dirección. Las hojas corregidas y las dos copias originales con sufijo _con_gorro están en [chef_nikol](../../../Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Personajes_Nuevos/chef_nikol/).

Se usó imagegen integrado para la base de pelo (Temp/hair.png). Prompt final en inglés.

> Edit first sprite strip. Four equally spaced full sprites front back left right, identical geometry. Remove blue bucket hats completely and replace with flowing dark espresso brown long wavy hair center parted like second reference, loose to waist, especially back and profiles. Keep glasses faces proportions outfits and pixel art. Transparent background.

## Integración y pruebas

Se regeneraron los diez controladores ChefBlack y ChefWhite según Seba conservando GUID externos. Los 160 clips regenerados ya coincidían con los existentes. Se verificaron los enlaces de cada controlador a sus 16 clips, los GUID de hojas y los 64 identificadores de sprite por uniforme.

Cambios propios en archivos compartidos de Assets/_Projet/Scripts/Core/Editor/

- StreetClothesPlayerSelectionTests.cs añade Nikol y Rafa al caso de confirmación estándar. Los otros tres ya estaban cubiertos.
- FichasChefEditModeTests.cs integra los cinco en la prueba de roles y uniformes. Sustituye la excepción de Tori por la comprobación común de ambas vistas previas.

La revisión fue estática. Por instrucción del dueño no se ejecutó Unity. Quedan pendientes la importación real, EditMode y la revisión en movimiento de pelo, manos y transiciones. Sin commit ni push.
