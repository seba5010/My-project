# Plan técnico y jugable — Tuliluffy animaciones V2

## Objetivo

Aumentar el atractivo de Tuliluffy como decoración coleccionable de Villa del Chef, sin crear subsistemas paralelos ni modificar guardados. Mantener identidad artística: mismo sombrero, rostro, pelo, planta de dos hojas, verde original, maceta física fija.

## Hechos revisados en el proyecto

- `Assets/_Projet/Scripts/ScriptableObjects/FurnitureSO.cs`: categoría `Decoracion`, `shopIcon`, sprites direccionales, `prefab`, coste y desbloqueo.
- `Assets/_Projet/Scripts/Building/BuildManager.cs`: crea y restaura objetos del inventario de muebles a partir de `FurnitureSO`, mueve/vende/almacena y verifica colisiones.
- `Assets/_Projet/Scripts/UI/BuildUI.cs`: carga catálogo de `Resources/Furniture` y muestra `Decoracion` en pestaña `EXTERIOR`.
- Pack original Tuliluffy: `TuliluffySwayAnimator` en el hijo `Visual` del prefab; el nuevo script lo sustituye preservando los 16 frames idle.

## Animaciones: 13 acciones extra

| Acción / key | Fotogramas | FPS | Activación |
|---|---:|---:|---|
| `parpadeo` | 8 | 7,5 | Aleatoria frecuente |
| `saludo` | 12 | 8 | Aleatoria / toque |
| `feliz` | 12 | 8 | Aleatoria / recompensa |
| `saltito` | 12 | 9 | Aleatoria rara |
| `sorpresa` | 12 | 8 | Evento explícito |
| `siesta` | 12 | 5 | Aleatoria muy rara |
| `despertar` | 12 | 8 | Tras la siesta |
| `riego` | 12 | 8 | Evento de riego |
| `viento` | 12 | 9 | Evento de viento |
| `brillo` | 12 | 7 | Aleatoria |
| `curioso` | 12 | 7 | Aleatoria / toque |
| `baile` | 12 | 9 | Aleatoria rara / evento música |
| `triste` | 12 | 6 | Evento narrativo |

## Contrato de arte

- 128 × 192 px, PNG RGBA, fondo alfa=0.
- `Pixels Per Unit = 16`, `FilterMode = Point`, `Compression = None`, mipmaps deshabilitados.
- 7 variantes: terracota, azul, crema, verde, roja, madera y flor.
- Animar mediante intercambio de sprites en hijo `Visual`; nunca alterar posición de root/GridObject/collider.
- El rectángulo completo `y >= 137` de cada sprite es **bit a bit idéntico** a su sprite base de la variante (maceta, raíces y suelo).
- Material específico de misterio original no se reemplaza ni se desbloquea por reproducir una animación.

## Tareas de integración

1. Hacer copia de seguridad de proyecto/escenas/guardados.
2. Instalar el pack base de 7 variantes si todavía no está presente.
3. Descomprimir add-on V2: copiar `Assets/_Projet` a la raíz del proyecto.
4. Esperar a que Unity importe las imágenes.
5. Ejecutar menú `03 - Instalar 13 animaciones nuevas`, luego `04 - Validar animaciones nuevas`.
6. Abrir escena del restaurante. Construir Tuliluffy terracota. Comprobar idle + secuencias automáticas, sin movimientos del pote.
7. Almacenar, vender y volver a colocar la decoración. Guardar y cargar una partida antigua. Confirmar que la decoración sigue en la misma posición.
8. Conectar `PlayTapReaction()` al evento actual de interacción del `GridObject` mediante el despachador de inputs existente, respetando el modo construcción.
9. Conectar `PlayReaction("riego")` exclusivamente si se implementa riego real (no crear mochila o farming duplicado).
10. Conectar viento/sorpresa/tristeza únicamente si su evento existe y tiene contexto.
11. En Android, perfilar memoria/tiempo de carga y limitar variantes/atlas según resultados.

## Límites

Este paquete aporta archivos y un instalador, no ejecuta Unity ni verifica rendimiento en un teléfono real. El tocado, riego, viento y narrativa requieren cableado con eventos reales del proyecto. No modifica GitHub, tiendas ni sistema de misiones.
