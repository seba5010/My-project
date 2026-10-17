# Villa del Chef — Cocina V2 según las capturas

Esta revisión reemplaza la interfaz propia de tarjetas del ZIP anterior por la composición solicitada en tus imágenes. Mantiene el flujo físico de cocina y entrega preparado antes.

## Ver antes de instalar

- `Cocina_Menu_Referencia.png`: ingredientes circulares a la izquierda, estación/plato centrales, estrellas/recompensas a la derecha, inicio verde/amarillo y carrusel inferior.
- `Cocina_Preparacion_Referencia.png`: todos los pasos en círculos sobre la estación, ingrediente actual ampliado y flecha amarilla, más utensilio final.
- Son maquetas de composición con sprites reales del proyecto y datos ilustrativos; no capturas de Unity. La interfaz del juego lee sus requisitos, tiempos, precios y recetas reales. No cambia los sprites originales.
- `archivos_modificados/Assets/_Projet/Documentation/VISUAL_REFERENCE_SPEC.md`: distribución, interacción y criterios de aceptación detallados.

**Estado: sintaxis C# y ambos parches verificados. Falta compilar y ejecutar en Unity. No subido a GitHub.**

## Elegir UN parche

### Si solo miraste el ZIP anterior y no aplicaste su código

Usa `cocina_fisica.patch`: incluye la implementación de cocina completa más esta corrección de interfaz. Base: main `499c87b676c56843599fd007056c62cbcaeec37f`.

Con Unity cerrado, haz respaldo de proyecto/partida, sitúate en la raíz del proyecto (donde está Assets) y ejecuta, reemplazando la ruta de ejemplo:

```powershell
git status --short
git apply --check "C:\ruta\al\paquete\cocina_fisica.patch"
git apply "C:\ruta\al\paquete\cocina_fisica.patch"
```

### Si ya aplicaste el código del ZIP anterior

Usa solamente `actualizar_interfaz_v1_a_v2.patch`:

```powershell
git apply --check "C:\ruta\al\paquete\actualizar_interfaz_v1_a_v2.patch"
git apply "C:\ruta\al\paquete\actualizar_interfaz_v1_a_v2.patch"
```

**No apliques ambos parches.** Si `--check` falla, detente: hay diferencias locales y se deben integrar sin sobrescribirlas a ciegas. Los comandos no hacen commit ni push.

## Qué verás

1. Toca una estación libre para abrir el recetario sobre la vista atenuada del restaurante.
2. Elige un plato en la fila de abajo: cambia el plato grande del centro y todos sus requisitos.
3. A la izquierda aparecen ingredientes dentro de platos circulares, checks, cantidades y flechas. Tocar un ingrediente amplía su explicación en el globo.
4. A la derecha se ven nombre, tres estrellas, progreso, rendimiento y precio. Al centro inferior hay reloj y botón grande `¡Comenzar!`.
5. Elige chef/ayudante y comienza. El personaje camina a la estación.
6. En el mundo aparecen los pasos en arco: ingredientes, futuros atenuados y utensilio final. La flecha amarilla señala el paso que debes tocar. Se muestran hasta cinco pasos por página, siguiendo el paso actual.
7. Terminar con el utensilio consume los ingredientes una sola vez y comienza la cocción autónoma.
8. Aparece el reloj circular. Al terminar, toca la burbuja del plato para que el personaje lo retire físicamente y lo lleve al mesón.

## Verificar

Abrir el proyecto con su Unity habitual, revisar Console y probar desde `00_Boot`. No hace falta regenerar todas las escenas ni reemplazar ilustraciones. La UI se crea en ejecución usando los datos y sprites existentes.

Ejecutar también `Tools > Villa del Chef > QA > Validate Kitchen Flow Rules` fuera de Play, en una escena vacía sin managers activos. Son 18 comprobaciones preparadas; no se han ejecutado aquí. Verificar además los criterios de `VISUAL_REFERENCE_SPEC.md` y la matriz de `KITCHEN_FLOW_IMPLEMENTATION.md`, sobre todo legibilidad en móvil, selección del carrusel, pasos, guardar/cargar y traslado al mesón.

Los retratos dependen del campo portrait del personaje elegido. Si no existe, aparece un medallón neutro `Chef` y se debe asignar el retrato original; no se inventa una cara nueva.

Sin energía, sin gemas nuevas, 1 plato por tanda y sin alterar el arte original.
