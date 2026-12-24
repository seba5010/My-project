# QA_ANIMATORS — Auditoría de Coherencia Código ↔ Animator Controllers de Personajes

- **Fecha**: 2026-12-24
- **Alcance**: `Assets/_Projet/Scripts` (`Characters`, `Customers`, `Workers`, `Cooking`, `UI` y scripts runtime relacionados en `NPC`, `Core`) y los 109 `.controller` bajo `Assets/_Projet/Art/Animations/Characters` (`ChefBlack`, `ChefWhite`, `Normal`), más 2.288 `.anim.meta` indexados bajo `Assets/_Projet`.
- **Restricciones respetadas**: Sin ejecución de Unity; sin comandos `git` destructivos ni commits; sin ediciones en `.controller`, `.anim`, sprites, escenas, `SaveManager.cs`, `QuestSO.cs`, `SaveData.cs` ni fórmulas de economía.

---

## 1. Parámetros de Animator usados en el código

Búsqueda en `Assets/_Projet/Scripts` (excluyendo `Editor/` y falsos positivos de `PlayerPrefs` en `UI/`):

| Parámetro | Tipo en Código | Métodos / Scripts que lo usan |
|---|---|---|
| `Speed` | `Float` | `PlayerController.cs` (`SetFloat`), `KitchenActor.cs` (`SetFloat`), `CustomerController.cs` (`SetFloat`), `WorkerController.cs` (`GetFloat`, `SetFloat`), `ShopInteriorController.cs` (`SetFloat`), `VendorScheduleController.cs` (`HasFloat`, `SetFloat`) |
| `MoveX` | `Float` | `PlayerController.cs` (`SetFloat`), `KitchenActor.cs` (`SetFloat`), `CustomerController.cs` (`SetFloat`), `WorkerController.cs` (`SetFloat`), `ShopInteriorController.cs` (`SetFloat`), `VendorScheduleController.cs` (`HasFloat`, `SetFloat`) |
| `MoveY` | `Float` | `PlayerController.cs` (`SetFloat`), `KitchenActor.cs` (`SetFloat`), `CustomerController.cs` (`SetFloat`), `WorkerController.cs` (`SetFloat`), `ShopInteriorController.cs` (`SetFloat`), `VendorScheduleController.cs` (`HasFloat`, `SetFloat`) |
| `IsThinking` | `Bool` | `KitchenActor.cs` (`SetBool`), `CustomerController.cs` (`SetBool`), `WorkerController.cs` (`SetBool`) |
| `IsCooking` | `Bool` | `KitchenActor.cs` (`SetBool`), `CustomerController.cs` (`SetBool`) |
| `IsCarrying` | `Bool` | `KitchenActor.cs` (`SetBool`), `CustomerController.cs` (`SetBool`), `WorkerController.cs` (`SetBool`) |
| `Pickup` | `Trigger` | `CustomerController.cs` (`ResetTrigger`), `WorkerController.cs` (`SetTrigger`) |
| `Serve` | `Trigger` | `KitchenActor.cs` (`Trigger`), `CustomerController.cs` (`ResetTrigger`), `WorkerController.cs` (`SetTrigger`) |
| `Celebrate` | `Trigger` | `CustomerController.cs` (`ResetTrigger`, `Animator.StringToHash("Celebrate")`, `SetTrigger`) |

> Nota: `Assets/_Projet/Scripts/UI` no contiene llamadas a parámetros de `Animator` (las coincidencias de `GetFloat`/`SetFloat` en `MobileTouchControlsUI.cs`, `PhoneUIController.Apps.cs` y `UIFontHelper.cs` corresponden exclusivamente a `PlayerPrefs`).

---

## 2. Auditoría de Parámetros en los `.controller` de Personajes

Se analizaron los **109** archivos `.controller` bajo `Assets/_Projet/Art/Animations/Characters` (`ChefBlack`, `ChefWhite`, `Normal`).

- **Firmas únicas de parámetros encontradas**: **1** (los 109 controladores comparten exactamente la misma definición de parámetros).
- **Parámetros declarados en los 109 `.controller`**:
  - `Celebrate` (`Trigger`, `m_Type: 9`)
  - `IsCarrying` (`Bool`, `m_Type: 4`)
  - `IsCooking` (`Bool`, `m_Type: 4`)
  - `IsThinking` (`Bool`, `m_Type: 4`)
  - `MoveX` (`Float`, `m_Type: 1`)
  - `MoveY` (`Float`, `m_Type: 1`)
  - `Pickup` (`Trigger`, `m_Type: 9`)
  - `Serve` (`Trigger`, `m_Type: 9`)
  - `Speed` (`Float`, `m_Type: 1`)

### Faltantes o discrepancias de tipo en `.controller` (para Codex)

| Controlador | Parámetro | Tipo esperado por código | Estado en `.controller` |
|---|---|---|---|
| *(Ninguno)* | — | — | **0 faltantes y 0 discrepancias de tipo** en los 109 `.controller` |

---

## 3. Auditoría de Clips `.anim` y Referencias Cruzadas

Se indexaron **2.288** archivos `.anim.meta` bajo `Assets/_Projet` y se verificaron todas las referencias `m_Motion` en estados y BlendTrees de los **109** `.controller`:

| Verificación | Resultado |
|---|---|
| `m_Motion` con GUID inexistente / roto (`Missing GUIDs`) | **0** |
| `m_Motion` vacío (`fileID: 0`) | **0** |
| Referencias cruzadas a clips de **otro personaje** (`Cross-character motions`) | **0** |
| Referencias cruzadas a clips de **otra variante** del mismo personaje (`Cross-variant motions`) | **0** |

---

## 4. Auditoría de Protecciones `animator != null` y `runtimeAnimatorController != null`

### Archivos que ya cumplían ambas comprobaciones
- `Assets/_Projet/Scripts/Characters/PlayerController.cs`: comprueba `animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null` antes de cada `SetFloat`, `Rebind` y `Update`.
- `Assets/_Projet/Scripts/Cooking/KitchenActor.cs`: centralizado en `HasParameter(...)` con `if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return false;`.
- `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs`: `ConfigureShopperFacing` comprueba `anim != null && anim.runtimeAnimatorController != null`.
- `Assets/_Projet/Scripts/NPC/VendorScheduleController.cs`: protegido mediante `animator != null && animator.runtimeAnimatorController != null` y `HasFloat(animator, ...)`.
- `Assets/_Projet/Scripts/Characters/CharacterAppearanceController.cs` y `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`: comprueban `runtimeController != null` / `anim != null && anim.runtimeAnimatorController != null`.

### Correcciones aplicadas en código
Se detectaron llamadas en `CustomerController.cs` y `WorkerController.cs` que verificaban `animator != null && animator.enabled` pero omitían `&& animator.runtimeAnimatorController != null` (lo que ante un controlador nulo dispara warnings por frame o evita el fallback de `flipX`). Se añadió `&& animator.runtimeAnimatorController != null` en:

1. `Assets/_Projet/Scripts/Customers/CustomerController.cs` (7 puntos):
   - Reset visual de estado al inicializar/reciclar (`SetFloat("Speed", 0f)`, `SetBool("IsThinking", false)`).
   - Reset completo en `ResetCustomerForPool` (`Speed`, `IsThinking`, `IsCooking`, `IsCarrying`, `ResetTrigger` de `Pickup`/`Serve`/`Celebrate`).
   - Activación y desactivación de `IsThinking` en flujo de pedido, paciencia agotada y transición a `Eating`.
   - Movimiento en rutina de caminata (`MoveX`, `MoveY`, `Speed` — además permite que el `else if (characterRenderer != null ...)` aplique `flipX` cuando no hay `runtimeAnimatorController`) y parada final (`SetFloat("Speed", 0f)`).
2. `Assets/_Projet/Scripts/Workers/WorkerController.cs` (6 bloques / 8 puntos):
   - `SetTrigger("Pickup")` + `SetBool("IsCarrying", true)` al recoger plato.
   - `SetTrigger("Serve")` + `SetBool("IsCarrying", false)` al entregar plato.
   - `SetBool("IsCarrying", false)` al expirar o almacenar plato en frío.
   - `SetBool("IsThinking", true/false)` durante limpieza de mesa y toma de orden.

---

## 5. Verificación de Compilación (`precompila.py`)

Comando ejecutado tras las ediciones finales:
```
python Reports/Dispatch/precompila.py
```
Resultado (exit code `0`):
- `Assembly-CSharp: 0 errores (7 archivos nuevos)`
- `Assembly-CSharp-Editor: 0 errores (158 archivos nuevos)`
- `Jugador-PC: 0 errores (7 archivos nuevos)`
- `Jugador-Android: 0 errores (7 archivos nuevos)`
