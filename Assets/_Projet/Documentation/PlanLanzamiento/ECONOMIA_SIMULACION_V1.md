# Simulación económica V1 de Villa del Chef

**VDC-L3-02 · Generado por `EconomySimulator.RunBatch` el 2026-12-15 23:33.** Solo lectura: no cambia precios ni assets.

## 1. Supuestos

- Precios en CLP según `ChileEconomyPrices` (platos, porciones, muebles y expansiones), calculados en memoria.
- Curva de desbloqueo del Recetario V1 (`RecipeBookV1Applier.UnlockLevels`); se excluyen las 6 recetas ocultas, las preparaciones, las recetas no automáticas y las que exigen maestría.
- Llegada de clientes: un cliente cada 13 s (`CustomerManager` 8–18 s, sin multiplicadores de reputación, frenesí ni reloj).
- Cocina de un solo cocinero: ciclo = cocción + preparaciones intermedias (+8 s por paso) + 20 s de servicio; eficiencia del jugador 60%.
- Margen = precio del plato − costo de insumos (insumos elaborados se costean por su receta de preparación). Sin propinas (10 % sugerido, voluntario), sueldos ni mermas.
- Capital inicial: $250.000. «Min. desde 0» ignora ese capital; «Min. con capital» lo descuenta.
- Datos leídos: 68 platos, 5 expansiones, 78 muebles.

## 2. Tabla por nivel

| Nivel | Platos curva V1 | Platos automáticos | Margen medio | Platos/h | Ingreso/h (V1) | Ingreso/h (todos) | Primera expansión | Min. desde 0 | Min. con capital | Muebles nuevos (costo) |
|---:|---:|---:|---:|---:|---:|---:|---|---:|---:|---|
| 1 | 3 | 20 | $1.973 | 73.6 | $145.309 | $249.267 | — | — | — | 50 ($5.457.000) |
| 2 | 4 | 23 | $1.748 | 75.1 | $131.290 | $242.111 | `exp_crops` $280.000 | 128 | 14 | 17 ($1.509.000) |
| 3 | 5 | 28 | $1.708 | 75.5 | $128.996 | $233.434 | `exp_crops` $280.000 | 130 | 14 | 5 ($2.048.000) |
| 4 | 6 | 32 | $2.173 | 74.9 | $162.812 | $241.301 | `exp_crops` $280.000 | 103 | 11 | 1 ($28.000) |
| 5 | 7 | 37 | $2.199 | 74.1 | $162.953 | $241.309 | `exp_crops` $280.000 | 103 | 11 | 0 ($0) |
| 6 | 8 | 40 | $2.155 | 72.3 | $155.809 | $232.777 | `exp_crops` $280.000 | 108 | 12 | 0 ($0) |
| 7 | 9 | 43 | $2.434 | 70.9 | $172.721 | $241.081 | `exp_crops` $280.000 | 97 | 10 | 1 ($28.000) |
| 8 | 10 | 45 | $2.646 | 69.5 | $183.774 | $241.875 | `exp_crops` $280.000 | 91 | 10 | 0 ($0) |
| 9 | 11 | 50 | $2.737 | 67.9 | $185.822 | $250.117 | `exp_crops` $280.000 | 90 | 10 | 1 ($28.000) |
| 10 | 12 | 53 | $2.774 | 67.2 | $186.286 | $251.614 | `exp_crops` $280.000 | 90 | 10 | 1 ($28.000) |
| 11 | 13 | 55 | $2.853 | 66.7 | $190.296 | $249.248 | `exp_crops` $280.000 | 88 | 9 | 0 ($0) |
| 12 | 14 | 59 | $2.999 | 66.3 | $198.900 | $245.122 | `exp_crops` $280.000 | 84 | 9 | 1 ($28.000) |
| 13 | 15 | 60 | $3.383 | 65.5 | $221.411 | $249.888 | `exp_crops` $280.000 | 76 | 8 | 0 ($0) |
| 14 | 16 | 61 | $3.634 | 65.2 | $236.948 | $253.516 | `exp_crops` $280.000 | 71 | 8 | 0 ($0) |
| 15 | 17 | 63 | $4.085 | 64.2 | $262.221 | $264.935 | `exp_crops` $280.000 | 64 | 7 | 1 ($28.000) |
| 16 | 18 | 64 | $4.169 | 63.5 | $264.847 | $265.642 | `exp_crops` $280.000 | 63 | 7 | 0 ($0) |
| 17 | 19 | 65 | $4.342 | 62.9 | $273.280 | $268.174 | `exp_crops` $280.000 | 61 | 7 | 0 ($0) |
| 18 | 20 | 66 | $4.620 | 62.7 | $289.703 | $273.413 | `exp_crops` $280.000 | 58 | 6 | 0 ($0) |
| 19 | 21 | 67 | $4.696 | 62.2 | $292.178 | $274.511 | `exp_crops` $280.000 | 57 | 6 | 0 ($0) |
| 20 | 22 | 68 | $4.972 | 62.0 | $308.032 | $280.154 | `exp_crops` $280.000 | 55 | 6 | 0 ($0) |

## 3. Propuesta de ajuste (objetivo: primera expansión entre 45 y 60 min)

- La primera expansión accesible es `exp_crops` en el nivel 2 por $280.000. Con $131.290/h el jugador la paga en 128 min desde cero y en 14 min usando el capital inicial.
- Está sobre la meta. Opciones: bajar `exp_crops` a $98.468–$131.290, o subir el ingreso/h en un 144 % (precios de los 3 platos de apertura o menor intervalo de clientes).
- El capital inicial ($250.000) acorta mucho la espera. Si la meta se mide desde el inicio de partida, conviene que la primera expansión cueste al menos el capital inicial más 45 min de ingreso (≈ $348.468), o reservar ese capital para insumos y muebles.
- En los niveles 2, 3, 6 el ingreso/h no sube con el plato nuevo (plato más lento o de menor margen); revisar precio o tiempo de esos platos para que cada nivel se sienta como progreso.

Esta propuesta es orientativa. Cualquier cambio de precio requiere aprobación del dueño y una partida de prueba.
