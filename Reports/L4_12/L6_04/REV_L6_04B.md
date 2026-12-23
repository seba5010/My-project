# REV_L6_04B — Interacciones de la plaza

17 de diciembre de 2026 · Codex

## Compilación externa

Roslyn del SDK 8.0.318 con las referencias, símbolos y analizadores de Bee de Unity 6000.6.2f1 (900b0aE.dag). Se actualizaron las listas de fuentes en copias temporales y se enlazó el editor contra la DLL recién compilada. El primer intento omitió UIEnhancement, lo que produjo siete CS0234 y un CS0006 derivado. Al incluir Assets/VillaDelChef junto con Assets/_Projet, ambos ensamblados compilaron antes y después de las correcciones. No hubo errores de firmas en la entrega.

| Ensamblado | Errores finales | Advertencias CS0618 |
| --- | ---: | ---: |
| Assembly-CSharp | 0 | 2 |
| Assembly-CSharp-Editor | 0 | 20 |

Las 22 advertencias por API obsoleta corresponden a otros archivos. Unity y EditMode no se ejecutaron.

## Hallazgos y correcciones

Rutas relativas a Assets/_Projet/Scripts/.

- Economy/EconomyManager.cs:260 y :278–287. La delegación inicial cambiaba la auditoría y emitía OnCoinsSpent también para los llamadores antiguos. Se restauró el cuerpo original de SpendCoins(int), verificado con git diff. La sobrecarga con origen llama al método original y solo registra gastos positivos exitosos. Se conservan el guardado y la emisión original de OnCoinsChanged.
- Urban/BenchSitPoint.cs:80 y :100. Una banca inactiva podía bloquear al jugador y levantarse podía habilitar un controlador previamente desactivado. Se rechazan ambos casos. La animación y su búsqueda de recursos quedan limitadas al juego en ejecución.
- Urban/MoteCartVendor.cs:109–135. Sin cambios. Se verificaron las firmas de cobro y entrega y el ID de Resources/Recipes/rec_mote_huesillos.asset. AddItem solo rechaza un ID vacío o una cantidad no positiva, ya descartados aquí.

## Revisión estática de las tres pruebas

Core/Editor/L6_04B_InteraccionesPlazaEditModeTests.cs

- Líneas 39–73. SaveManager.Instance puede encontrar una partida abierta incluso en EditMode. Se instala temporalmente un gestor inactivo y se restituye la referencia previa en TearDown. Las compras reciben una RecipeSO en memoria y gestores propios.
- Línea 87. El jugador antes estaba inactivo. Ahora parte activo, con velocidad y entrada táctil. Se comprueban su detención, el bloqueo, la identidad del ocupante y la recuperación del control y la posición al interactuar. No se simulan fotogramas de física.
- Línea 113. Se comprueban precio de 1500 CLP, saldo de 5000 a 3500, una unidad canónica, origen Compra, importe y aviso.
- Línea 129. Se usan 1499 CLP para detectar descuentos parciales que un saldo cero podría ocultar. Se exige el aviso específico de fondos insuficientes y se comprueba que saldo, inventario y auditoría siguen intactos.

La compilación valida los tipos y las firmas. La ejecución de las aserciones en EditMode queda pendiente.
