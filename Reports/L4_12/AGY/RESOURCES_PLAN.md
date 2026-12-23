# Villa del Chef · Plan para retirar tres raíces Resources

Auditoría estática del 20 de diciembre de 2026. Continuación de [RESOURCES_DUPLICADOS.md](RESOURCES_DUPLICADOS.md). Sin ejecutar Unity ni modificar el proyecto.

**Conservar `Assets/_Projet/Resources/` como única fuente de las 198 claves afectadas.** Se pueden retirar las tres copias de la carga automática sin reasignar referencias serializadas conocidas. El respaldo V1 requiere ajustar una prueba de editor en la misma intervención.

## Referencias externas por GUID

| Carpeta bajo Assets/ | Archivos con GUID | Coincidencias externas |
|---|---:|---:|
| `_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/VariantesHorarias/Resources/` | 145 PNG | 0 |
| `_Projet/Documentation/PlanLanzamiento/Arte/_Respaldo_Fachadas_V1/Resources/` | 106 PNG | 0 |
| `_Drop/Villa_del_Chef_40_Historias_y_Recetas/_IMPORTAR_EN_UNITY/Assets/_Projet/Resources/` | 1 JSON | 0 |

Se extrajo el campo raíz `guid` de cada archivo lateral `.meta`, excluyendo los de directorios. Los 252 GUID son distintos entre sí y cada archivo tiene contraparte en la misma ruta relativa canónica. Se buscaron campos `guid:` con 32 dígitos hexadecimales fuera de las tres raíces, sin distinguir mayúsculas.

Se revisaron 9.762 archivos en todo el espacio de trabajo, incluidas copias y cachés. En Assets se contaron 24 .unity, 11 .prefab, 713 .asset, 94 .controller, 1.968 .anim y 0 .mat. ProjectSettings aportó 26 .asset y Packages ninguno de las seis extensiones. El resultado cubre referencias textuales. Fuera de estos tres directorios, 252 archivos contenían bytes nulos y la búsqueda no descarta enlaces binarios. Tampoco detecta accesos por nombre o ruta.

## Historias

**Conservar `Assets/_Projet/Resources/Narrative/historias_40_datos.json`.** La copia de importación tiene GUID `2884481b15d8a194bb53544e4891e713`. Se compararon las dos copias de Resources por `story_id`. El JSON suelto del paquete queda fuera de la clave de carga.

`StoryRecipeCatalog40.cs:97–138,157–165` carga `Narrative/historias_40_datos`, exige 40 historias e identificadores únicos y resuelve por RecipeManager o por `Recipes/<recipe_id>`. Ambas copias tienen los mismos 40 ID de historia y 40 ID de receta distintos dentro de cada catálogo. En ambas, los 40 archivos existen, su campo recipeID coincide y los 40 tiempos de cocción concuerdan. **La diferencia decisiva es el nivel**, que también comprueba `StoryRecipeCatalog40Validator.cs:49–51`. La copia del proyecto coincide con 40 de 40 unlockLevel y la de importación con 33.

| Historia | Receta | Nivel importado | Nivel proyecto y RecipeSO |
|---|---|---:|---:|
| 008 | rec_asado_parrillero | 8 | 18 |
| 011 | rec_charquican | 7 | 12 |
| 012 | rec_cazuela_pollo | 7 | 8 |
| 013 | rec_carbonada | 6 | 7 |
| 017 | rec_pastel_choclo | 10 | 16 |
| 018 | rec_porotos_granados | 8 | 9 |
| 021 | rec_chupe_de_jaiba | 15 | 17 |

Las otras cuatro diferencias de `recipe` cambian la asociación a platos existentes.

| Historia | Importación | Proyecto |
|---|---|---|
| 025 | rec_cazuela | rec_cazuela_vacuno |
| 031 | rec_burger | rec_churrasco_italiano |
| 032 | rec_hotdog | rec_completo_completo |
| 039 | rec_apple_pie | rec_kuchen_de_manzana |

También cambia `narrative` en 031, 032 y 039, y `gameplay` en 031 y 039. El catálogo por sí solo acepta ambas series de ID. Ninguna copia coincide íntegramente con los datos económicos actuales. En cada una solo 1 de 40 valores `sell_price_in_game` coincide con `sellPrice` del RecipeSO asociado. Por ejemplo, la ensalada chilena figura a 90 frente a 95. Conservar el JSON del proyecto sin mezclar campos y revisar precios por separado.

## Intervención propuesta, pendiente de aplicación

1. Con Unity cerrado, renombrar únicamente las tres carpetas finales de la tabla a `Resources_Referencia`, junto con cada `Resources.meta` a `Resources_Referencia.meta`. Conservar íntegros los contenidos y sus metadatos. Esto elimina la inclusión automática por Resources y mantiene los archivos disponibles para el editor. No hace falta ocultarlos con el sufijo ~.
2. En `Assets/_Projet/Scripts/Core/Editor/ServingAndFacadesV2EditModeTests.cs:337–369`, adaptar solo la construcción de `backupPng` para sustituir el prefijo `Resources/` por `Resources_Referencia/` en la ruta de respaldo. Mantener `item.relPath` intacto para el activo canónico y conservar las rutas `Art/`. Sin ese ajuste fallaría `FacadesV2_AllReplacedBases_PreserveGuidsAndDimensions_AndProtectHeritage` al comprobar File.Exists para municipalidad en Decorations y siete fachadas en Exterior (iglesia, hotel, comercio, casa de cultura, pueblito y dos casonas).
3. Mantener las llamadas de juego sin cambios. Las 198 claves seguirían disponibles, aunque la imagen o historia obtenida podría cambiar si antes se resolvía una copia alternativa. No se hallaron otras dependencias explícitas de esas raíces en el C# de Assets.
4. Tras la intervención, repetir el inventario de [claves y hashes](resources_duplicados.csv), exigir una sola fuente canónica por clave y verificar que se preservan los 252 archivos y GUID. En una validación posterior autorizada, comprobar la prueba de fachadas, las variantes horarias, el catálogo y las dependencias del build. El análisis estático no certifica la exclusión por otras vías de empaquetado.

Para revertir, restaurar los tres nombres de carpeta y sus metadatos junto con la ruta anterior de la prueba.
