# Guardado — QG-09 a QG-11

Se mantiene el formato v16 y se conservan las propiedades virtuales de `SaveManager`.

- **QG-09.** La carga principal y la del respaldo conceden 0 segundos si la marca de tiempo es cero, negativa o futura. El máximo por carga es de 8 horas (28 800 segundos).
- **QG-10.** `SaveManager.NormalizeCollections` delega en `SaveData.NormalizeCollections`. Ambas rutas inicializan mesas, superficies, milagros, favoritos y las 31 colecciones de capítulos, incluso en v16. Se conservan los datos existentes.
- **QG-11.** La carga combina `campañaGlobalCompletada` y `campanaGlobalCompletada` con OR. La migración y el capítulo 12 conservan ambas claves. En v16 la corrección se persiste en el próximo guardado normal.

## Verificación

Se añadieron cinco pruebas EditMode a `SaveMigrationEditModeTests` y a su ejecutor por lotes. Cubren marcas de tiempo inválidas, tope en ambos archivos, colecciones nulas por ambas rutas, migración desde v13 y carga v16 con cada grafía, y guardado y recarga del capítulo 12.

Roslyn compiló `Assembly-CSharp` y `Assembly-CSharp-Editor` con las referencias locales de Unity, sin analizadores ni generadores. Hubo 0 errores y 27 advertencias en archivos ajenos al cambio. `git diff --check` pasó. Queda pendiente ejecutar EditMode en Unity a cargo de Claude.
