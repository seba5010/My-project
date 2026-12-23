# SALTOS_ASSET · 19 de diciembre

Respaldé los cinco originales en [respaldo_saltos_asset_1219](../FRAMES/respaldo_saltos_asset_1219/). Cambié 28 referencias de `frames` en `Assets/_Projet/Resources/CharacterExtendedAnimations/`. Los índices parten de cero.

| Personaje | Índices modificados |
|---|---|
| camilo, erin, rafa | 24–31 en cada archivo |
| diego_serena | 25 y 28 |
| diego_vallenar | 26 y 30 |

Tras releer los archivos, las 40 referencias coinciden en orden, fileID y GUID con las claves de los diez clips. Los otros 24 personajes también coinciden con sus clips. Duvan y Mauricio quedaron intactos.

## Revisión visual

La [tira grande](../FRAMES/saltos_asset_1219/antes_despues.jpg) usa los rectángulos de los sprites identificados por internalID. Azul indica izquierda y crema derecha. La línea roja marca el piso. Revisión estática sin ejecutar Unity.

**Camilo, Erin y Rafa** presentan una inversión parcial en los clips actuales. Contando desde cero, la fila 6 mira a la izquierda en las poses 1, 2 y 4, y a la derecha en la tercera. La fila 7 muestra el patrón opuesto. Al usar la fila 7 para izquierda y la 6 para derecha, solo la tercera pose apunta al lado solicitado. Conservé la coincidencia exacta con los clips según lo pedido.

Diego Serena repite las poses 2 y 3 a la izquierda y las poses 1 y 4 a la derecha tal como indica el clip. Diego Vallenar intercambia la tercera pose.

En la [revisión de los demás personajes](../FRAMES/saltos_asset_1219/revision.jpg), **Dafne** muestra ambos saltos invertidos en las cuatro poses. **Millaray** parece mirar a la derecha en la segunda pose del salto izquierdo. Ambos casos están presentes también en los clips. Quedaron sin cambios.
