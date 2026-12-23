# FIX_PASS84 (AGY)

## Alcance
Solo se editó el archivo de prueba permitido:
- `Assets/_Projet/Scripts/Core/Editor/PhoneShopAndHUDRefinementEditModeTests.cs`

No se modificaron `HUDController.cs` ni `RestaurantHUDPresentation.cs` (su comportamiento es correcto tras `FIX_PASS83`), ni se tocó `PhoneUIController.Mapa.cs`, arte, escenas, `SaveData`, ni se ejecutó Unity o `git`.

## Diagnóstico con evidencia (`MarketButtonIsDeactivatedAndExcludedFromHUD`)

### Falla reportada en pasada 84
- Prueba: `VillaDelChef.EditorTests.PhoneShopAndHUDRefinementEditModeTests.MarketButtonIsDeactivatedAndExcludedFromHUD`
- Evidencia en `Reports/L4_12/pass84/editmode.xml`:
  - Mensaje: `Quest button must not live in the action dock.`
  - `Expected: not equal to < <empty>, <empty> >`
  - `But was:  < <empty>, <empty> >`

### Causa raíz verificada
1. En `PhoneShopAndHUDRefinementEditModeTests.MarketButtonIsDeactivatedAndExcludedFromHUD`, el montaje crea `dockGo` (`"ActionDock"`) bajo `hudGo` con 4 hijos creados por `CreateTestButton`: `buildBtn`, `invBtn`, `questBtn` y `marketBtn` (cada uno con 0 hijos).
2. Al invocar `HUDController.Start()`:
   - `presentation.Configure(this, DayNightClockUI.Instance)` crea `actionDock` (`"RestaurantActionDock"`) bajo `hudGo` y reparenta únicamente `buildModeButton` e `inventoryButton` dentro de `RestaurantActionDock`. `questButton` y `marketButton` quedan desactivados dentro de `"ActionDock"` (`dockGo`).
   - Después de `Configure()` (cambio de `FIX_PASS83`), `HUDController.Start()` crea el botón de almacén de reserva (`Btn_AlmacenHUD`) bajo el `Canvas` (`hudGo`), sin meterlo en `RestaurantActionDock`.
3. En la segunda llamada `presentation.Configure(hud, null)` de la prueba, `IsConfigured` ya es `true`, por lo que retorna de inmediato sin crear un segundo dock ni tocar `questBtn`.
4. Al llegar a `ApplyLayoutForSize(1080f, 1920f)`:
   - `actionDock` (`hudGo.transform.Find("RestaurantActionDock")`) es un `RectTransform` distinto de `dockGo.transform` (`"ActionDock"`), que es `questBtn.transform.parent`.
   - `actionDock` tiene **2 hijos** (`buildBtn`, `invBtn`), cada uno con 0 hijos.
   - `questBtn.transform.parent` (`"ActionDock"`) también tiene **2 hijos** (`questBtn`, `marketBtn`), cada uno con 0 hijos.
5. **Por qué pasaba en la pasada 83 y falló en la 84:**
   - En Unity, `Transform` (y `RectTransform`) implementa `System.Collections.IEnumerable` enumerando sus hijos directos.
   - NUnit 3 interpreta `Assert.AreNotEqual(object, object)` entre dos `IEnumerable` como una comparación estructural elemento a elemento, en lugar de comparar identidad de referencia.
   - En la pasada 83 (antes de `FIX_PASS83`), `Btn_AlmacenHUD` se creaba antes de `Configure()` y quedaba reparentado dentro de `RestaurantActionDock`, por lo que `actionDock` tenía 3 hijos (`< <empty>, <empty>, <empty> >`) frente a los 2 hijos de `"ActionDock"` (`< <empty>, <empty> >`) y `Assert.AreNotEqual` pasaba por diferencia de conteo.
   - Tras `FIX_PASS83`, el botón de reserva queda fuera del dock (abajo al centro, como exige `HUDRestosEditModeTests`), dejando a `RestaurantActionDock` con 2 hijos (`[buildBtn, invBtn]`) y a `"ActionDock"` con 2 hijos (`[questBtn, marketBtn]`). Como ambos enumeran `< <empty>, <empty> >`, `Assert.AreNotEqual` los considera colecciones iguales y falla aunque son objetos `Transform` distintos.

## Cambio aplicado
- `Assets/_Projet/Scripts/Core/Editor/PhoneShopAndHUDRefinementEditModeTests.cs`:
  - Reemplazado `Assert.AreNotEqual(actionDock, questBtn.transform.parent, "Quest button must not live in the action dock.");` por `Assert.AreNotSame(actionDock, questBtn.transform.parent, "Quest button must not live in the action dock.");`, coherente con `Assert.AreSame` usado en las dos líneas inmediatamente anteriores para `buildBtn.transform.parent` e `invBtn.transform.parent`.
  - Se preserva intacto todo el comportamiento de `FIX_PASS83` en `HUDController.cs` (botón de reserva abajo al centro, fuera del dock) y las expectativas de la prueba (`questBtn` y `marketBtn` desactivados y fuera de `RestaurantActionDock`; `buildBtn` e `invBtn` activos y dentro de `RestaurantActionDock`).

## Verificación
- Unity EditMode/PlayMode: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
