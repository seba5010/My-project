# Tuliluffy — Plan de integración basada en acciones (V3)

**Proyecto auditado:** `seba5010/My-project`, rama principal visible el 25-10-2026 (búsqueda de código apuntó al commit `921aa62198e9daf83c1bcb37122801bfa07fcdf2`).

**Estado:** código nuevo empaquetado; **no** ejecutado en Unity, Android ni añadido a GitHub.

## Auditoría concreta del repositorio

| Sistema existente | Archivo real | Cómo se aprovecha |
|---|---|---|
| Decoración en catálogo | `Assets/_Projet/Scripts/ScriptableObjects/FurnitureSO.cs` | Categoría `FurnitureCategory.Decoracion`, `furnitureID` único, prefab y sprite frontal. |
| Modo construcción | `Assets/_Projet/Scripts/Building/BuildManager.cs` | Coloca, mueve, vende, almacena y reconstruye por `furnitureID`; no agregar controlador paralelo. |
| Celdas / colisión | `Assets/_Projet/Scripts/Building/GridObject.cs` | La maceta conserva huella 1×1 y `gridPosition`; el render cambia sprites sin mover transform ni collider. |
| Interfaz de construcción | `Assets/_Projet/Scripts/UI/BuildUI.cs` | `Resources.LoadAll<FurnitureSO>("Furniture")`, filtros `TODOS` / `EXTERIOR`, desbloqueo por nivel. |
| Tap móvil y PC | `Assets/_Projet/Scripts/Input/TouchInputManager.cs` | Su `HandleTap` llama a `GetComponentInParent<IInteractable>()`; puente `TuliluffyActionBridge` implementa la interfaz. |
| Reloj único | `Assets/_Projet/Scripts/Managers/WorldClockManager.cs` y `Core/GameEvents.cs` | `GameEvents.OnClockTick` con hora/minuto; dormir a 23:00 y despertar a 06:00, una vez al cambio de hora. |
| Clientes | `Core/GameEvents.cs` | `OnCustomerServed(object, bool)`: felicidad/tristeza probabilística, con enfriamiento. |
| Progreso y misiones | `Core/GameEvents.cs` | `OnLevelUp(int)` → saltito; `OnQuestCompleted(QuestSO)` → brillo. |
| Música del teléfono | `Assets/_Projet/Scripts/Phone/UnifiedMusicHub.cs` | `Instance`, `OnUpdated`, `IsPlaying`: bailes cortos al empezar y mientras reproduce, sin acceder a la API musical. |
| Guardados | `Assets/_Projet/Scripts/Save/SaveData.cs` | Lista `placedFurniture`; como el puente es parte del prefab no necesita nuevos campos de save. |

## Eventos y animación

| Acción confirmada | Resultado previsto | Disparador | Integrado por V3 |
|---|---|---|---|
| Tocar/clic en Tuliluffy | Saludo/curiosidad/alegría/sorpresa/baile | `IInteractable.Interact()` | Sí (requiere instalador 05 y collider) |
| Cliente atendido conforme | Alegre | `GameEvents.OnCustomerServed` | Sí, probabilístico |
| Cliente insatisfecho | Triste | `GameEvents.OnCustomerServed` | Sí, probabilístico |
| Subir de nivel | Saltito | `GameEvents.OnLevelUp` | Sí |
| Misión completada | Brillo | `GameEvents.OnQuestCompleted` | Sí |
| Cambia a las 23:00 | Siesta | `GameEvents.OnClockTick` | Sí |
| Cambia a las 06:00 | Despertar | `GameEvents.OnClockTick` | Sí |
| Música comienza/sigue sonando | Baile | `UnifiedMusicHub.IsPlaying` / `OnUpdated` | Sí |
| Regar maceta | Reacción al agua | Llamar `ReactToWater` tras una acción real de riego | **Preparado pero NO conectado**: el repositorio no ofrece un riego específico de macetas decorativas; no inventar consumo de agua |
| Viento fuerte | Agitarse | Llamar `ReactToWind` desde clima real si se implementa | **Preparado pero NO conectado**: no se encontró un `WeatherManager` canónico |

## Orden correcto de instalación (IMPORTANTE)

1. Hacer copia de seguridad y crear rama local de trabajo; no hacer commit/push sin autorización.
2. Extraer SOLO `Assets/_Projet/` de este ZIP a la raíz del proyecto Unity (los PNG no reemplazan recursos antiguos ajenos).
3. En Unity: **Villa del Chef → Tuliluffy → 01 - Instalar pack (7 variantes)**.
4. Luego **03 - Instalar 13 animaciones nuevas** (sustituye el componente de balanceo simple por el de personalidad sobre el mismo renderer).
5. Luego **05 - Conectar reacciones del juego**. Genera `IInteractable` en raíz y hitbox trigger sin colisión en cada prefab; no modifica escenas ni el save.
6. Validar en orden **02, 04 y 06**, y ejecutar los tests `TuliluffyIntegrationEditModeTests` en EditMode.
7. En juego: modo Construir → categoría EXTERIOR / TODOS → Tuliluffy clásico → colocar. Probar interacción tocando cabeza y maceta, entrar/salir de modo Construir, reproducción de música, 23:00/06:00, completar misión, atender cliente y subir nivel.
8. Guardar, salir de la escena y volver a cargar; comprobar misma posición/rotación/objeto, con animaciones operativas. Probar mover, vender, almacenar y reponer.
9. Android: probar también en dispositivo físico (taps, Safe Area, FPS, memoria gráfica y latencia de apertura).

**Regla de regresión:** reinstalar el menú 01 recrea prefabs; si se ejecuta de nuevo, repetir 03 → 05. Usar menú 02 *antes* de 03, porque 02 del lote V1 espera el componente de balanceo simple y puede marcarlo como ausente después de V2.

## Problemas detectados / mitigaciones

- El prefab V1 tenía collider bajo (centrado sobre la maceta) que dificulta tocar el rostro. El menú 05 añade otra zona de contacto `isTrigger=true` en una jerarquía hija, conservando el collider original y la celda.
- `TuliluffyPackInstaller` recrea prefabs y borraría complementos V2/V3 si se reejecuta. Mantener el orden de menús.
- Los eventos de clientes/misiones pueden repetirse con múltiples macetas; V3 usa probabilidad + cooldown + desfase aleatorio, para evitar reacción simultánea en todas.
- Las secuencias son SpriteRenderer.swap; jamás animar el Transform raíz, `GridObject`, el collider físico o la posición de cuadrícula.
- **Memoria Android**: 112 + 1.064 PNG RGBA, a 128×192, representan ~110 MiB descomprimidos sólo por frames (sin contar atlas, carga/otras texturas); debe medirse en Memory Profiler / dispositivo real. El ZIP comprimido NO refleja RAM. Optimizar variantes/carga selectiva antes de declarar release 1.0. Un Sprite Atlas reduce cambios de textura/draw calls pero no elimina por sí mismo el coste total de píxeles.
- `BuildUI` V1 sólo oscurece los iconos bloqueados; para visualizar silueta negra con `?`, seguir `PARCHE_MISTERIO_CATALOGO.md` incluido en el pack anterior y validarlo por separado.
- **Propiedad intelectual**: la estética con sombrero de Luffy puede requerir derechos para publicación comercial; evaluar una versión original antes de lanzar.

## Criterios de aceptación

- [ ] 7 FurnitureSO y 7 prefabs con IDs originales intactos.
- [ ] 7 × (idle 16 + 13 secuencias), sin `TuliluffySwayAnimator` activo junto con el nuevo animator.
- [ ] Maceta inmóvil, no vibración visual al cambiar entre acciones, sprite pixel art sin fondo.
- [ ] Tap desde cabeza (hitbox trigger) abre reacción con UI cerrada y NO construyendo.
- [ ] En modo construcción el tap sólo coloca/mueve, no ejecuta reacción.
- [ ] Reloj del teléfono y escenas no reciben segundo sistema horario.
- [ ] Guardar/cargar/mover/almacenar/vender conserva el mueble, sin duplicación.
- [ ] Radio Elqui pausada no provoca baile; nunca se envían comandos externos o datos del usuario.
- [ ] Animaciones y memoria validadas en Android real.
