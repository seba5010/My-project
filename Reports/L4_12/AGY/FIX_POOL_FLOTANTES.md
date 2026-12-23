# FIX_POOL_FLOTANTES

**Ámbito**: `Reports/L4_12/AGY/AUDIT_CARGAS_RUNTIME.md`, sección 1.3 (`new GameObject` / `Instantiate` y `Destroy` frecuentes sin pooling), limitado a archivos no reservados a otros agentes.
**Regla aplicada**: cambios mínimos; pool simple por dueño (lista de objetos desactivados, `SetActive` en vez de `Destroy`, reinicio de estado al reutilizar); nunca se devuelve un objeto destruido (comprobación `== null` de Unity) y no existe ningún pool estático que sobreviva entre escenas con referencias muertas. No se ejecutó Unity.

---

## 1. Casos elegidos (los 3 más frecuentes dentro del alcance)

| # | Caso | Archivo | Frecuencia durante el servicio |
| :--- | :--- | :--- | :--- |
| 1 | Vapor de platos (`InitSteamPuffs` / `ClearSteamPuffs`) | `Assets/_Projet/Scripts/Cooking/FoodMotionAnimator.cs` | Cada plato caliente que se enciende, apaga, guarda, enfría, congela, recalienta o caduca (`DishInstance.Setup/ChillDish/FreezeDish/ReheatDish/MarkExpired`, `SetupSteam`) |
| 2 | Ingrediente sostenido y utensilio del chef (`ShowIngredientCarry`, `ShowTool`) | `Assets/_Projet/Scripts/Cooking/KitchenActor.cs` | Cada recogida de ingrediente y cada paso de preparación con herramienta del chef o ayudante |
| 3 | Icono de salida del electrodoméstico (`ShowOutput`) | `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs` | Cada operación terminada en freidora, horno, procesador, microondas, olla, etc. |

**Descartados y por qué**:
- Textos flotantes de monedas/propinas: **ya implementan pooling** (`FloatingTextManager` usa `ObjectPoolManager` + pool local, verificado en líneas 181–205). No requiere cambio.
- Burbujas de pedido/reacción y diálogo narrativo: viven en `Customers/CustomerController.cs`, **reservado a otro agente**. Pendiente.
- Ciclo de vida completo de `DishInstance`: su destrucción ocurre en `Table.cs` y `CustomerController.cs` (reservados), así que un pool completo es estructural e inseguro ahora. Pendiente.

---

## 2. Cambios aplicados

### 2.1. `Assets/_Projet/Scripts/Cooking/FoodMotionAnimator.cs` — puffs de vapor reutilizados

- **Líneas 65–69** (campo nuevo):
  ```csharp
  // ANTES
  private List<SteamPuff> steamPuffs = new List<SteamPuff>();
  private static Sprite cachedSteamSprite;

  // DESPUÉS
  private List<SteamPuff> steamPuffs = new List<SteamPuff>();
  // Puffs desactivados listos para reutilizar: evita new GameObject + AddComponent + Destroy
  // cada vez que el vapor se apaga y enciende (plato guardado, recalentado o reabierto).
  private readonly List<SteamPuff> inactiveSteamPuffs = new List<SteamPuff>();
  private static Sprite cachedSteamSprite;
  ```
- **`InitSteamPuffs()` (líneas 397–428)**: antes creaba `new GameObject($"SteamPuff_{i}")` + `AddComponent<SpriteRenderer>()` por puff. Ahora toma primero un puff desactivado del pool (`TakeInactiveSteamPuff`), lo reactiva y le reinicia posición, escala, sprite, sorting, color y fase (mismos valores aleatorios que antes: `lifetime`, `startOffset`, `horizontalPhase` y el desfase inicial `i / steamPuffCount * 1.8f`).
- **`TakeInactiveSteamPuff()` (nuevo, líneas 430–442)**: descarta entradas muertas:
  ```csharp
  // Unity destruye objetos reales (plato eliminado, cambio de escena):
  // la comprobación == null descarta la entrada muerta en vez de devolverla.
  if (puff != null && puff.go != null && puff.sr != null) return puff;
  ```
- **`UpdateSteamPuffs()` (línea 451)**: guarda defensiva `if (puff == null || puff.go == null || puff.sr == null) continue;` para no tocar un objeto destruido.
- **`ClearSteamPuffs()` (líneas 492–502)**: antes `Destroy`/`DestroyImmediate` de cada puff; ahora:
  ```csharp
  puff.go.SetActive(false);
  if (!inactiveSteamPuffs.Contains(puff)) inactiveSteamPuffs.Add(puff);
  ```
- **Comportamiento visible**: idéntico. El vapor sigue durando lo mismo y con la misma opacidad/escala/deriva; solo deja de instanciarse y destruirse.
- **Entre escenas**: el pool es de instancia (no estático). Los puffs son hijos del plato; si el plato se destruye, el animador y su pool mueren con él.

### 2.2. `Assets/_Projet/Scripts/Cooking/KitchenActor.cs` — ingrediente y utensilio reutilizados

- **Líneas 52–55** (campo nuevo):
  ```csharp
  // ANTES
  private GameObject ingredientCarryVisual;
  private GameObject toolVisual;
  private SpriteRenderer cachedToolRenderer;

  // DESPUÉS
  private GameObject ingredientCarryVisual;
  private SpriteRenderer ingredientCarryRenderer;
  private GameObject toolVisual;
  private SpriteRenderer cachedToolRenderer;
  ```
- **`ShowIngredientCarry(Sprite)` (líneas 513–533)**: antes creaba siempre `new GameObject("CollectedIngredient")` + `AddComponent<SpriteRenderer>()`. Ahora, si `ingredientCarryVisual == null` (nunca creado o destruido por Unity) lo crea; si existe, lo reactiva (`SetActive(true)`), lo reemparenta al actor y reinicia posición, escala, sprite y `sortingOrder = 30`.
- **`ShowTool(...)` (líneas 534–565)**: antes, al cambiar la vista del utensilio hacía `Destroy(toolVisual)` y creaba otro `new GameObject("KitchenTool", typeof(SpriteRenderer))`. Ahora reutiliza el mismo GameObject: `SetActive(true)`, `SetParent(anchor, false)`, posición/escala y `cachedToolRenderer.sprite`. La salida temprana conserva el contrato original y añade `toolVisual.activeSelf` para no dejar oculto un utensilio idéntico.
- **`FinishTask()` (líneas 667–681)**: antes `Destroy(toolVisual); toolVisual=null;` y `Destroy(ingredientCarryVisual); ingredientCarryVisual=null;`. Ahora solo `SetActive(false)`, conservando la referencia para la siguiente tarea.
- **Comportamiento visible**: idéntico (mismos sprites, misma posición, mismo sorting). Si el padre (actor o estación) fue destruido, el campo devuelve `== null` de Unity y se recrea limpiamente.
- **Sin efecto cruzado**: el único test existente que invoca `FinishTask` (`ServicioFlujoFixEditModeTests.Finding01`) no inspecciona estos visuales; se compiló mentalmente contra su mismo contrato (firma intacta).

### 2.3. `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs` — icono de salida reutilizado

- **Líneas 32–33** (campo nuevo): `private SpriteRenderer outputVisualRenderer;`.
- **`Reset()` (línea 397)**: `if(outputVisual!=null)Destroy(outputVisual);` → `HideOutput();`.
- **`ShowOutput()` (líneas 398–419)**: antes `if(outputVisual!=null||CurrentOperation?.Icon==null)return;` y creación de `new GameObject("ApplianceOutput")` + `AddComponent<SpriteRenderer>()`. Ahora crea solo la primera vez; luego reactiva y reinicia posición, sprite, `sortingOrder = 20`, escala y `SetActive(true)`.
- **`HideOutput()` (nuevo, línea 420)**: `if(outputVisual!=null)outputVisual.SetActive(false);`.
- **Comportamiento visible**: idéntico. El icono aparece en la misma posición y con la misma escala; tras recoger el resultado queda oculto en lugar de destruido.

---

## 3. Hallazgos verificados sin cambio

| Hallazgo (1.3) | Verificación | Decisión |
| :--- | :--- | :--- |
| Textos flotantes de monedas/propinas | `FloatingTextManager.cs:181-205` ya usa `ObjectPoolManager` con pool local de respaldo y `FloatingText` implementa `IPoolable`. | **Ya mitigado**. Sin cambio. |
| `CustomerController.cs:2559` diálogo narrativo y burbujas `EnsureOrderBubbleVisual` | Archivo reservado a otro agente. | **Pendiente** (documentado). |
| Ciclo de `DishInstance` (`CookingStation`, `ApplianceWorkstation`, `Table`, `CustomerController`, `DeliveryCounter`) | La destrucción cruza archivos reservados; pool completo requiere tocar todos. | **Pendiente** (estructural). |
| `KitchenActor` vapor/utensilio | Verificado real; corregido en 2.2. | Aplicado. |

---

## 4. Prueba EditMode nueva

`Assets/_Projet/Scripts/Core/Editor/FixPoolFlotantesEditModeTests.cs` (5 pruebas; usa solo API pública e introspección por reflexión, nunca `GetInstanceID` ni miembros `internal`):

1. `FoodMotionAnimator_Vapor_ReutilizaLosMismosPuffs`: activar/desactivar/activar vapor conserva exactamente 3 puffs, desactivados al apagarse y siendo los mismos objetos al reactivarse.
2. `FoodMotionAnimator_Vapor_DescartaPuffDestruidoYLoReemplaza`: destruye un puff, apaga y enciende; el pool no devuelve el destruido y vuelve a haber 3 válidos.
3. `KitchenActor_IngredienteSostenido_ReutilizaElObjeto`: `ShowIngredientCarry` + `FinishTask` deja el visual desactivado (no destruido) y la siguiente recogida reutiliza el mismo GameObject con sprite reiniciado.
4. `KitchenActor_Utensilio_ReutilizaElObjetoAlCambiarLaVista`: `ShowTool` con dos vistas distintas reutiliza el mismo GameObject y actualiza el sprite.
5. `ApplianceWorkstation_IconoDeSalida_SeReutilizaTrasReset`: `ShowOutput` → `Reset` (oculto, no destruido) → `ShowOutput` reutiliza la instancia.

Cada miembro privado usado por reflexión fue verificado con grep antes de referenciarlo (`ShowIngredientCarry`, `ShowTool`, `FinishTask`, `ingredientCarryVisual`, `toolVisual`, `pending`, `outputVisual`, `cachedSteamSprite`, `KitchenEquipment.tools`).

---

## 5. Verificación

- No se ejecutó Unity (lo corre el usuario después).
- No se tocó `CustomerController.cs`, `CustomerManager.cs`, `Table.cs`, `Phone/`, música, `CookStationUI`, `KitchenStationView` ni `AlbumUI`.
- No se modificó arte, escenas, `SaveData`, fórmulas de precios/tiempos ni el `QuestSO` original.
- No se añadieron pools estáticos: cada pool vive en su componente y muere con él; todas las reutilizaciones validan con `== null` de Unity.
- La prueba vive en `Scripts/Core/Editor`, carpeta que ya compila como assembly de editor del proyecto.
