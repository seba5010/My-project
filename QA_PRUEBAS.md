# QA de Tuliluffy animaciones V2

## Validación estática del paquete

- 7 variantes × (8 + 12×12) = **1.064 PNG** nuevos, además de 91 hojas de sprites.
- PNG exactamente **128 × 192** píxeles, modo RGBA.
- Alfa 0 en píxeles exteriores y sin fondo dibujado.
- Todas las filas de la maceta (`y >= 137`) son idénticas a las de la variante base.
- Cada hoja `4×2` o `4×3` tiene tamaño consistente (512×384 o 512×576).

## Pruebas en Unity que debes ejecutar

1. [ ] Unity compila sin errores después de extraer el ZIP.
2. [ ] El menú 03 instala 7 variantes y el 04 informa PASS.
3. [ ] Existen 7 prefabs bajo `Assets/_Projet/Prefabs/Furniture/Tuliluffy`.
4. [ ] Se sigue mostrando exactamente una categoría decorativa para Tuliluffy en catálogo.
5. [ ] Los `FurnitureSO` siguen con sus `furnitureID` originales y coste/desbloqueos originales.
6. [ ] El objeto colocado tiene un único animador visual (nuevo), no doble tick del anterior.
7. [ ] La maceta no vibra, se corre ni cambia de escala al jugar 13 acciones.
8. [ ] Los brazos del personaje y los NPC pueden pasar sin un nuevo collider que cubra cabeza/hojas.
9. [ ] Arrastre, almacenamiento, venta y undo/cancelación de construcción funcionan sin regresiones.
10. [ ] Guardar → salir → abrir: Tuliluffy reaparece en misma celda, ángulo y variante.
11. [ ] Bloqueados mantienen su estado; la silueta no se revela por accidente.
12. [ ] `PlayTapReaction()` sólo reacciona fuera del modo construcción una vez integrado al input real.
13. [ ] `PlayReaction("riego")` no ejecuta progreso ni entrega recursos por sí solo.
14. [ ] Android: comprobar tamaño final del APK, VRAM, FPS y tamaño en pantalla.

## Criterio de aceptación

**NO declarar listo para el lanzamiento** sin pruebas de ejecución en Unity y dispositivo Android; el pack generado ha sido validado estáticamente, no ejecutado en Unity.
